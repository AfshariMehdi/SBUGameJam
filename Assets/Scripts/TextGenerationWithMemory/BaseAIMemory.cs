using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public abstract class BaseAIMemory : MonoBehaviour
{
    [Header("Base Settings")]
    public string apiKey = "PASTE_KEY_HERE";
    [TextArea(5, 10)] public string systemPersona = "You are a Narrator. Respond ONLY in JSON.";
    
    // چون GameState (یا GameData) را جداگانه دارید، اینجا فقط متغیرش را تعریف می‌کنیم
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

        // فرض بر این است که متد ToJson() در کلاس GameState شما وجود دارد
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
                } else if (req.responseCode == 0 || req.result == UnityWebRequest.Result.ConnectionError) {
                    attempts++;
                    Debug.LogWarning($"Attempt {attempts} failed with Error 0. Retrying...");
                    yield return new WaitForSeconds(1f);
                } else {
                    Debug.LogError("API Error: " + req.downloadHandler.text);
                    if (outputText) outputText.text = "Error: " + req.responseCode;
                    break;
                }
            }
        }
        if (!success && outputText) outputText.text = "Failed after multiple attempts.";
    }

    private void HandleSuccessfulResponse(string rawJson) {
        try {
            string innerJson = ParseResponse(rawJson);
            
            AIResponseData data = JsonUtility.FromJson<AIResponseData>(innerJson);
            
            // --- تغییر جدید: چاپ تفکر هوش مصنوعی در کنسول یونیتی ---
            Debug.Log($"<color=cyan>AI Reasoning:</color> {data.reasoning}");
            // -------------------------------------------------------

            currentGameState = data.new_stats;
            
            string inventoryText = "Empty";
            if (currentGameState.inventory != null && currentGameState.inventory.Count > 0) {
                inventoryText = string.Join(", ", currentGameState.inventory);
            }

            if (outputText) 
                outputText.text = $"{data.story}\n\n----------------\n[HP: {currentGameState.hp} | Gold: {currentGameState.gold}]\n[Inventory: {inventoryText}]";
                
        } catch (System.Exception e) {
            if (outputText) outputText.text = "Error parsing JSON.";
            Debug.LogError("JSON Parse Error: " + e.Message);
        }
    }

    [System.Serializable] 
    public class AIResponseData {
        public string reasoning; // <--- این خط جدید اضافه شد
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