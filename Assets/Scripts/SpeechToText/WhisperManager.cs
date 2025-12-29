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
        Groq
    }

    [Header("General")]
    public STTProvider provider = STTProvider.NLPCloud;

    [TextArea]
    public string lastTranscript;

    [Header("UI")]
    public TMP_Text transcriptText;   // در Inspector ست کن (می‌تونه RTLTextMeshPro هم باشه)


    // --------- تنظیمات NLP Cloud ---------
    [Header("NLP Cloud Settings")]
    [SerializeField] private string nlpCloudApiKey = "YOUR_NLPCLOUD_TOKEN";
    
    [Tooltip("کد زبان: fa برای فارسی، en برای انگلیسی... (NLP Cloud & Groq)")]
    [SerializeField] private string inputLanguageCode = "fa";

    // این همون آدرس فعلیه که باهاش جواب گرفتی:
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
        // تو JSON words هم هست، اگر لازم شد بعداً اضافه می‌کنیم
    }


    // --------- تنظیمات Groq ---------
    [Header("Groq Settings")]
    [SerializeField] private string groqApiKey = "YOUR_GROQ_API_KEY";

    [Tooltip("مدل Groq Whisper، مثلاً whisper-large-v3-turbo")]
    [SerializeField] private string groqModelName = "whisper-large-v3-turbo";

    private const string GroqUrl = "https://api.groq.com/openai/v1/audio/transcriptions";

    [Serializable]
    private class GroqTranscriptionResponse
    {
        public string text;
        // اگر verbose_json بخوای، اینجا می‌تونیم segments/words اضافه کنیم
    }


    // ================== API اصلی که از بیرون صدا می‌زنی ==================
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

        // بر اساس provider، به یکی از سرویس‌ها می‌رویم
        switch (provider)
        {
            case STTProvider.NLPCloud:
                yield return TranscribeWithNlpCloud(wavData);
                break;

            case STTProvider.Groq:
                yield return TranscribeWithGroq(wavData);
                break;
        }
    }


    // ================== پیاده‌سازی NLP Cloud ==================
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

            // برای بعضی ترکیب‌های Unity/HTTP2 مفیده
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


    // ================== پیاده‌سازی Groq Whisper ==================
    private IEnumerator TranscribeWithGroq(byte[] wavData)
    {
        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wavData, "audio.wav", "audio/wav");
        form.AddField("model", groqModelName);

        if (!string.IsNullOrWhiteSpace(inputLanguageCode))
            form.AddField("language", inputLanguageCode);   // 'fa', 'en', ...

        form.AddField("response_format", "json");
        // اگر بعداً timestamp خواستی:
        //form.AddField("response_format", "verbose_json");
        //form.AddField("timestamp_granularities[]", "word");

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


    // ================== بروزرسانی متن ==================
    private void SetTranscript(string text)
    {
        lastTranscript = text;

        if (transcriptText != null)
        {
            transcriptText.text = text;
        }
        else
        {
            Debug.LogWarning("transcriptText is NULL in inspector!");
        }

        Debug.Log("Transcript: " + text);
    }
}