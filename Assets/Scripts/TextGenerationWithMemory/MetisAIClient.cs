using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;

public class MetisAIClient : BaseAIMemory
{
    [Header("MetisAI Config")]
    // نام مدل (چک کنید که در اینسپکتور درست باشد)
    public string modelName = "gpt-4o-mini"; 

    protected override string GetApiUrl()
    {
        return "https://api.metisai.ir/openai/v1/chat/completions";
    }

    protected override string GetJsonPayload(string promptWithContext)
    {
        RequestPayload payload = new RequestPayload();
        payload.model = modelName;
        payload.temperature = 1f; // دمای متعادل
        
        List<MessageData> messagesList = new List<MessageData>();
        
        // 1. پیام سیستم (خواندن مستقیم از Inspector)
        messagesList.Add(new MessageData { 
            role = "system", 
            content = systemPersona 
        });

        // 2. پیام کاربر + وضعیت بازی
        messagesList.Add(new MessageData { 
            role = "user", 
            content = promptWithContext 
        });

        payload.messages = messagesList;

        return JsonUtility.ToJson(payload);
    }

    protected override string ParseResponse(string jsonResponse)
    {
        try {
            var response = JsonUtility.FromJson<MetisResponse>(jsonResponse);
            
            if (response.choices != null && response.choices.Length > 0)
            {
                string content = response.choices[0].message.content;

                // تمیزکاری خروجی (حذف تگ‌های مارک‌داون)
                if (content.Contains("```"))
                {
                    content = content.Replace("```json", "")
                                     .Replace("```", "")
                                     .Trim();
                }
                return content;
            }
        } catch (System.Exception e) {
            Debug.LogError("MetisAI Parse Error: " + e.Message);
            Debug.LogWarning("Raw JSON: " + jsonResponse);
        }
        return "{}";
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        req.SetRequestHeader("Content-Type", "application/json");
             req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }

    // --- کلاس‌های کمکی ---
    [System.Serializable]
    private class RequestPayload
    {
        public string model;
        public float temperature;
        public List<MessageData> messages;
    }

    [System.Serializable]
    private class MessageData
    {
        public string role;
        public string content;
    }

    [System.Serializable] private class MetisResponse { public Choice[] choices; }
    [System.Serializable] private class Choice { public MessageData message; }

    // --- منوی راست کلیک برای دریافت مدل‌ها ---
    [ContextMenu("Print Available Models")]
    public void PrintMetisModels()
    {
        StartCoroutine(FetchModelList());
    }

    private System.Collections.IEnumerator FetchModelList()
    {
        string url = "[https://api.tapsage.com/openai/v1/models](https://api.tapsage.com/openai/v1/models)";
        Debug.Log("Fetching models from: " + url);

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("<color=green>--- METIS AI MODELS ---</color>");
                string json = req.downloadHandler.text;
                ModelListWrapper list = JsonUtility.FromJson<ModelListWrapper>(json);
                if (list != null && list.data != null)
                {
                    foreach (var model in list.data)
                        Debug.Log($"Model ID: <color=yellow><b>{model.id}</b></color>");
                }
            }
            else
            {
                Debug.LogError("Error fetching models: " + req.error);
            }
        }
    }
    [System.Serializable] private class ModelListWrapper { public ModelInfo[] data; }
    [System.Serializable] private class ModelInfo { public string id; }
}