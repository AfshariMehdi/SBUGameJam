using System;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public abstract class BaseAIMemory : MonoBehaviour
{
    protected string apiKey => MetisConfig.GetApiKey();
    
    
    [Header("Base Settings")]
    [TextArea(5, 15)] public string systemPersona = "";
    
    // --- تغییر ۱: جایگزینی GameState با CharacterState ---
    [Header("NPC Psychology (Memory)")]
    public CharacterState currentCharacterState = new CharacterState(); 

    [Header("UI References")]
    public TMP_InputField inputField;
    public RTLTypewriter outputText; // نمایش دیالوگ کاراکتر
    public Button sendButton;
    public TMP_Text buttonText;

    public FadeController fadeController;
        
    // --- تغییر جدید: دکمه میکروفون ---
    public GameObject micButton; // این دکمه را در اینسپکتور وصل کن
    public RectTransform micGuidePanel;
    
    [Header("New Gameplay UI")]
    public Slider persuasionSlider; // اسلایدر برای نشان دادن میزان راضی شدن NPC
    public Image characterSpriteRenderer; // (اختیاری) برای تغییر چهره
    public CharacterManager CharacterManager;

    [Header("Logic Settings")]
    public int maxRetries = 3;
    public float cooldownTime = 5f;
    private float currentCooldown = 0f;

    private StageManager _sm;
    
    private bool wasVoiceModeActive = false;
    private bool voiceFirstTimeTriggered = false; // ensures one-time call

    private void Start()
    {
        _sm = GameObject.FindAnyObjectByType<StageManager>();
    }

    void Update() {
        if (currentCooldown > 0) {
            currentCooldown -= Time.deltaTime;
            if (sendButton) sendButton.interactable = false;
            if (buttonText) buttonText.text = $"صبر کن  {Mathf.Ceil(currentCooldown)}s";
        } else if (sendButton && !sendButton.interactable) {
            sendButton.interactable = true;
            if (buttonText) buttonText.text = "ارسال";
        }
    }

    public void OnSendButtonClick() {
        if (string.IsNullOrEmpty(inputField.text)) return;
        StartCoroutine(ProcessRequestWithRetry(inputField.text));
        inputField.text = "";
    }

    IEnumerator ProcessRequestWithRetry(string prompt) {
        if (string.IsNullOrWhiteSpace(apiKey)) {
            Debug.LogError("Google AI Studio API Key is empty! Please enter your API key in the Main Menu.");
            if (outputText) StartCoroutine(outputText.SetText("کلید API وارد نشده است."));
            currentCooldown = 0f;
            yield break;
        }

        int attempts = 0;
        bool success = false;
        bool nonRetryableError = false;
        long lastResponseCode = 0;
        currentCooldown = cooldownTime;

        // --- تغییر ۲: ارسال وضعیت روانی NPC به هوش مصنوعی ---
        string stateJson = JsonUtility.ToJson(currentCharacterState);
        string promptWithContext = $"[CURRENT_NPC_STATE: {stateJson}]\n\nPlayer Says: {prompt}";
        Debug.Log("SENDING STATE TO AI: " + stateJson);

        while (attempts < maxRetries && !success) {
            if (outputText) StartCoroutine(outputText.SetText(attempts == 0 ? "..." : $"Retrying ({attempts})..."));
            
            string url = GetApiUrlForAttempt(attempts, lastResponseCode);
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
                else if (MetisConfig.IsTransientHttpError(req.responseCode, req.result)) {
                    lastResponseCode = req.responseCode;
                    attempts++;
                    Debug.LogError($"FAILED (Attempt {attempts}, HTTP {req.responseCode}): {req.error} \nURL: {url} \nDetails: {req.downloadHandler?.text}");
                    yield return new WaitForSeconds(req.responseCode == 429 || req.responseCode == 503 ? 1.5f : 1f);
                } 
                else {
                    nonRetryableError = true;
                    Debug.LogError($"API Error (HTTP {req.responseCode}): {req.downloadHandler?.text}");
                    if (outputText) StartCoroutine(outputText.SetText($"Error: {req.responseCode}"));
                    break;
                }
            }
        }
        if (!success && !nonRetryableError && outputText) StartCoroutine(outputText.SetText("Failed after multiple attempts."));
    }

    private void HandleSuccessfulResponse(string rawJson) {
    try {
        string innerJson = ParseResponse(rawJson);
        AIResponseData data = JsonUtility.FromJson<AIResponseData>(innerJson);
        
        if (data == null) {
            if (outputText) StartCoroutine(outputText.SetText("Error parsing JSON."));
            Debug.LogError("AIResponseData was null. Inner JSON: " + innerJson);
            return;
        }

        // 1. نمایش منطق در کنسول
        Debug.Log($"<color=cyan>AI Logic:</color> {data.reasoning}");
        
        // 2. آپدیت وضعیت کاراکتر (حافظه)
        // نکته: اول استیت رو آپدیت می‌کنیم تا متغیرهای voice_required جدید اعمال بشن
        if (data.state != null) {
            currentCharacterState = data.state;
            Debug.Log($"NEW STATE: Persuasion={currentCharacterState.persuasion}, VoiceReq={currentCharacterState.voice_required}");
        }

        // 3. آپدیت UI (دیالوگ)
        if (outputText) StartCoroutine(outputText.SetText(data.dialogue));

        // 4. آپدیت اسلایدر اقناع
        if (persuasionSlider) {
            persuasionSlider.value = currentCharacterState.persuasion;
            if (CharacterManager != null) CharacterManager.EV = currentCharacterState.persuasion;
        }

        // 5. بررسی Voice Line (اگر سیستم صوتی دارید)
        if (!string.IsNullOrEmpty(data.voice_line)) {
            // VoiceManager.Instance.Speak(data.voice_line);
        }

        // ---------------------------------------------------------
        // 6. مدیریت حالت ورودی (تایپ یا ویس؟) -- بخش جدید
        // ---------------------------------------------------------
        UpdateInputMode(currentCharacterState.voice_required);


        // 7. بررسی شرط برنده شدن
        if (currentCharacterState.item_given) {
            Debug.Log("<color=green>SUCCESS! Item Received.</color>");
            // اینجا کد پایان مرحله را صدا بزنید
            StartCoroutine(FinishLevelSequence());
        }
            
    } catch (System.Exception e) {
        if (outputText) StartCoroutine(outputText.SetText("Error parsing JSON."));
        Debug.LogError("JSON Parse Error: " + e.Message);
    }
}

