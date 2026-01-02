using UnityEngine;

// این کلاس برای OpenRouter, Groq, DeepSeek و OpenAI مشترک است
public abstract class OpenAIStyleBaseMemory : BaseAIMemory
{
    [Header("Model Settings")]
    public string modelName = "gpt-4o-mini";

    protected override string GetJsonPayload(string userMessage)
    {
        // --- پاکسازی متن برای جلوگیری از ارور JSON ---
        string cleanPrompt = userMessage
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "") // حذف کاراکتر مزاحم
            .Replace("\n", "\\n");

        string cleanSystem = systemPersona
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "") // حذف کاراکتر مزاحم
            .Replace("\n", "\\n");

        // اضافه کردن response_format برای اجبار به تولید JSON
        return $@"{{
            ""model"": ""{modelName}"",
            ""messages"": [
                {{ ""role"": ""system"", ""content"": ""{cleanSystem}"" }},
                {{ ""role"": ""user"", ""content"": ""{cleanPrompt}"" }}
            ],
            ""response_format"": {{ ""type"": ""json_object"" }}
        }}";
    }

    protected override string ParseResponse(string jsonResponse)
    {
        // استخراج محتوا از فرمت استاندارد OpenAI
        var response = JsonUtility.FromJson<OpenAIResponse>(jsonResponse);
        if (response.choices != null && response.choices.Length > 0)
        {
            string content = response.choices[0].message.content;
            
            // اگر DeepSeek تگ‌های تفکر گذاشته بود، حذفشان کن
            if (content.Contains("</think>")) {
                content = content.Split(new string[] { "</think>" }, System.StringSplitOptions.None)[1].Trim();
            }
            
            return content;
        }
        return "{}"; // بازگشت JSON خالی در صورت خطا
    }

    // کلاس‌های کمکی برای خواندن پاسخ خام API
    [System.Serializable] private class OpenAIResponse { public Choice[] choices; }
    [System.Serializable] private class Choice { public Message message; }
    [System.Serializable] private class Message { public string content; }
}