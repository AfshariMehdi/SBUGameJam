using UnityEngine;

// This handles the JSON for DeepSeek, Groq, OpenRouter, and OpenAI
public abstract class OpenAIStyleBase : BaseAIChat
{
    [Header("Model Settings")]
    public string modelName = "gpt-4o-mini"; // Default, override in inspector

    protected override string GetJsonPayload(string userMessage)
    {
        // --- پاکسازی و ایمن‌سازی متن برای JSON ---
        string cleanPrompt = userMessage
            .Replace("\\", "\\\\") 
            .Replace("\"", "\\\"")
            .Replace("\r", "")   // حذف کاراکتر مزاحم ویندوز
            .Replace("\n", "\\n");

        string cleanSystem = systemPersona
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\r", "")
            .Replace("\n", "\\n");

        // *نکته:* در خط مربوط به user، ویرگول (,) جایگزین دو نقطه اشتباه شد
        return $@"{{
            ""model"": ""{modelName}"",
            ""messages"": [
                {{ ""role"": ""system"", ""content"": ""{cleanSystem}"" }},
                {{ ""role"": ""user"", ""content"": ""{cleanPrompt}"" }}
            ]
        }}";
    }

    protected override string ParseResponse(string jsonResponse)
    {
        // We use a mini helper class to parse just what we need
        var response = JsonUtility.FromJson<OpenAIResponse>(jsonResponse);
        if (response.choices != null && response.choices.Length > 0)
        {
            string content = response.choices[0].message.content;
            
            // Clean DeepSeek's <think> tags if present
            if (content.Contains("</think>")) {
                content = content.Split(new string[] { "</think>" }, System.StringSplitOptions.None)[1].Trim();
            }
            return content;
        }
        return "No response text found.";
    }

    // --- Helper Classes for JSON ---
    [System.Serializable] private class OpenAIResponse { public Choice[] choices; }
    [System.Serializable] private class Choice { public Message message; }
    [System.Serializable] private class Message { public string content; }
}