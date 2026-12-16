using UnityEngine;
using UnityEngine.Networking;

public class GeminiMemory : BaseAIMemory
{
    public string modelVersion = MetisConfig.DefaultModelName;

    protected override string GetApiUrl()
    {
        return MetisConfig.GetGenerateContentUrl(modelVersion);
    }

    protected override string GetApiUrlForAttempt(int attemptIndex, long lastResponseCode)
    {
        string resolvedModel = MetisConfig.ResolveModelForAttempt(modelVersion, attemptIndex, lastResponseCode);
        return MetisConfig.GetGenerateContentUrl(resolvedModel);
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        MetisConfig.ApplyGoogleAuthHeaders(req, apiKey);
    }

    protected override string GetJsonPayload(string userMessage)
    {
        return GeminiApiUtility.BuildTextRequestJson(
            systemPersona,
            userMessage,
            temperature: 1f,
            jsonResponse: true
        );
    }

    protected override string ParseResponse(string jsonResponse)
    {
        if (GeminiApiUtility.ExtractTextFromGeminiResponse(jsonResponse, out string content))
            return GeminiApiUtility.CleanJsonContent(content);

        return "{}";
    }
}