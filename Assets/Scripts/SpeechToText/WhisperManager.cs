using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class WhisperManager : MonoBehaviour
{
    [TextArea] 
    public string lastTranscript;

    [Header("UI")]
    public TMP_Text transcriptText;   // اینو توی اینسپکتور ست کن

    [Header("NLP Cloud Settings")]
    [SerializeField] private string nlpCloudApiKey = "YOUR_NLPCLOUD_TOKEN";

    [Header("Language Settings")]
    [Tooltip("کد زبان: fa برای فارسی، en برای انگلیسی...")]
    [SerializeField] private string inputLanguageCode = "fa";

    private const string WhisperUrl = "https://api.nlpcloud.io/v1/gpu/whisper/asr";
    // اگر بعداً لازم شد می‌تونی به /whisper-large/asr تغییرش بدی

    [Serializable]
    private class AsrRequest
    {
        public string encoded_file;
        public string input_language;
    }

    [Serializable]
    private class Segment
    {
        public int id;
        public float start;
        public float end;
        public string text;
    }

    [Serializable]
    private class AsrResponse
    {
        public string text;
        public float duration;
        public string language;
        public Segment[] segments;
    }

    public IEnumerator TranscribeAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogError("TranscribeAudioClip: clip is null");
            yield break;
        }

        byte[] wavData = WavUtility.FromAudioClip(clip);
        if (wavData == null || wavData.Length == 0)
        {
            Debug.LogError("TranscribeAudioClip: wavData is empty");
            yield break;
        }

        string base64 = Convert.ToBase64String(wavData);

        var reqBody = new AsrRequest
        {
            encoded_file   = base64,
            input_language = string.IsNullOrWhiteSpace(inputLanguageCode) ? null : inputLanguageCode
        };

        string json = JsonUtility.ToJson(reqBody);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest www = new UnityWebRequest(WhisperUrl, "POST"))
        {
            www.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();

            www.SetRequestHeader("Authorization", "Token " + nlpCloudApiKey);
            www.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("Sending ASR request to NLP Cloud...");
            yield return www.SendWebRequest();

            Debug.Log($"HTTP Code: {www.responseCode}, Result: {www.result}");
            Debug.Log("Error: " + www.error);
            Debug.Log("Raw body: " + www.downloadHandler.text);

            if (www.result != UnityWebRequest.Result.Success)
                yield break;

            AsrResponse result = null;
            try
            {
                result = JsonUtility.FromJson<AsrResponse>(www.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogError("JSON parse failed: " + e.Message);
                yield break;
            }

            if (result != null)
            {
                SetTranscript(result.text);
            }
            else
            {
                Debug.LogError("Parsed result is null. JSON was:\n" + www.downloadHandler.text);
            }
        }
    }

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