// --- متد جدید برای سوییچ کردن بین کیبورد و میکروفون ---
    private void UpdateInputMode(bool isVoiceMode)
    {
        // Detect transition from OFF → ON
        if (isVoiceMode && !wasVoiceModeActive)
        {
            if (!voiceFirstTimeTriggered)
            {
                voiceFirstTimeTriggered = true;
                OnFirstVoiceModeActivated();
            }
        }

        wasVoiceModeActive = isVoiceMode;

        if (isVoiceMode)
        {
            // === Voice Mode ===

            if (inputField) {
                inputField.text = "";
                inputField.interactable = false;

                if (inputField.placeholder is TMP_Text placeholder) {
                    placeholder.text = $"بگو: \"{currentCharacterState.expected_phrase}\"";
                }
            }

            if (sendButton) sendButton.gameObject.SetActive(false);
            if (micButton) micButton.SetActive(true);
        }
        else
        {
            // === Normal Mode ===

            if (inputField) {
                inputField.interactable = true;

                if (inputField.placeholder is TMP_Text placeholder) {
                    placeholder.text = "متن را وارد کنید";
                }
            }

            if (sendButton) sendButton.gameObject.SetActive(true);
            if (micButton) micButton.SetActive(false);
        }
    }
    
    private void OnFirstVoiceModeActivated()
    {
        if (UIAnimationManager.Instance != null && micGuidePanel != null)
            UIAnimationManager.Instance.ShowWindow(micGuidePanel, 0.5f);
    }

    
    // این تابع را از اسکریپت VoiceManager خودت صدا بزن
    // وقتی کاربر ویسش تمام شد و متن تبدیل شد، متن را به این تابع بده
    public void SubmitVoiceMessage(string transcribedText)
    {
        if (string.IsNullOrEmpty(transcribedText)) return;

        Debug.Log("Voice Received: " + transcribedText);
        
        // ارسال متن استخراج شده به هوش مصنوعی (انگار کاربر تایپ کرده)
        StartCoroutine(ProcessRequestWithRetry(transcribedText));
    }
    
    // این متد جدید را به کلاس اضافه کن
    private IEnumerator FinishLevelSequence()
    {
        Debug.Log("Game Won! Waiting for text to finish...");

        // اگر متد WaitUntilFinished را به RTLTypewriter اضافه کردی:
        if (outputText != null)
        {
            // 1.5 ثانیه هم بیشتر صبر میکنه تا کاربر فرصت خوندن داشته باشه
            yield return outputText.WaitUntilFinished(1.5f); 
        }
        else
        {
            // محض احتیاط اگر outputText نال بود، 3 ثانیه صبر کن
            yield return new WaitForSeconds(3f); 
        }

        Debug.Log("Loading Next Stage...");
        if (_sm != null)
        {
            if (fadeController != null)
                yield return StartCoroutine(fadeController.FadeOut());
            
            _sm.NextStage();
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
        
        // >>>>> این دو خط حتماً باید باشند تا کد ویس کار کند <<<<<
        public bool voice_required = false;   // آیا الان نوبت ویس است؟
        public string expected_phrase = "";   // جمله‌ای که باید گفته شود
    }

    // --- متدهای انتزاعی ---
    protected abstract string GetApiUrl();
    protected virtual string GetApiUrlForAttempt(int attemptIndex, long lastResponseCode) => GetApiUrl();
    protected abstract string GetJsonPayload(string userMessage);
    protected abstract string ParseResponse(string jsonResponse);

    protected virtual void SetupHeaders(UnityWebRequest req) {
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }
    
    public void ForceVoiceSuccess()
    {
        // Only makes sense if we are currently in a voice-required challenge
        if (currentCharacterState == null || !currentCharacterState.voice_required)
        {
            Debug.LogWarning("ForceVoiceSuccess called but voice_required is false. Ignoring.");
            return;
        }

        string phrase = currentCharacterState.expected_phrase;

        if (string.IsNullOrWhiteSpace(phrase))
        {
            Debug.LogWarning("ForceVoiceSuccess: expected_phrase is empty. Cannot simulate success.");
            return;
        }

        Debug.LogWarning($"<color=yellow>VOICE FAIL-LIMIT REACHED -> Simulating success with expected phrase:</color> {phrase}");

        currentCharacterState.voice_required = false;
        UpdateInputMode(false);
        
        // Send to AI exactly like a successful transcription would
        SubmitVoiceMessage(phrase);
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