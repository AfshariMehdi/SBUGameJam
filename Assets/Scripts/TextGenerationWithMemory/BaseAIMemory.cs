using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using System.Collections.Generic;

public abstract class BaseAIMemory : MonoBehaviour
{
    [Header("Base Settings")]
    public string apiKey = "PASTE_KEY_HERE";
    [TextArea(5, 10)] public string systemPersona = "You are a Narrator. Respond ONLY in JSON.";
    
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

        string promptWithState = $"[CURRENT_STATS: {currentGameState.ToJson()}]\n\nPlayer Action: {prompt}";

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
                    if (outputText) outputText.text = "API Error: " + req.responseCode;
                    break;
                }
            }
        }
        if (!success && outputText) outputText.text = "Failed after multiple attempts. Check internet.";
    }

    private void HandleSuccessfulResponse(string rawJson) {
        try {
            // استخراج متن اصلی از فرمت API (مثلاً از داخل choices در OpenAI)
            string innerJson = ParseResponse(rawJson); 

            // تبدیل متن استخراج شده به دیتای بازی (Story + Stats)
            AIResponseData data = JsonUtility.FromJson<AIResponseData>(innerJson);
        
            // ذخیره وضعیت جدید در حافظه اسکریپت
            currentGameState = data.new_stats;

            if (outputText) 
                outputText.text = $"{data.story}\n\n[HP: {currentGameState.hp} | Gold: {currentGameState.gold}]";
            
        } catch (System.Exception e) {
            if (outputText) outputText.text = "خطا در فرمت پاسخ. لطفاً دوباره تلاش کنید.";
            Debug.LogError("JSON Parse Error: " + e.Message);
        }
    }

    [System.Serializable] 
    public class AIResponseData {
        public string story;
        public GameState new_stats;
    }

    // --- این بخش متدهای انتزاعی است که فرزندان باید پیاده‌سازی کنند ---
    protected abstract string GetApiUrl();
    protected abstract string GetJsonPayload(string userMessage);
    protected abstract string ParseResponse(string jsonResponse); // این خط اضافه شد

    protected virtual void SetupHeaders(UnityWebRequest req) {
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }
}