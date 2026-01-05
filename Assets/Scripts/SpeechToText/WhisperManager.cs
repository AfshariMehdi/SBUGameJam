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

public class WhisperManager : MonoBehaviour
{
    // --------- انتخاب سرویس ---------
    public enum STTProvider
    {
        NLPCloud,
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

    // =========================================================
    //  NLP Cloud (همون نسخه خودت - دست نزن)
    // =========================================================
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
    //  Metis OpenAI Proxy (Speech-to-Text ساده)
    //  مطابق داک: base_url = https://api.metisai.ir/openai/v1
    //  endpoint: POST /audio/transcriptions
    // =========================================================
    [Header("Metis OpenAI Proxy (STT)")]
    [SerializeField] private string metisApiKey = "YOUR_METIS_TOKEN";

    [Tooltip("داخل ایران: https://api.metisai.ir/openai/v1 | خارج/تحریم: https://api.tapsage.com/openai/v1")]
    [SerializeField] private string metisOpenAIBaseUrl = "https://api.tapsage.com/openai/v1";

    [Tooltip("طبق داک متیس برای STT: gpt-4o-transcribe (پیشنهادی)")]
    [SerializeField] private string metisSttModelName = "gpt-4o-transcribe";

    [Tooltip("اگر خطا دادی، اینو false کن تا language ارسال نشه")]
    [SerializeField] private bool metisSendLanguage = true;

    [Tooltip("اگر خطا دادی، اینو false کن تا response_format ارسال نشه")]
    [SerializeField] private bool metisSendResponseFormat = true;

    [Serializable]
    private class OpenAITranscriptionResponse
    {
        public string text;
    }

    // =========================================================
    //  API اصلی که VoiceController صدا می‌زند
    // =========================================================
    public IEnumerator TranscribeAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogError("TranscribeAudioClip: clip is null");
            yield break;
        }

        // AudioClip → WAV
        byte[] wavData = WavUtility.FromAudioClip(clip);
        if (wavData == null || wavData.Length == 0)
        {
            Debug.LogError("TranscribeAudioClip: wavData is empty");
            yield break;
        }

        switch (provider)
        {
            case STTProvider.NLPCloud:
                yield return TranscribeWithNlpCloud(wavData);
                break;

            case STTProvider.Metis_OpenAIProxy_STT:
                yield return TranscribeWithMetis_OpenAIProxy_STT(wavData);
                break;
        }
    }

    // =========================================================
    //  NLP Cloud (همون منطق خودت)  ✅ دست نخورده
    // =========================================================
    private IEnumerator TranscribeWithNlpCloud(byte[] wavData)
    {
        var task = TranscribeWithNlpCloud_Robust(wavData);

        while (!task.IsCompleted)
            yield return null;

        if (task.IsFaulted)
        {
            Debug.LogError("[NLP Cloud] Exception: " + task.Exception?.GetBaseException().Message);
            yield break;
        }

        var rawJson = task.Result;
        Debug.Log("[NLP Cloud] Raw body:\n" + rawJson);

        NlpAsrResponse result = null;
        try
        {
            result = JsonUtility.FromJson<NlpAsrResponse>(rawJson);
        }
        catch (Exception e)
        {
            Debug.LogError("[NLP Cloud] JSON parse failed: " + e.Message);
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(result?.text))
            SetTranscript(result.text);
        else
            Debug.LogError("[NLP Cloud] transcript empty. JSON:\n" + rawJson);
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
    //  Metis OpenAI Proxy STT (فقط STT ساده، بدون generate/storage/polling)
    // =========================================================
    private IEnumerator TranscribeWithMetis_OpenAIProxy_STT(byte[] wavData)
    {

        if (wavData == null || wavData.Length == 0)
        {
            Debug.LogError("[MetisSTT] wavData is empty.");
            yield break;
        }

        string token = (metisApiKey ?? "").Replace("\r", "").Replace("\n", "").Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            Debug.LogError("[MetisSTT] API key is empty.");
            yield break;
        }

        string baseUrl = (metisOpenAIBaseUrl ?? "").TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            Debug.LogError("[MetisSTT] metisOpenAIBaseUrl is empty.");
            yield break;
        }

        string url = baseUrl + "/audio/transcriptions";

        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wavData, "audio.wav", "audio/wav");
        form.AddField("model", string.IsNullOrWhiteSpace(metisSttModelName) ? "gpt-4o-transcribe" : metisSttModelName.Trim());

        // اختیاری‌ها
        if (metisSendResponseFormat)
            form.AddField("response_format", "json");

        if (metisSendLanguage && !string.IsNullOrWhiteSpace(inputLanguageCode))
            form.AddField("language", inputLanguageCode.Trim());

        Debug.Log($"[MetisSTT] POST {url} | model={metisSttModelName} | lang={(metisSendLanguage ? inputLanguageCode : "(disabled)")}");
        Debug.Log($"wav bytes = {wavData.Length}");
        Debug.Log($"header = {(char)wavData[0]}{(char)wavData[1]}{(char)wavData[2]}{(char)wavData[3]}"); // باید RIFF باشه

        using (UnityWebRequest req = UnityWebRequest.Post(url, form))
        {
            req.SetRequestHeader("Authorization", "Bearer " + token);

            // مثل کد چت‌ات
            req.chunkedTransfer = false;
            req.useHttpContinue = false;

            yield return req.SendWebRequest();

            string body = req.downloadHandler != null ? req.downloadHandler.text : "";

            Debug.Log($"[MetisSTT] HTTP {req.responseCode} | {req.result}");
            Debug.Log("[MetisSTT] Body: " + body);

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[MetisSTT] Request failed: " + req.error);
                yield break;
            }

            OpenAITranscriptionResponse parsed = null;
            try
            {
                parsed = JsonUtility.FromJson<OpenAITranscriptionResponse>(body);
            }
            catch (Exception e)
            {
                Debug.LogError("[MetisSTT] JSON parse failed: " + e.Message);
                yield break;
            }

            if (parsed == null || string.IsNullOrWhiteSpace(parsed.text))
            {
                Debug.LogError("[MetisSTT] Empty transcript or unexpected response. Raw: " + body);
                yield break;
            }

            SetTranscript(parsed.text);
        }
    }

    // =========================================================
    //  Update UI / Bridge
    // =========================================================
    private void SetTranscript(string text)
    {
        lastTranscript = text;

        // اگر UI می‌خوای:
        // if (transcriptText != null) transcriptText.text = text;

        Debug.Log("Transcript: " + text);

        if (autoSubmitToAI && aiMemory != null)
            aiMemory.SubmitVoiceMessage(text);
    }
}
