using System;
using System.Collections;
using System.Text;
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

    private const string NlpCloudUrl = "https://api.nlpcloud.io/v1/gpu/whisper/asr";

    [Serializable]
    private class NlpAsrRequest
    {
        public string encoded_file;
        public string input_language;
    }

    [Serializable]
    private class NlpSegment
    {
        public int id;
        public float start;
        public float end;
        public string text;
    }

    [Serializable]
    private class NlpAsrResponse
    {
        public string text;
        public float duration;
        public string language;
        public NlpSegment[] segments;
    }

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
    private IEnumerator TranscribeWithNlpCloud(byte[] wavData)
    {
        string base64 = Convert.ToBase64String(wavData);

        var reqBody = new NlpAsrRequest
        {
            encoded_file   = base64,
            input_language = string.IsNullOrWhiteSpace(inputLanguageCode) ? null : inputLanguageCode
        };

        string json = JsonUtility.ToJson(reqBody);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest www = new UnityWebRequest(NlpCloudUrl, "POST"))
        {
            www.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();

            www.SetRequestHeader("Authorization", "Token " + nlpCloudApiKey);
            www.SetRequestHeader("Content-Type", "application/json");

            www.chunkedTransfer = false;
            www.useHttpContinue = false;

            Debug.Log("Sending ASR request to NLP Cloud...");
            yield return www.SendWebRequest();

            Debug.Log($"[NLP Cloud] HTTP Code: {www.responseCode}, Result: {www.result}");
            Debug.Log("[NLP Cloud] Error: " + www.error);
            Debug.Log("[NLP Cloud] Raw body: " + www.downloadHandler.text);

            if (www.result != UnityWebRequest.Result.Success)
                yield break;

            NlpAsrResponse result = null;
            try
            {
                result = JsonUtility.FromJson<NlpAsrResponse>(www.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogError("NLP Cloud JSON parse failed: " + e.Message);
                yield break;
            }

            if (result != null)
            {
                SetTranscript(result.text);
            }
            else
            {
                Debug.LogError("NLP Cloud parsed result is null. JSON was:\n" + www.downloadHandler.text);
            }
        }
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

        if (transcriptText != null)
            transcriptText.text = text;
        else
            Debug.LogWarning("transcriptText is NULL in inspector!");

        Debug.Log("Transcript: " + text);
    }
}