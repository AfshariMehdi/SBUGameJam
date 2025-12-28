using UnityEngine.Networking;

public class OpenRouterMemory : OpenAIStyleBaseMemory
{
    protected override string GetApiUrl()
    {
        return "https://openrouter.ai/api/v1/chat/completions";
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        base.SetupHeaders(req); // نگه داشتن هدر Authorization از کلاس پایه
        // هدرهای مخصوص OpenRouter برای ردیابی در داشبورد
        req.SetRequestHeader("HTTP-Referer", "https://yourgame.com");
        req.SetRequestHeader("X-Title", "Unity RPG Game");
    }
}