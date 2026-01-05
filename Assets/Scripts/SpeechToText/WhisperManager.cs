using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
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
        Groq,
        Deepgram
    }
    [Serializable]
public class DGWord
{
    public string word;
    public float start;
    public float end;
    public float confidence;
    public string punctuated_word;
}
[Header("AI Bridge")]
[SerializeField] private BaseAIMemory aiMemory;   // همون MetisAIClient (یا هر کلاسی که از BaseAIMemory ارث می‌بره)
[SerializeField] private bool autoSubmitToAI = true;


[Serializable]
public class DGAlternative
{
    public string transcript;
    public float confidence;
    public DGWord[] words;
}

[Serializable]
public class DGChannel
{
    public DGAlternative[] alternatives;
}

[Serializable]
public class DGResults
{
    public DGChannel[] channels;
}

[Serializable]
public class DeepgramResponse
{
    public DGResults results;
}

    [Header("General")]
    public STTProvider provider = STTProvider.NLPCloud;

    [TextArea]
    public string lastTranscript;

    [Header("UI")]
    public TMP_Text transcriptText;   // در Inspector ست کن (می‌تواند RTLTMP هم باشد)

    // =========================================================
    //  NLP Cloud
    // =========================================================
    [Header("NLP Cloud Settings")]
    [SerializeField] private string nlpCloudApiKey = "YOUR_NLPCLOUD_TOKEN";

    [Tooltip("کد زبان: fa برای فارسی، en برای انگلیسی... (برای هر ۳ سرویس)")]
    [SerializeField] private string inputLanguageCode = "fa";



   

    // =========================================================
    //  Groq Whisper
    // =========================================================
    [Header("Groq Settings")]
    [SerializeField] private string groqApiKey = "YOUR_GROQ_API_KEY";

    [Tooltip("مدل Groq Whisper، مثلا whisper-large-v3-turbo")]
    [SerializeField] private string groqModelName = "whisper-large-v3-turbo";

    private const string GroqUrl = "https://api.groq.com/openai/v1/audio/transcriptions";

    [Serializable]
    private class GroqTranscriptionResponse
    {
        public string text;
        // اگر verbose_json استفاده کردی، می‌شود فیلدهای more اضافه کرد
    }

    // =========================================================
    //  Deepgram
    // =========================================================
   // --------- تنظیمات Deepgram ---------
[Header("Deepgram Settings")]
[SerializeField] private string deepgramApiKey = "YOUR_DEEPGRAM_API_KEY";

// مدل را از این دراپ‌داون در Inspector انتخاب می‌کنی
[SerializeField] private DeepgramModel deepgramModel = DeepgramModel.WhisperCloud;

// زبان ورودی برای Deepgram (fa, en, ...)
// اگر خالی باشد Deepgram خودش تشخیص می‌دهد
[SerializeField] private string deepgramLanguage = "fa";

// فعال کردن Smart Format (اعداد، نقطه‌گذاری و ...)
[SerializeField] private bool deepgramSmartFormat = true;

// آدرس پایه‌ی Deepgram برای pre-recorded
private const string DeepgramBaseUrl = "https://api.deepgram.com/v1/listen";

    [Serializable]
    private class DeepgramAlternative
    {
        public string transcript;
    }

    [Serializable]
    private class DeepgramChannel
    {
        public DeepgramAlternative[] alternatives;
    }

    [Serializable]
    private class DeepgramResults
    {
        public DeepgramChannel[] channels;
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

            case STTProvider.Groq:
                yield return TranscribeWithGroq(wavData);
                break;
                case STTProvider.Deepgram:
                yield return TranscribeWithDeepgram(wavData);
                break;
        }
    }

    // =========================================================
    //  NLP Cloud
    // =========================================================
    // یک HttpClient مشترک (درست‌ترین حالت)
private static readonly HttpClient _http = new HttpClient(new HttpClientHandler
{
    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
})
{
    Timeout = TimeSpan.FromSeconds(45)
};

[Header("NLP Cloud Settings")]
[SerializeField] private List<string> nlpCloudApiKeys = new List<string>
{
    "KEY1",
    "KEY2",
    "KEY3"
};

[SerializeField] private int currentApiKeyIndex = 0;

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

// -------------------- تنظیمات Retry --------------------
[SerializeField] private int maxTotalAttempts = 6;          // مجموع تلاش‌ها (بین همه keyها)
[SerializeField] private float baseRetryDelaySec = 0.8f;    // مکث پایه
[SerializeField] private float maxRetryDelaySec = 6f;       // سقف مکث

// ============ Coroutine اصلی ============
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

