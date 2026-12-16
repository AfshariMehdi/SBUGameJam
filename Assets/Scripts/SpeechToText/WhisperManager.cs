using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Events;

public class WhisperManager : MonoBehaviour
{
    // --------- انتخاب سرویس ---------
    public enum STTProvider
    {
        NLPCloud,
        [InspectorName("Google Gemini STT")]
        Metis_OpenAIProxy_STT
    }

    [Header("AI Bridge")]
    [SerializeField] private BaseAIMemory aiMemory;   // همون MetisAIClient (یا هر کلاسی که از BaseAIMemory ارث می‌بره)
    [SerializeField] private bool autoSubmitToAI = true;

    [Header("General")]
    public STTProvider provider = STTProvider.NLPCloud;

    [TextArea]
    public string lastTranscript;

    [Header("UI")]
    public TMP_Text transcriptText;   // در Inspector ست کن (می‌تواند RTLTMP هم باشد)

    [Header ("Events")]
    public UnityEvent onSendStarted;
    public UnityEvent onSendFinished;

    [Header("NLP Cloud Settings")]
    [SerializeField] private List<string> nlpCloudApiKeys = new List<string>
    {
        "KEY1",
        "KEY2",
        "KEY3"
    };

    [SerializeField] private int currentApiKeyIndex = 0;

    [Tooltip("کد زبان: fa برای فارسی، en برای انگلیسی... (برای NLPCloud/Metis)")]
    [SerializeField] private string inputLanguageCode = "fa";

    private const string NlpCloudUrl = "https://api.nlpcloud.io/v1/gpu/whisper/asr";

    [Serializable]
    private class NlpAsrRequest
    {
        public string encoded_file;
        public string input_language;
    }

    [Serializable]
    private class NlpAsrResponse
    {
        public string text;
        public float duration;
        public string language;
    }

    // یک HttpClient مشترک (برای NLP Cloud)
    private static readonly HttpClient _http = new HttpClient(new HttpClientHandler
    {
        AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
    })
    {
        Timeout = TimeSpan.FromSeconds(45)
    };

    // -------------------- تنظیمات Retry --------------------
    [Header("NLP Cloud Retry")]
    [SerializeField] private int maxTotalAttempts = 6;          // مجموع تلاش‌ها (بین همه keyها)
    [SerializeField] private float baseRetryDelaySec = 0.8f;    // مکث پایه
    [SerializeField] private float maxRetryDelaySec = 6f;       // سقف مکث

    // =========================================================
    //  Google Gemini STT (Multimodal Audio Transcription)
    // =========================================================
    [Header("Google Gemini STT")]
    [SerializeField] private string geminiSttModelName = MetisConfig.DefaultModelName;
    
    [Header("Mission Fail-Safe")]
    [SerializeField] private int failLimitToAutoComplete = 3;   // after N failed sends
    [SerializeField] private bool resetFailCountOnSuccess = true;
    
    public UnityEvent onFailLimitReached;  // hook this in Inspector to your mission complete
    public UnityEvent onTranscriptionFailed; // optional: UI feedback

    private int failCount;

