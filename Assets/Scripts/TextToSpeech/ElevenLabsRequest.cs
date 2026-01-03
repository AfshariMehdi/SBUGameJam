using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using System.Text;
using System.IO;

public class ElevenLabsRequest : MonoBehaviour
{
    public TMP_InputField inputTextField;
    public TMP_Text outputText;
    public Button submitButton;

    [SerializeField] private string apiKey = "YOUR_API_KEY";
    [SerializeField] private string voiceId = "pNInz6obpgDQGcFmaJgB";

    [System.Serializable]
    public class ElevenTTSRequest
    {
        public string text;
        public string model_id;
        public string output_format; // "mp3" / "wav" ...
    }

    private AudioSource audioSource;

    void Start()
    {
        submitButton.onClick.AddListener(OnSubmitButtonClicked);
        audioSource = GetComponent<AudioSource>();
    }

    public void OnSubmitButtonClicked()
    {
        string textToConvert = inputTextField.text;
        if (string.IsNullOrWhiteSpace(textToConvert))
        {
            outputText.text = "متن خالیه";
            return;
        }

        Debug.Log("[ElevenLabs] Text submitted: " + textToConvert);
        StartCoroutine(SendTextToSpeechRequest(textToConvert));
    }

    IEnumerator SendTextToSpeechRequest(string text)
    {
        // خیلی مهم: apiKey آخرش فاصله نداشته باشه
        string cleanKey = (apiKey ?? "").Trim();

        string url = $"https://api.elevenlabs.io/v1/text-to-speech/{voiceId}";

        var payload = new ElevenTTSRequest
        {
            text = text,
            model_id = "eleven_v3",
            output_format = "mp3"
        };

        string json = JsonUtility.ToJson(payload);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using (var req = new UnityWebRequest(url, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 30;

            req.SetRequestHeader("xi-api-key", cleanKey);
            req.SetRequestHeader("Content-Type", "application/json");
            // کمک می‌کنه سرور صدا بده:
            req.SetRequestHeader("Accept", "audio/mpeg");

            Debug.Log($"[ElevenLabs] Sending POST {url}\nBody: {json}");

            yield return req.SendWebRequest();

            long status = req.responseCode;
            int bytes = (req.downloadHandler != null && req.downloadHandler.data != null) ? req.downloadHandler.data.Length : 0;

            Debug.Log($"[ElevenLabs] Response HTTP:{status} Result:{req.result} Error:{req.error} Bytes:{bytes}");

            if (req.result == UnityWebRequest.Result.ConnectionError || req.result == UnityWebRequest.Result.ProtocolError)
            {
                // اگر خطا بود، متن خطا معمولاً تو body هست
                string errBody = req.downloadHandler != null ? req.downloadHandler.text : "";
                outputText.text = $"Error {status}: {req.error}\n{Trunc(errBody, 1000)}";
                yield break;
            }

            if (bytes <= 0)
            {
                outputText.text = "No audio bytes returned.";
                yield break;
            }

            // اینجا MP3 bytes داریم (ID3)
            byte[] mp3Bytes = req.downloadHandler.data;

            // ذخیره روی دیسک
            string path = Path.Combine(Application.persistentDataPath, "tts_last.mp3");
            File.WriteAllBytes(path, mp3Bytes);

            Debug.Log("[ElevenLabs] Saved MP3 to: " + path);
            outputText.text = "MP3 received. Loading...";

            // حالا از روی فایل به AudioClip تبدیل کن (Unity خودش decode می‌کنه)
            yield return LoadAndPlayFromFile(path);
        }
    }

    IEnumerator LoadAndPlayFromFile(string filePath)
    {
        // برای ویندوز/اندروید/… باید file:// اضافه بشه
        string fileUrl = "file://" + filePath;

        using (var req = UnityWebRequestMultimedia.GetAudioClip(fileUrl, AudioType.MPEG))
        {
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.ConnectionError || req.result == UnityWebRequest.Result.ProtocolError)
            {
                outputText.text = "Error loading audio: " + req.error;
                Debug.LogError("[ElevenLabs] Load audio error: " + req.error);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);

            if (clip == null)
            {
                outputText.text = "AudioClip is null (decode failed).";
                yield break;
            }

            audioSource.Stop();
            audioSource.clip = clip;
            audioSource.Play();

            outputText.text = "Playing ✅";
            Debug.Log($"[ElevenLabs] Playing clip: {clip.length:0.00}s, {clip.frequency}Hz, ch={clip.channels}");
        }
    }

    static string Trunc(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return s;
        s = s.Replace("\r", "\\r").Replace("\n", "\\n");
        return s.Length <= max ? s : s.Substring(0, max) + $" ... (len={s.Length})";
    }
}