// ============ منطق Robust: retry + rotate keys ============
private async Task<string> TranscribeWithNlpCloud_Robust(byte[] wavData)
{
    if (nlpCloudApiKeys == null || nlpCloudApiKeys.Count == 0)
        throw new InvalidOperationException("NLP Cloud api key list is empty.");

    // ساخت بدنه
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

            // ---------- LOG ----------
            Debug.Log($"[NLP Cloud] Attempt {attempt}/{maxTotalAttempts} | KeyIndex={currentApiKeyIndex} | HTTP={(int)statusCode}");
            if (!string.IsNullOrWhiteSpace(body))
                Debug.Log($"[NLP Cloud] Body snippet: {Truncate(body, 220)}");

            // ---------- موفق ----------
            if ((int)statusCode >= 200 && (int)statusCode <= 299)
                return body;

            // ---------- Rate Limit ----------
            // NLPCloud ممکنه 429 بده یا حتی متن Rate limit بده
            if (statusCode == HttpStatusCode.TooManyRequests ||
                BodyLooksLikeRateLimit(body))
            {
                RotateKey();
                // برای rate limit بهتره سریع پشت‌سرهم نزنی
                await DelayWithBackoff(attempt, extra: 1.5f).ConfigureAwait(false);
                continue;
            }

            // ---------- Unauthorized / Forbidden (کلید مشکل دارد) ----------
            if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
            {
                RotateKey();
                // اینجا نیاز نیست خیلی منتظر بمونی
                await DelayWithBackoff(attempt, extra: 0.2f).ConfigureAwait(false);
                continue;
            }

            // ---------- خطاهای موقتی سرور ----------
            // 5xx معمولاً قابل retry هست
            if ((int)statusCode >= 500 && (int)statusCode <= 599)
            {
                await DelayWithBackoff(attempt).ConfigureAwait(false);
                continue;
            }

            // ---------- 400/404 و امثالهم: معمولاً مشکل ورودی است، retry فایده ندارد ----------
            throw new HttpRequestException($"NLP Cloud non-retryable HTTP {(int)statusCode}: {body}");
        }
        catch (TaskCanceledException ex)
        {
            // Timeout هم از این جنس می‌آد
            lastException = ex;
            Debug.LogWarning($"[NLP Cloud] Timeout/Cancelled on attempt {attempt}. Retrying...");
            await DelayWithBackoff(attempt).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            // خطای شبکه / قطع ارتباط
            lastException = ex;
            Debug.LogWarning($"[NLP Cloud] Network/HTTP exception on attempt {attempt}: {ex.Message}");
            await DelayWithBackoff(attempt).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            lastException = ex;
            Debug.LogError($"[NLP Cloud] Unexpected exception: {ex.Message}");
            // اینجا معمولاً retry کورکورانه نکن
            break;
        }
    }

    throw new Exception("[NLP Cloud] All attempts failed.", lastException);
}

// ============ ارسال HTTP/1.1 ============
private async Task<(HttpStatusCode code, string body)> SendNlpCloudHttp11(string json, string apiKey)
{
    using var req = new HttpRequestMessage(HttpMethod.Post, NlpCloudUrl);

    req.Headers.TryAddWithoutValidation("Authorization", "Token " + apiKey);

    // کلید اصلی دور زدن HTTP/2
    req.Version = new Version(1, 1);
    req.Headers.ConnectionClose = true;

    req.Content = new StringContent(json, Encoding.UTF8, "application/json");

    using var resp = await _http.SendAsync(req).ConfigureAwait(false);
    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

    return (resp.StatusCode, body);
}

// ============ ابزارها ============
private void RotateKey()
{
    currentApiKeyIndex = (currentApiKeyIndex + 1) % nlpCloudApiKeys.Count;
    Debug.Log($"[NLP Cloud] Rotating key -> new KeyIndex={currentApiKeyIndex}");
}

private async Task DelayWithBackoff(int attempt, float extra = 0f)
{
    // backoff نمایی + یک مقدار jitter کوچک (تصادفی)
    // attempt=1 => ~0.8s ، attempt=2 => ~1.6s ...
    float exp = baseRetryDelaySec * Mathf.Pow(2f, attempt - 1);
    float jitter = UnityEngine.Random.Range(0f, 0.35f);
    float delay = Mathf.Min(maxRetryDelaySec, exp + jitter + extra);

    Debug.Log($"[NLP Cloud] Waiting {delay:0.00}s before retry...");
    await Task.Delay(TimeSpan.FromSeconds(delay)).ConfigureAwait(false);
}

