using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using RTLTMPro;

[System.Serializable]
public class GameConfig {
    public string theme_name;
    public string hp_label;
    public string gold_label;
    public GameState initial_stats;
    public string opening_message;
    public string system_persona;
}

public class GameGenerator : MonoBehaviour {
    public enum GeneratorProvider { OpenRouter, Groq }
    [Header("Architect Settings")]
    public GeneratorProvider provider = GeneratorProvider.OpenRouter;
    public string architectApiKey = "PASTE_KEY_HERE";
    public string architectModel = "liquid/lfm-40b:free";

    [Header("UI References")]
    public TMP_InputField themeInput;
    public GameObject loadingPanel;
    public BaseAIMemory gameAI;

    // پرامپت ساده شده (نسخه اولیه و موفق)
    private string architectPromptTemplate = @"
You are an expert Game Designer.
User Theme: {0}
Generate a JSON config for a text RPG in Persian.
Output format: {{
  ""theme_name"": ""Name"",
  ""hp_label"": ""Name of HP stat"",
  ""gold_label"": ""Name of Gold stat"",
  ""initial_stats"": {{ ""hp"": 100, ""gold"": 50, ""inventory"": [""Item1""] }},
  ""opening_message"": ""Intro story in Persian"",
  ""system_persona"": ""Full system prompt for the Narrator AI...""
}}
CRITICAL: The 'system_persona' must instruct the Narrator to output JSON with 'reasoning', 'story', and 'new_stats'. Respond ONLY with raw JSON. No markdown.
";

    public void GenerateGame() {
        if (string.IsNullOrEmpty(themeInput.text)) return;
        StartCoroutine(RequestGameConfig(themeInput.text));
    }

    IEnumerator RequestGameConfig(string userTheme) {
        loadingPanel.SetActive(true);
        string url = (provider == GeneratorProvider.OpenRouter) ? 
            "https://openrouter.ai/api/v1/chat/completions" : "https://api.groq.com/openai/v1/chat/completions";

        string fullPrompt = string.Format(architectPromptTemplate, userTheme);
        string jsonPayload = $@"{{ ""model"": ""{architectModel}"", ""messages"": [{{ ""role"": ""user"", ""content"": ""{fullPrompt.Replace("\n", " ").Replace("\"", "\\\"")}"" }}] }}";

        using (UnityWebRequest req = new UnityWebRequest(url, "POST")) {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", "Bearer " + architectApiKey.Trim());
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success) {
                ProcessGeneratedConfig(req.downloadHandler.text);
            }
        }
        loadingPanel.SetActive(false);
    }

    void ProcessGeneratedConfig(string jsonResponse) {
        try {
            // استخراج محتوا (فرض بر ساختار OpenAI)
            var responseObj = JsonUtility.FromJson<OpenAIResponseWrapper>(jsonResponse);
            string content = responseObj.choices[0].message.content;
            GameConfig config = JsonUtility.FromJson<GameConfig>(content);
            ApplyToGame(config);
        } catch (System.Exception e) {
            Debug.LogError("Error parsing: " + e.Message);
        }
    }

    void ApplyToGame(GameConfig config) {
        gameAI.hpLabel = config.hp_label;
        gameAI.goldLabel = config.gold_label;
        gameAI.systemPersona = config.system_persona;
        gameAI.currentGameState = config.initial_stats;
        
        string inventoryStr = (config.initial_stats.inventory != null) ? string.Join(", ", config.initial_stats.inventory) : "Empty";
        gameAI.outputText.text = $"{config.opening_message}\n\n" +
                                 "----------------\n" +
                                 $"{config.hp_label}: {config.initial_stats.hp}\n" +
                                 $"{config.gold_label}: {config.initial_stats.gold}\n" +
                                 $"Inventory: {inventoryStr}";
    }

    [System.Serializable] class OpenAIResponseWrapper { public Choice[] choices; }
    [System.Serializable] class Choice { public Message message; }
    [System.Serializable] class Message { public string content; }
}