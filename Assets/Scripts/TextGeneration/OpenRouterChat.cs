using UnityEngine.Networking;

public class OpenRouterChat : OpenAIStyleBase
{
    protected override string GetApiUrl()
    {
        return "https://openrouter.ai/api/v1/chat/completions";
    }

    // OpenRouter likes extra headers
    protected override void SetupHeaders(UnityWebRequest req)
    {
        base.SetupHeaders(req); // Keeps the Auth header
        req.SetRequestHeader("HTTP-Referer", "https://yourgame.com");
        req.SetRequestHeader("X-Title", "GameJam Entry");
    }
}