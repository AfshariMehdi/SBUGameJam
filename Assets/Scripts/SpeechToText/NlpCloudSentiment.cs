using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class NlpCloudSentiment : MonoBehaviour
{
    [Header("NLP Cloud Settings")]
    [SerializeField] private string apiKey = "YOUR_NLPCLOUD_TOKEN";

    // مدل چندزبانه که فارسی هم پشتیبانی می‌کند
    private const string Url = "https://api.nlpcloud.io/v1/gpu/finetuned-llama-3-70b/sentiment";

    [System.Serializable]
    private class SentimentRequest
    {
        public string text;
        public string target; // می‌تونی خالی بذاری
    }

    [System.Serializable]
    public class ScoredLabel
    {
        public string label;
        public float score;
    }

    [System.Serializable]
    public class SentimentResponse
    {
        public ScoredLabel[] scored_labels;
    }

    private void Start()
    {
        // فقط برای تست: یک جمله فارسی
        StartCoroutine(SendSentimentRequest("من اول ناراحت بودم که کار نمیکنه ولی ظاهرا همه چیز اوکیه"));
    }

    public IEnumerator SendSentimentRequest(string text)
    {
        var reqBody = new SentimentRequest
        {
            text = text,
            target = "" // اگر هدف خاصی نداری، خالی بذار
        };

        string json = JsonUtility.ToJson(reqBody);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest www = new UnityWebRequest(Url, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();

            www.SetRequestHeader("Authorization", "Token " + apiKey);
            www.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("Sending sentiment request...");
            yield return www.SendWebRequest();

            Debug.Log($"Result: {www.result}, HTTP Code: {www.responseCode}");
            Debug.Log("Error: " + www.error);
            Debug.Log("Raw body: " + www.downloadHandler.text);

            if (www.result != UnityWebRequest.Result.Success)
                yield break;

            SentimentResponse resp = null;
            try
            {
                resp = JsonUtility.FromJson<SentimentResponse>(www.downloadHandler.text);
            }
            catch
            {
                Debug.LogError("JSON parse error");
                yield break;
            }

            if (resp != null && resp.scored_labels != null)
            {
                foreach (var label in resp.scored_labels)
                {
                    Debug.Log($"Label: {label.label}, Score: {label.score}");
                }
            }
        }
    }
}