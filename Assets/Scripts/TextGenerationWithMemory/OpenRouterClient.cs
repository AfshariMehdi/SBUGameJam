using UnityEngine;
using UnityEngine.Networking;

public class OpenRouterClient : BaseAIMemory
{
    [Header("OpenRouter Config")]
    // مدل رایگان و بسیار قوی گوگل در OpenRouter
    // لیست مدل‌های رایگان: [https://openrouter.ai/models?q=free](https://openrouter.ai/models?q=free)
    public string modelName = "google/gemini-2.0-flash-exp:free"; 

    protected override string GetApiUrl()
    {
        return "[https://openrouter.ai/api/v1/chat/completions](https://openrouter.ai/api/v1/chat/completions)";
    }

    protected override string GetJsonPayload(string promptWithContext)
    {
        // 1. تمیزکاری متن ورودی
        string cleanPrompt = promptWithContext
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "");

        string cleanSystem = systemPersona
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n");

        // 2. ساخت بدنه درخواست (فرمت استاندارد OpenAI)
        return $@"{{
            ""model"": ""{modelName}"",
            ""messages"": [
                {{ ""role"": ""system"", ""content"": ""{cleanSystem}"" }},
                {{ ""role"": ""user"", ""content"": ""{cleanPrompt}"" }}
            ],
            ""temperature"": 0.7,
            ""response_format"": {{ ""type"": ""json_object"" }} 
        }}";
    }

    protected override string ParseResponse(string jsonResponse)
    {
        try {
            var response = JsonUtility.FromJson<OpenRouterResponse>(jsonResponse);
            
            if (response.choices != null && response.choices.Length > 0)
            {
                string content = response.choices[0].message.content;

                // --- بخش حیاتی: تمیز کردن خروجی ---
                // حذف تگ‌های ```json اگر مدل آن‌ها را فرستاده باشد
                if (content.Contains("```"))
                {
                    content = content.Replace("```json", "")
                                     .Replace("```", "")
                                     .Trim();
                }
                // ----------------------------------

                return content;
            }
        } catch (System.Exception e) {
            Debug.LogError("OpenRouter Parse Error: " + e.Message);
            Debug.LogWarning("Raw JSON: " + jsonResponse);
        }
        return "{}";
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        req.SetRequestHeader("Content-Type", "application/json");
        // کلید OpenRouter خود را اینجا قرار دهید
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
        
        // هدرهای الزامی OpenRouter
        req.SetRequestHeader("HTTP-Referer", "[https://github.com/SBU-GameJam](https://github.com/SBU-GameJam)"); 
        req.SetRequestHeader("X-Title", "SBU GameJam Project");
    }

    // --- کلاس‌های کمکی برای پاسخ OpenRouter ---
    [System.Serializable] private class OpenRouterResponse { public Choice[] choices; }
    [System.Serializable] private class Choice { public Message message; }
    [System.Serializable] private class Message { public string content; }
}