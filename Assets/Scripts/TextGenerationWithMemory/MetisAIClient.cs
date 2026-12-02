using UnityEngine;
using UnityEngine.Networking;

public class MetisAIClient : BaseAIMemory
{
    [Header("Google Gemini Config")]
    // نام مدل چت‌بات (پیش‌فرض: gemini-3.5-flash-lite)
    public string modelName = MetisConfig.DefaultModelName;

    protected override string GetApiUrl()
    {
        return MetisConfig.GetGenerateContentUrl(modelName);
    }

    protected override string GetApiUrlForAttempt(int attemptIndex, long lastResponseCode)
    {
        string resolvedModel = MetisConfig.ResolveModelForAttempt(modelName, attemptIndex, lastResponseCode);
        return MetisConfig.GetGenerateContentUrl(resolvedModel);
    }

    protected override string GetJsonPayload(string promptWithContext)
    {
        return GeminiApiUtility.BuildTextRequestJson(
            systemPersona,
            promptWithContext,
            temperature: 1f,
            jsonResponse: true
        );
    }

    protected override string ParseResponse(string jsonResponse)
    {
        try
        {
            if (GeminiApiUtility.ExtractTextFromGeminiResponse(jsonResponse, out string content))
            {
                return GeminiApiUtility.CleanJsonContent(content);
            }

            Debug.LogWarning("Google Gemini returned no text candidates. Raw JSON: " + jsonResponse);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Gemini Parse Error: " + e.Message);
            Debug.LogWarning("Raw JSON: " + jsonResponse);
        }
        return "{}";
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        MetisConfig.ApplyGoogleAuthHeaders(req, apiKey);
    }

    // --- منوی راست کلیک برای دریافت مدل‌های گوگل جمنای ---
    [ContextMenu("Print Available Models")]
    public void PrintMetisModels()
    {
        StartCoroutine(FetchModelList());
    }

    private System.Collections.IEnumerator FetchModelList()
    {
        string url = MetisConfig.GeminiBaseUrl;
        Debug.Log("Fetching Google Gemini models from: " + url);

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.certificateHandler = new BypassCertificateHandler();
            req.SetRequestHeader("x-goog-api-key", apiKey);
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("<color=green>--- GOOGLE GEMINI MODELS ---</color>");
                string json = req.downloadHandler.text;
                ModelListWrapper list = JsonUtility.FromJson<ModelListWrapper>(json);
                if (list != null && list.models != null)
                {
                    foreach (var model in list.models)
                        Debug.Log($"Model ID: <color=yellow><b>{model.name}</b></color> ({model.displayName})");
                }
            }
            else
            {
                Debug.LogError("Error fetching models: " + req.error + " | " + req.downloadHandler?.text);
            }
        }
    }

    [System.Serializable] private class ModelListWrapper { public ModelInfo[] models; }
    [System.Serializable] private class ModelInfo { public string name; public string displayName; }
}