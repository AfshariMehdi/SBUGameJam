using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using System;

public class DeepgramWhisper : MonoBehaviour
{
    [Header("Deepgram API Key")]
    [SerializeField] private string deepgramApiKey = "YOUR_DEEPGRAM_API_KEY";

    [TextArea]
    public string lastTranscript;

    private const string DeepgramUrl = "https://api.deepgram.com/v1/listen";

    [Serializable]
    private class Alt
    {
        public string transcript;
    }

    [Serializable]
    private class Channel
    {
        public Alt[] alternatives;
    }

    [Serializable]
    private class Result
    {
        public Channel[] channels;
    }

    [Serializable]
    private class DeepgramResponse
    {
        public Result results;
    }

    public IEnumerator Transcribe(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogError("No Clip");
            yield break;
        }

        byte[] wavData = WavUtility.FromAudioClip(clip); // همانی که داری

        if (wavData.Length == 0)
        {
            Debug.LogError("Wav Empty");
            yield break;
        }

        UnityWebRequest req = new UnityWebRequest(DeepgramUrl, "POST");
        req.uploadHandler = new UploadHandlerRaw(wavData);
        req.downloadHandler = new DownloadHandlerBuffer();

        req.SetRequestHeader("Authorization", "Token " + deepgramApiKey);
        req.SetRequestHeader("Content-Type", "audio/wav");

        Debug.Log("Sending audio to Deepgram...");
        yield return req.SendWebRequest();

        Debug.Log("HTTP: " + req.responseCode);
        Debug.Log("Body: " + req.downloadHandler.text);

        if (req.result != UnityWebRequest.Result.Success)
            yield break;

        DeepgramResponse res = JsonUtility.FromJson<DeepgramResponse>(req.downloadHandler.text);

        if (res != null && res.results.channels.Length > 0)
        {
            lastTranscript = res.results.channels[0].alternatives[0].transcript;
            Debug.Log("Transcript → " + lastTranscript);
        }
        else
        {
            Debug.LogError("Parse error");
        }
    }
}