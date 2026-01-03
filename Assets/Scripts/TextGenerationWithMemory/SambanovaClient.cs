using UnityEngine;
using UnityEngine.Networking;

public class SambaNovaClient : BaseAIMemory
{
    [Header("SambaNova Config")]
    // نام مدل دقیق
    public string modelName = "Meta-Llama-3.1-405B-Instruct"; 

    protected override string GetApiUrl()
    {
        return "https://api.sambanova.ai/v1/chat/completions";
    }

    protected override string GetJsonPayload(string promptWithContext)
    {
        // 1. تمیزکاری متن
        string cleanPrompt = promptWithContext
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "");

        string cleanSystem = systemPersona
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n");

        // 2. ساخت Payload (حذف response_format برای جلوگیری از ارور 400)
        return $@"{{
            ""model"": ""{modelName}"",
            ""messages"": [
                {{ ""role"": ""system"", ""content"": ""{cleanSystem}"" }},
                {{ ""role"": ""user"", ""content"": ""{cleanPrompt}"" }}
            ],
            ""temperature"": 0.6
        }}";
    }

    protected override string ParseResponse(string jsonResponse)
    {
        try {
            var response = JsonUtility.FromJson<SambaResponse>(jsonResponse);
            
            if (response.choices != null && response.choices.Length > 0)
            {
                string content = response.choices[0].message.content;

                // --- تمیزکاری خروجی ---
                // چون response_format را برداشتیم، احتمال اینکه مدل ```json بفرستد زیاد است
                if (content.Contains("```"))
                {
                    content = content.Replace("```json", "")
                                     .Replace("```", "")
                                     .Trim();
                }
                // ----------------------

                return content;
            }
        } catch (System.Exception e) {
            Debug.LogError("SambaNova Parse Error: " + e.Message);
            Debug.LogWarning("Raw JSON: " + jsonResponse);
        }
        return "{}";
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        req.SetRequestHeader("Content-Type", "application/json");
        // اضافه کردن هدر Accept برای اطمینان
        req.SetRequestHeader("Accept", "application/json"); 
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }

    [System.Serializable] private class SambaResponse { public Choice[] choices; }
    [System.Serializable] private class Choice { public Message message; }
    [System.Serializable] private class Message { public string content; }
}