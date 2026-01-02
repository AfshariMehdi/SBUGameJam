using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public abstract class BaseAIMemory : MonoBehaviour
{
    [Header("Base Settings")]
    public string apiKey = "PASTE_KEY_HERE";
    [TextArea(5, 15)] public string systemPersona = "You are Firooz..."; // پرسونا را اینجا کپی کن
    
    // --- تغییر ۱: جایگزینی GameState با CharacterState ---
    [Header("NPC Psychology (Memory)")]
    public CharacterState currentCharacterState = new CharacterState(); 

    [Header("UI References")]
    public TMP_InputField inputField;
    public TMP_Text outputText; // نمایش دیالوگ کاراکتر
    public Button sendButton;
    public TMP_Text buttonText;
    
    [Header("New Gameplay UI")]
    public Slider persuasionSlider; // اسلایدر برای نشان دادن میزان راضی شدن NPC
    public Image characterSpriteRenderer; // (اختیاری) برای تغییر چهره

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

        // --- تغییر ۲: ارسال وضعیت روانی NPC به هوش مصنوعی ---
        string stateJson = JsonUtility.ToJson(currentCharacterState);
        string promptWithContext = $"[CURRENT_NPC_STATE: {stateJson}]\n\nPlayer Says: {prompt}";
        Debug.Log("SENDING STATE TO AI: " + stateJson);

        while (attempts < maxRetries && !success) {
            if (outputText) outputText.text = attempts == 0 ? "..." : $"Retrying ({attempts})...";
            
            string url = GetApiUrl();
            string jsonPayload = GetJsonPayload(promptWithContext);

            using (UnityWebRequest req = new UnityWebRequest(url, "POST")) {
                byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerBuffer();
                
                // --- (اختیاری) اگر SSL Error گرفتی این خط را بعداً فعال کن ---
                req.certificateHandler = new BypassCertificateHandler();
                // -------------------------------------------------------

                SetupHeaders(req);

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success) {
                    HandleSuccessfulResponse(req.downloadHandler.text);
                    success = true;
                } 
                // >>>>>>>>> تغییرات را اینجا اعمال کن <<<<<<<<<
                else if (req.responseCode == 0 || req.result == UnityWebRequest.Result.ConnectionError) {
                    attempts++;
                    
                    // این خط جدید را جایگزین خط قبلی کن:
                    Debug.LogError($"FAILED (Attempt {attempts}): {req.error} \nURL: {url} \nDetails: {req.downloadHandler?.text}");
                    
                    yield return new WaitForSeconds(1f);
                } 
                // >>>>>>>>> پایان تغییرات <<<<<<<<<
                else {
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
            
            // 1. نمایش منطق در کنسول (برای دیباگ کردن رفتار NPC)
            Debug.Log($"<color=cyan>AI Logic:</color> {data.reasoning}");
            Debug.Log($"<color=magenta>Emotion:</color> {data.state.current_emotion}");

            // 2. آپدیت وضعیت کاراکتر (حافظه)
            currentCharacterState = data.state;
            
            // 3. آپدیت UI (دیالوگ)
            if (outputText) outputText.text = data.dialogue;

            // 4. آپدیت اسلایدر اقناع
            if (persuasionSlider) {
                persuasionSlider.value = currentCharacterState.persuasion;
            }

            // 5. بررسی Voice Line (اگر وجود داشت به سیستم صدا بفرست)
            if (!string.IsNullOrEmpty(data.voice_line)) {
                Debug.Log($"<color=yellow>Play Audio:</color> {data.voice_line}");
                // VoiceManager.Instance.Speak(data.voice_line);
            }

            // 6. بررسی شرط برنده شدن (گرفتن آیتم)
            if (currentCharacterState.item_given) {
                Debug.Log("<color=green>SUCCESS! Item Received.</color>");
                // اینجا متدی را صدا بزنید که بازی را به مرحله بعد می‌برد
            }
            
            // مطمئن شو که data.state مقادیرش درست برگشته
            if (data.state != null) {
                this.currentCharacterState = data.state; // ذخیره در حافظه برای دور بعد
                Debug.Log($"NEW MEMORY SAVED: Persuasion is now {this.currentCharacterState.persuasion}");
            }
                
        } catch (System.Exception e) {
            if (outputText) outputText.text = "Error parsing JSON.";
            Debug.LogError("JSON Parse Error: " + e.Message);
        }
    }

    // --- کلاس‌های داده جدید ---

    [System.Serializable]
    public class AIResponseData {
        public string reasoning;   // تفکر هوش مصنوعی
        public string dialogue;    // متن اصلی برای نمایش
        public string voice_line;  // متن مخصوص صدا (اختیاری)
        public CharacterState state; // وضعیت جدید
    }

    [System.Serializable]
    public class CharacterState {
        [Range(0, 100)] public int persuasion = 10; // میزان اقناع
        [Range(1, 10)] public int mood = 5;         // حال روحی
        public string current_emotion = "Neutral";  // حس (برای تغییر اسپرایت)
        public bool item_given = false;             // آیا آیتم را داد؟
    }

    // --- متدهای انتزاعی ---
    protected abstract string GetApiUrl();
    protected abstract string GetJsonPayload(string userMessage);
    protected abstract string ParseResponse(string jsonResponse);

    protected virtual void SetupHeaders(UnityWebRequest req) {
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }
}

// این کلاس را دقیقاً در آخرین خط فایل، بیرون از آکولادِ کلاس BaseAIMemory کپی کن
public class BypassCertificateHandler : UnityEngine.Networking.CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData)
    {
        // تایید همه گواهی‌ها (برای دور زدن اختلالات SSL در ایران)
        return true;
    }
}