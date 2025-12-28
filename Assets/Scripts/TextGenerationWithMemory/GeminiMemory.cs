using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;

public class GeminiMemory : BaseAIMemory
{
    public string modelVersion = "gemini-2.5-flash";

    protected override string GetApiUrl()
    {
        // Gemini puts the key in the URL, not the header
        return $"https://generativelanguage.googleapis.com/v1beta/models/{modelVersion}:generateContent?key={apiKey}";
    }

    protected override void SetupHeaders(UnityWebRequest req)
    {
        // OVERRIDE: Gemini does NOT use Bearer Auth headers
        req.SetRequestHeader("Content-Type", "application/json");
    }

    protected override string GetJsonPayload(string userMessage)
    {
        // Gemini JSON structure
        string cleanPrompt = userMessage.Replace("\"", "\\\"").Replace("\n", "\\n");
        string cleanSystem = systemPersona.Replace("\"", "\\\"").Replace("\n", "\\n");

        return $@"{{
            ""system_instruction"": {{ ""parts"": [ {{ ""text"": ""{cleanSystem}"" }} ] }},
            ""contents"": [ {{ ""role"": ""user"", ""parts"": [ {{ ""text"": ""{cleanPrompt}"" }} ] }} ]
        }}";
    }

    protected override string ParseResponse(string jsonResponse)
    {
        var response = JsonUtility.FromJson<GeminiResponse>(jsonResponse);
        if (response.candidates != null && response.candidates.Length > 0)
        {
            return response.candidates[0].content.parts[0].text;
        }
        return "Empty Gemini Response";
    }

    // --- Gemini Helper Classes ---
    [System.Serializable] private class GeminiResponse { public Candidate[] candidates; }
    [System.Serializable] private class Candidate { public Content content; }
    [System.Serializable] private class Content { public Part[] parts; }
    [System.Serializable] private class Part { public string text; }
}