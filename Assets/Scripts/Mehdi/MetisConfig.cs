using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class MetisConfig
{
    public const string DefaultModelName = "gemini-3.5-flash-lite";
    public const string FallbackModelName = "gemini-3.5-flash-lite";
    public const string ApiKeyPlayerPrefsKey = "SavedGeminiKey";
    public const string GeminiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    public static string APIKey;

    /// <summary>
    /// Returns the active Google AI Studio API key from memory or PlayerPrefs.
    /// </summary>
    public static string GetApiKey()
    {
        if (!string.IsNullOrWhiteSpace(APIKey))
            return APIKey.Trim();

        if (PlayerPrefs.HasKey(ApiKeyPlayerPrefsKey))
        {
            string saved = PlayerPrefs.GetString(ApiKeyPlayerPrefsKey, string.Empty).Trim();
            if (!string.IsNullOrEmpty(saved))
            {
                APIKey = saved;
                return saved;
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Stores the active API key in memory and optionally persists it in PlayerPrefs.
    /// </summary>
    public static void SetApiKey(string apiKey, bool persist = true)
    {
        APIKey = (apiKey ?? string.Empty).Trim();
        if (persist)
        {
            PlayerPrefs.SetString(ApiKeyPlayerPrefsKey, APIKey);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Resolves a configured model name to a valid Gemini model ID, falling back to DefaultModelName for empty or legacy non-Gemini names.
    /// </summary>
    public static string ResolveModelName(string configuredModel)
    {
        string candidate = (configuredModel ?? string.Empty).Trim();
        if (candidate.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
            candidate = candidate.Substring("models/".Length).Trim();

        if (string.IsNullOrEmpty(candidate))
            return DefaultModelName;

        if (candidate.StartsWith("gpt-", StringComparison.OrdinalIgnoreCase) ||
            candidate.StartsWith("o1", StringComparison.OrdinalIgnoreCase) ||
            candidate.StartsWith("o3", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning($"Legacy non-Gemini model '{candidate}' detected; using '{DefaultModelName}'.");
            return DefaultModelName;
        }

        return candidate;
    }

    /// <summary>
    /// Builds the Google AI Studio generateContent REST endpoint URL for the resolved model.
    /// </summary>
    public static string GetGenerateContentUrl(string modelName)
    {
        return $"{GeminiBaseUrl}/{ResolveModelName(modelName)}:generateContent";
    }

    /// <summary>
    /// Returns the model to use for a given retry attempt, falling back to FallbackModelName after primary retries hit 503/429/404.
    /// </summary>
    public static string ResolveModelForAttempt(string primaryModel, int attemptIndex, long lastResponseCode)
    {
        string resolvedPrimary = ResolveModelName(primaryModel);
        bool shouldFallback = attemptIndex >= 2 &&
                              (lastResponseCode == 503 || lastResponseCode == 429 || lastResponseCode == 404);

        if (shouldFallback && !string.Equals(resolvedPrimary, FallbackModelName, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning($"Primary Gemini model '{resolvedPrimary}' returned HTTP {lastResponseCode}; falling back to '{FallbackModelName}'.");
            return FallbackModelName;
        }

        return resolvedPrimary;
    }

    /// <summary>
    /// Applies standard JSON and Google AI Studio API key headers to a UnityWebRequest.
    /// </summary>
    public static void ApplyGoogleAuthHeaders(UnityWebRequest req, string apiKey)
    {
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("x-goog-api-key", (apiKey ?? string.Empty).Trim());
    }

    public static bool IsTransientHttpError(long responseCode, UnityWebRequest.Result result)
    {
        return responseCode == 0 ||
               result == UnityWebRequest.Result.ConnectionError ||
               responseCode == 429 ||
               (responseCode >= 500 && responseCode <= 599);
    }
}

/// <summary>
/// Shared Google AI Studio (Gemini REST API) payload builder and response parser.
/// </summary>
public static class GeminiApiUtility
{
    public static string BuildTextRequestJson(
        string systemPersona,
        string userMessage,
        float temperature = 1f,
        bool jsonResponse = true,
        int maxOutputTokens = 0)
    {
        var sb = new StringBuilder();
        sb.Append('{');

        if (!string.IsNullOrWhiteSpace(systemPersona))
        {
            var sys = new SystemInstruction
            {
                parts = new List<TextPart> { new TextPart { text = systemPersona } }
            };
            sb.Append("\"system_instruction\":");
            sb.Append(JsonUtility.ToJson(sys));
            sb.Append(',');
        }

        var userContent = new ContentBlock
        {
            role = "user",
            parts = new List<TextPart> { new TextPart { text = userMessage ?? string.Empty } }
        };
        sb.Append("\"contents\":[");
        sb.Append(JsonUtility.ToJson(userContent));
        sb.Append("],\"generationConfig\":{");
        sb.Append("\"temperature\":");
        sb.Append(temperature.ToString(CultureInfo.InvariantCulture));

        if (jsonResponse)
            sb.Append(",\"responseMimeType\":\"application/json\"");

        if (maxOutputTokens > 0)
        {
            sb.Append(",\"maxOutputTokens\":");
            sb.Append(maxOutputTokens);
        }

        sb.Append("}}");
        return sb.ToString();
    }

    public static string BuildAudioTranscriptionRequestJson(
        string prompt,
        byte[] audioBytes,
        string mimeType = "audio/wav",
        float temperature = 0f)
    {
        string promptPartJson = JsonUtility.ToJson(new TextPart { text = prompt ?? string.Empty });
        string audioPartJson = JsonUtility.ToJson(new InlineDataPart
        {
            inlineData = new InlineData
            {
                mimeType = string.IsNullOrWhiteSpace(mimeType) ? "audio/wav" : mimeType,
                data = Convert.ToBase64String(audioBytes)
            }
        });

        return $"{{\"contents\":[{{\"role\":\"user\",\"parts\":[{promptPartJson},{audioPartJson}]}}],\"generationConfig\":{{\"temperature\":{temperature.ToString(CultureInfo.InvariantCulture)}}}}}";
    }

    public static bool ExtractTextFromGeminiResponse(string rawJson, out string extractedText)
    {
        extractedText = string.Empty;
        if (string.IsNullOrWhiteSpace(rawJson))
            return false;

        GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(rawJson);
        if (response == null || response.candidates == null || response.candidates.Length == 0)
            return false;

        Candidate firstCandidate = response.candidates[0];
        if (firstCandidate == null || firstCandidate.content == null || firstCandidate.content.parts == null)
            return false;

        var sb = new StringBuilder();
        foreach (ResponsePart part in firstCandidate.content.parts)
        {
            // Skip internal thinking parts emitted by reasoning-capable Gemini models
            if (part == null || part.thought || string.IsNullOrEmpty(part.text))
                continue;

            sb.Append(part.text);
        }

        extractedText = sb.ToString();
        return !string.IsNullOrEmpty(extractedText);
    }

    public static string CleanJsonContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return "{}";

        string cleaned = content.Trim();
        if (cleaned.Contains("```"))
        {
            cleaned = cleaned.Replace("```json", string.Empty)
                             .Replace("```JSON", string.Empty)
                             .Replace("```", string.Empty)
                             .Trim();
        }

        int firstBrace = cleaned.IndexOf('{');
        int lastBrace = cleaned.LastIndexOf('}');
        if (firstBrace != -1 && lastBrace > firstBrace)
            cleaned = cleaned.Substring(firstBrace, lastBrace - firstBrace + 1).Trim();

        return string.IsNullOrEmpty(cleaned) ? "{}" : cleaned;
    }

    public static string FormatFriendlyError(long statusCode, string responseBody)
    {
        if (statusCode == 0)
            return "خطا: اینترنت قطع است یا اتصال به سرور گوگل برقرار نشد.";

        if (statusCode == 400)
        {
            if (!string.IsNullOrEmpty(responseBody) &&
                responseBody.IndexOf("API_KEY_INVALID", StringComparison.OrdinalIgnoreCase) >= 0)
                return "خطا: کلید API نامعتبر است (400).";

            return "خطا: کلید یا درخواست نامعتبر است (400).";
        }

        if (statusCode == 401 || statusCode == 403)
            return $"خطا: کلید مجوز دسترسی ندارد یا غیرفعال است ({statusCode}).";

        if (statusCode == 404)
            return "خطا: مدل انتخاب‌شده یافت نشد (404).";

        if (statusCode == 429)
            return "خطا: سهمیه یا محدودیت درخواست کلید پر شده است (429).";

        if (statusCode == 503)
            return "خطا: سرور مدل گوگل موقتاً شلوغ است (503). کمی بعد دوباره امتحان کنید.";

        return $"خطای ناشناخته: {statusCode}";
    }

    public static bool HasValidModelsList(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            return false;

        try
        {
            ModelListResponse list = JsonUtility.FromJson<ModelListResponse>(rawJson);
            return list != null && list.models != null && list.models.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    [Serializable]
    private class ModelListResponse
    {
        public ModelListItem[] models;
    }

    [Serializable]
    private class ModelListItem
    {
        public string name;
    }

    [Serializable]
    private class TextPart
    {
        public string text;
    }

    [Serializable]
    private class InlineData
    {
        public string mimeType;
        public string data;
    }

    [Serializable]
    private class InlineDataPart
    {
        public InlineData inlineData;
    }

    [Serializable]
    private class ContentBlock
    {
        public string role;
        public List<TextPart> parts;
    }

    [Serializable]
    private class SystemInstruction
    {
        public List<TextPart> parts;
    }

    [Serializable]
    private class GeminiResponse
    {
        public Candidate[] candidates;
    }

    [Serializable]
    private class Candidate
    {
        public ResponseContent content;
    }

    [Serializable]
    private class ResponseContent
    {
        public ResponsePart[] parts;
    }

    [Serializable]
    private class ResponsePart
    {
        public string text;
        public bool thought;
    }
}