    // =========================================================
    //  API اصلی که VoiceController صدا می‌زند
    // =========================================================
    public IEnumerator TranscribeAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            RegisterFailure("clip is null");
            yield break;
        }

        byte[] wavData = WavUtility.FromAudioClip(clip);
        if (wavData == null || wavData.Length == 0)
        {
            RegisterFailure("wavData is empty");
            yield break;
        }

        onSendStarted?.Invoke();

        bool success = false;

        switch (provider)
        {
            case STTProvider.NLPCloud:
                yield return TranscribeWithNlpCloud(wavData, s => success = s);
                break;

            case STTProvider.Metis_OpenAIProxy_STT:
                yield return TranscribeWithGoogleGemini_STT(wavData, s => success = s);
                break;
        }

        if (!success)
            RegisterFailure("provider returned no transcript");

        onSendFinished?.Invoke();
    }


    private IEnumerator TranscribeWithNlpCloud(byte[] wavData, Action<bool> done)
    {
        var task = TranscribeWithNlpCloud_Robust(wavData);

        while (!task.IsCompleted)
            yield return null;

        if (task.IsFaulted)
        {
            RegisterFailure("[NLP Cloud] " + task.Exception?.GetBaseException().Message);
            done?.Invoke(false);
            yield break;
        }

        var rawJson = task.Result;

        NlpAsrResponse result = null;
        try { result = JsonUtility.FromJson<NlpAsrResponse>(rawJson); }
        catch (Exception e)
        {
            RegisterFailure("[NLP Cloud] JSON parse failed: " + e.Message);
            done?.Invoke(false);
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(result?.text))
        {
            SetTranscript(result.text);
            done?.Invoke(true);
        }
        else
        {
            RegisterFailure("[NLP Cloud] transcript empty");
            done?.Invoke(false);
        }
    }


    private async Task<string> TranscribeWithNlpCloud_Robust(byte[] wavData)
    {
        if (nlpCloudApiKeys == null || nlpCloudApiKeys.Count == 0)
            throw new InvalidOperationException("NLP Cloud api key list is empty.");

        string base64 = Convert.ToBase64String(wavData);
        var reqBody = new NlpAsrRequest
        {
            encoded_file = base64,
            input_language = string.IsNullOrWhiteSpace(inputLanguageCode) ? null : inputLanguageCode
        };
        string json = JsonUtility.ToJson(reqBody);

        Exception lastException = null;

        for (int attempt = 1; attempt <= maxTotalAttempts; attempt++)
        {
            string key = nlpCloudApiKeys[currentApiKeyIndex];

            try
            {
                var (statusCode, body) = await SendNlpCloudHttp11(json, key).ConfigureAwait(false);

                Debug.Log($"[NLP Cloud] Attempt {attempt}/{maxTotalAttempts} | KeyIndex={currentApiKeyIndex} | HTTP={(int)statusCode}");
                if (!string.IsNullOrWhiteSpace(body))
                    Debug.Log($"[NLP Cloud] Body snippet: {Truncate(body, 220)}");

                if ((int)statusCode >= 200 && (int)statusCode <= 299)
                    return body;

                if (statusCode == HttpStatusCode.TooManyRequests || BodyLooksLikeRateLimit(body))
                {
                    RotateKey();
                    await DelayWithBackoff(attempt, extra: 1.5f).ConfigureAwait(false);
                    continue;
                }

                if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
                {
                    RotateKey();
                    await DelayWithBackoff(attempt, extra: 0.2f).ConfigureAwait(false);
                    continue;
                }

                if ((int)statusCode >= 500 && (int)statusCode <= 599)
                {
                    await DelayWithBackoff(attempt).ConfigureAwait(false);
                    continue;
                }

                throw new HttpRequestException($"NLP Cloud non-retryable HTTP {(int)statusCode}: {body}");
            }
            catch (TaskCanceledException ex)
            {
                lastException = ex;
                Debug.LogWarning($"[NLP Cloud] Timeout/Cancelled on attempt {attempt}. Retrying...");
                await DelayWithBackoff(attempt).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                lastException = ex;
                Debug.LogWarning($"[NLP Cloud] Network/HTTP exception on attempt {attempt}: {ex.Message}");
                await DelayWithBackoff(attempt).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                lastException = ex;
                Debug.LogError($"[NLP Cloud] Unexpected exception: {ex.Message}");
                break;
            }
        }

        throw new Exception("[NLP Cloud] All attempts failed.", lastException);
    }

    private async Task<(HttpStatusCode code, string body)> SendNlpCloudHttp11(string json, string apiKey)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, NlpCloudUrl);

        req.Headers.TryAddWithoutValidation("Authorization", "Token " + apiKey);

        // دور زدن HTTP/2
        req.Version = new Version(1, 1);
        req.Headers.ConnectionClose = true;

        req.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var resp = await _http.SendAsync(req).ConfigureAwait(false);
        string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

        return (resp.StatusCode, body);
    }

    private void RotateKey()
    {
        currentApiKeyIndex = (currentApiKeyIndex + 1) % nlpCloudApiKeys.Count;
        Debug.Log($"[NLP Cloud] Rotating key -> new KeyIndex={currentApiKeyIndex}");
    }

    private async Task DelayWithBackoff(int attempt, float extra = 0f)
    {
        float exp = baseRetryDelaySec * Mathf.Pow(2f, attempt - 1);
        float jitter = UnityEngine.Random.Range(0f, 0.35f);
        float delay = Mathf.Min(maxRetryDelaySec, exp + jitter + extra);

        Debug.Log($"[NLP Cloud] Waiting {delay:0.00}s before retry...");
        await Task.Delay(TimeSpan.FromSeconds(delay)).ConfigureAwait(false);
    }

    private static bool BodyLooksLikeRateLimit(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return false;

        return body.IndexOf("Rate limit", StringComparison.OrdinalIgnoreCase) >= 0
            || body.IndexOf("maximum number of requests", StringComparison.OrdinalIgnoreCase) >= 0
            || body.IndexOf("Too Many Requests", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (s.Length <= max) return s;
        return s.Substring(0, max) + "...";
    }

    // =========================================================
    //  Google Gemini STT (Audio Transcription via generateContent)
    // =========================================================
    private IEnumerator TranscribeWithGoogleGemini_STT(byte[] wavData, Action<bool> done)
    {
        if (wavData == null || wavData.Length == 0)
        {
            RegisterFailure("[GeminiSTT] wavData is empty");
            done?.Invoke(false);
            yield break;
        }

        string token = MetisConfig.GetApiKey();
        if (string.IsNullOrWhiteSpace(token))
        {
            RegisterFailure("[GeminiSTT] Google AI Studio API key is empty");
            done?.Invoke(false);
            yield break;
        }

        string lang = string.IsNullOrWhiteSpace(inputLanguageCode) ? "fa" : inputLanguageCode.Trim();
        string prompt = $"Transcribe the exact spoken words in this audio (language code: {lang}). Return ONLY the spoken words as plain text with no extra explanation or quotes.";
        string jsonPayload = GeminiApiUtility.BuildAudioTranscriptionRequestJson(prompt, wavData, "audio/wav", 0f);

        const int maxSttAttempts = 3;
        long lastResponseCode = 0;

        for (int attempt = 0; attempt < maxSttAttempts; attempt++)
        {
            string attemptModel = MetisConfig.ResolveModelForAttempt(geminiSttModelName, attempt, lastResponseCode);
            string url = MetisConfig.GetGenerateContentUrl(attemptModel);

            using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.certificateHandler = new BypassCertificateHandler();
                MetisConfig.ApplyGoogleAuthHeaders(req, token);

                yield return req.SendWebRequest();

                string body = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;

                if (req.result != UnityWebRequest.Result.Success)
                {
                    lastResponseCode = req.responseCode;
                    bool canRetry = attempt + 1 < maxSttAttempts && MetisConfig.IsTransientHttpError(req.responseCode, req.result);
                    if (canRetry)
                    {
                        Debug.LogWarning($"[GeminiSTT] Transient HTTP {req.responseCode} on attempt {attempt + 1}; retrying...");
                        yield return new WaitForSeconds(req.responseCode == 429 || req.responseCode == 503 ? 1.5f : 1f);
                        continue;
                    }

                    RegisterFailure($"[GeminiSTT] Request failed (HTTP {req.responseCode}): {req.error} | {Truncate(body, 220)}");
                    done?.Invoke(false);
                    yield break;
                }

                string transcript = string.Empty;
                try
                {
                    if (!GeminiApiUtility.ExtractTextFromGeminiResponse(body, out transcript))
                        transcript = string.Empty;
                }
                catch (Exception e)
                {
                    RegisterFailure("[GeminiSTT] JSON parse failed: " + e.Message);
                    done?.Invoke(false);
                    yield break;
                }

                transcript = (transcript ?? string.Empty).Trim().Trim('"', '«', '»');
                if (string.IsNullOrWhiteSpace(transcript))
                {
                    RegisterFailure("[GeminiSTT] Empty transcript");
                    done?.Invoke(false);
                    yield break;
                }

                SetTranscript(transcript);
                done?.Invoke(true);
                yield break;
            }
        }
    }

    // =========================================================
    //  Update UI / Bridge
    // =========================================================
    private void SetTranscript(string text)
    {
        RegisterSuccess();
        
        lastTranscript = text;
        Debug.Log("Transcript: " + text);

        if (autoSubmitToAI && aiMemory != null)
            aiMemory.SubmitVoiceMessage(text);
    }

    private void RegisterFailure(string reason)
    {
        failCount++;
        Debug.LogWarning($"[WhisperManager] Transcription failed ({failCount}/{failLimitToAutoComplete}). Reason: {reason}");

        onTranscriptionFailed?.Invoke();

        if (failLimitToAutoComplete > 0 && failCount >= failLimitToAutoComplete)
        {
            Debug.LogWarning("[WhisperManager] Fail limit reached -> auto completing mission.");
            onFailLimitReached?.Invoke();
        }
    }

    private void RegisterSuccess()
    {
        if (resetFailCountOnSuccess)
            failCount = 0;
    }
}