private static bool BodyLooksLikeRateLimit(string body)
{
    if (string.IsNullOrWhiteSpace(body)) return false;

    // همون متنی که خودت دیدی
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
    //  Groq Whisper
    // =========================================================
    private IEnumerator TranscribeWithGroq(byte[] wavData)
    {
        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wavData, "audio.wav", "audio/wav");
        form.AddField("model", groqModelName);

        if (!string.IsNullOrWhiteSpace(inputLanguageCode))
            form.AddField("language", inputLanguageCode);

        form.AddField("response_format", "json");

        using (UnityWebRequest www = UnityWebRequest.Post(GroqUrl, form))
        {
            www.SetRequestHeader("Authorization", "Bearer " + groqApiKey);

            www.chunkedTransfer = false;
            www.useHttpContinue = false;

            Debug.Log("Sending ASR request to Groq...");
            yield return www.SendWebRequest();

            Debug.Log($"[Groq] HTTP Code: {www.responseCode}, Result: {www.result}");
            Debug.Log("[Groq] Raw body: " + www.downloadHandler.text);

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[Groq] Error: " + www.error);
                yield break;
            }

            GroqTranscriptionResponse result = null;
            try
            {
                result = JsonUtility.FromJson<GroqTranscriptionResponse>(www.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogError("Groq JSON parse failed: " + e.Message);
                yield break;
            }

            if (result != null)
            {
                SetTranscript(result.text);
            }
            else
            {
                Debug.LogError("Groq parsed result is null. JSON was:\n" + www.downloadHandler.text);
            }
        }
    }
    // =========================================================
    //  Deepgram
    // =========================================================
    // انتخاب مدل Deepgram
    public enum DeepgramModel
    {
        Flux,
        Nova3,
        Nova2,
        Nova,
        Enhanced,
        Base,
        WhisperCloud
    }
    private string GetDeepgramModelId()
{
    switch (deepgramModel)
    {
        case DeepgramModel.Flux:         return "flux";
        case DeepgramModel.Nova3:       return "nova-3";
        case DeepgramModel.Nova2:       return "nova-2";
        case DeepgramModel.Nova:        return "nova";
        case DeepgramModel.Enhanced:    return "enhanced";
        case DeepgramModel.Base:        return "base";
        case DeepgramModel.WhisperCloud:return "whisper";   // اگر قبلاً مدلی که جواب داد چیز دیگه‌ای بود، همینجا عوضش کن
        default:                        return "nova-3";
    }
}
    private IEnumerator TranscribeWithDeepgram(byte[] wavData)
{
    int retryCount = 0;
    int maxRetries = 3;

RetryLabel:

    string url = DeepgramBaseUrl + "?model=" + GetDeepgramModelId();

    if (!string.IsNullOrWhiteSpace(deepgramLanguage))
        url += "&language=" + UnityWebRequest.EscapeURL(deepgramLanguage);

    if (deepgramSmartFormat)
        url += "&smart_format=true";

    using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
    {
        www.uploadHandler   = new UploadHandlerRaw(wavData);
        www.downloadHandler = new DownloadHandlerBuffer();

        www.SetRequestHeader("Authorization", "Token " + deepgramApiKey);
        www.SetRequestHeader("Content-Type", "audio/wav");

        www.chunkedTransfer = false;
        www.useHttpContinue = false;

        Debug.Log($"Sending ASR request to Deepgram... (Try {retryCount+1}/{maxRetries})");
        yield return www.SendWebRequest();

        Debug.Log($"[Deepgram] HTTP Code: {www.responseCode}, Result: {www.result}");
        Debug.Log("[Deepgram] Error: " + www.error);
        Debug.Log("[Deepgram] Raw body: " + www.downloadHandler.text);

        //================ Error & Retry handling ================
        if (www.result != UnityWebRequest.Result.Success || string.IsNullOrWhiteSpace(www.downloadHandler.text))
        {
            Debug.LogError("[Deepgram] Request failed.");

            if (retryCount < maxRetries)
            {
                retryCount++;
                Debug.Log($"Retrying Deepgram in 1.5s... ({retryCount}/{maxRetries})");

                yield return new WaitForSeconds(1.5f);
                goto RetryLabel;      // دوباره درخواست ارسال می‌شود
            }
            else
            {
                Debug.LogError("[Deepgram] Max retries reached. Giving up.");
                yield break;
            }
        }
        //=======================================================


        DeepgramResponse resp = null;
        try
        {
            resp = JsonUtility.FromJson<DeepgramResponse>(www.downloadHandler.text);
        }
        catch (Exception e)
        {
            Debug.LogError("[Deepgram] JSON parse failed: " + e.Message);
            yield break;
        }

        if (resp?.results?.channels != null &&
            resp.results.channels.Length > 0 &&
            resp.results.channels[0].alternatives.Length > 0)
        {
            string transcript = resp.results.channels[0].alternatives[0].transcript;
            SetTranscript(transcript);
        }
        else
        {
            Debug.LogError("[Deepgram] No transcript found.");
        }
    }
}

    // =========================================================
    //  آپدیت UI
    // =========================================================
    private void SetTranscript(string text)
    {
        lastTranscript = text;

        // if (transcriptText != null)
        //     transcriptText.text = text;
        // else
        //     Debug.LogWarning("transcriptText is NULL in inspector!");

        Debug.Log("Transcript: " + text);

        // ✅ این خط اتصال به سیستم NPC
        if (autoSubmitToAI && aiMemory != null)
            aiMemory.SubmitVoiceMessage(text);
    }

}