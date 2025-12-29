using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public abstract class BaseAIMemory : MonoBehaviour {
    [Header("Base Settings")]
    public string apiKey = "PASTE_KEY_HERE";
    [TextArea(5, 10)] public string systemPersona = "You are a Narrator. Respond ONLY in JSON.";

    [Header("Theme Labels (Reskin)")]
    public string hpLabel = "HP";
    public string goldLabel = "Gold";

    [Header("Game State (Memory)")]
    public GameState currentGameState = new GameState();

    [Header("UI References")]
    public TMP_InputField inputField;
    public TMP_Text outputText;
    public Button sendButton;
    public TMP_Text buttonText;

    [Header("Logic Settings")]
    public int maxRetries = 3;
    public float cooldownTime = 2f;
    private float currentCooldown = 0f;

    void Update() {
        if (currentCooldown > 0) {
            currentCooldown -= Time.deltaTime;
            if (sendButton) sendButton.interactable = false;
            if (buttonText) buttonText.text = $"Wait {Mathf.Ceil(currentCooldown)}s";
        } else if (sendButton && !sendButton.interactable) {
            sendButton.interactable = true;
            if (buttonText) buttonText.text = "Send";
        }
    }

    public void OnSendButtonClick() {
        if (string.IsNullOrEmpty(inputField.text)) return;
        StartCoroutine(ProcessRequestWithRetry(inputField.text));
        inputField.text = "";
    }

    IEnumerator ProcessRequestWithRetry(string prompt) {
        int attempts = 0;
        bool success = false;
        currentCooldown = cooldownTime;

        // نسخه ساده تزریق وضعیت (قبل از تغییرات پیچیده)
        string promptWithState = $"[CURRENT_STATS: {JsonUtility.ToJson(currentGameState)}]\n\nPlayer Action: {prompt}";

        while (attempts < maxRetries && !success) {
            if (outputText) outputText.text = attempts == 0 ? "Thinking..." : $"Retrying (Attempt {attempts})...";
            string url = GetApiUrl();
            string jsonPayload = GetJsonPayload(promptWithState);

            using (UnityWebRequest req = new UnityWebRequest(url, "POST")) {
                byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerBuffer();
                SetupHeaders(req);
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success) {
                    HandleSuccessfulResponse(req.downloadHandler.text);
                    success = true;
                } else {
                    attempts++;
                    yield return new WaitForSeconds(1f);
                }
            }
        }
        if (!success && outputText) outputText.text = "Failed after multiple attempts.";
    }

    private void HandleSuccessfulResponse(string rawJson) {
        try {
            string innerJson = ParseResponse(rawJson);
            AIResponseData data = JsonUtility.FromJson<AIResponseData>(innerJson);
            currentGameState = data.new_stats;

            string inventoryText = (currentGameState.inventory != null && currentGameState.inventory.Count > 0) 
                ? string.Join(", ", currentGameState.inventory) : "Empty";

            if (outputText) {
                outputText.text = $"{data.story}\n\n" +
                                 "----------------\n" +
                                 $"{hpLabel}: {currentGameState.hp}\n" +
                                 $"{goldLabel}: {currentGameState.gold}\n" +
                                 $"Inventory: {inventoryText}";
            }
        } catch (System.Exception e) {
            if (outputText) outputText.text = "Error parsing JSON.";
            Debug.LogError("JSON Parse Error: " + e.Message);
        }
    }

    [System.Serializable]
    public class AIResponseData {
        public string reasoning;
        public string story;
        public GameState new_stats;
    }

    protected abstract string GetApiUrl();
    protected abstract string GetJsonPayload(string userMessage);
    protected abstract string ParseResponse(string jsonResponse);
    protected virtual void SetupHeaders(UnityWebRequest req) {
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }
}