using UnityEngine;

// این کلاس پایه برای سرویس‌هایی است که از فرمت OpenAI استفاده می‌کنند (OpenRouter, Groq, DeepSeek)
public abstract class OpenAIStyleBaseMemory : BaseAIMemory
{
    [Header("Model Settings")]
    public string modelName = "gpt-4o-mini"; 

    protected override string GetJsonPayload(string userMessage)
    {
        // تمیز کردن متن برای جلوگیری از خراب شدن ساختار JSON
        string cleanPrompt = userMessage.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
        string cleanSystem = systemPersona.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");

        // اضافه کردن response_format برای اجبار مدل به خروجی JSON (در مدل‌های جدید)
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
        // استخراج محتوای پیام از داخل پکیج پاسخ API
        var response = JsonUtility.FromJson<OpenAIResponse>(jsonResponse);
        if (response.choices != null && response.choices.Length > 0)
        {
            string content = response.choices[0].message.content;
            
            // حذف تگ‌های تفکر DeepSeek در صورت وجود
            if (content.Contains("</think>")) {
                content = content.Split(new string[] { "</think>" }, System.StringSplitOptions.None)[1].Trim();
            }
            return content; // این متن همان JSON بازی ماست (story + stats)
        }
        return "";
    }

    [System.Serializable] private class OpenAIResponse { public Choice[] choices; }
    [System.Serializable] private class Choice { public Message message; }
    [System.Serializable] private class Message { public string content; }
}