using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using System.Text.RegularExpressions; // برای حذف تگ‌های HTML


public class KingBossController : MonoBehaviour
{
    [Header("--- API Settings ---")]
    public string modelName = MetisConfig.DefaultModelName;

    [Header("--- King Persona ---")]
    [Tooltip("متن پرسونای پادشاه را اینجا پیست کنید")]
    [TextArea(10, 25)]
    public string systemPersona; // اینجا خالی است تا از اینسپکتور پر شود

    [Header("--- Boss Stats ---")]
    [Range(0, 100)]
    public int currentEgo = 100;
    public CharacterManager characterManager;

    public bool isGameFinished = false;

    [Header("--- UI References ---")]
    public TMP_InputField inputField;
    public RTLTypewriter outputText;
    public Button sendButton;
    public TMP_Text buttonText;
    public FadeController fadeController;
    public Slider egoSlider;
    public GameObject winPanel;

    private StageManager _sm;

    [Header("--- Settings ---")]
    public int maxRetries = 3;
    public float cooldownTime = 5f;

    private float currentCooldown = 0f;

    private void Start()
    {
        _sm = GameObject.FindAnyObjectByType<StageManager>();
        currentEgo = 100;

        if (characterManager != null)
            characterManager.EV = currentEgo;

        isGameFinished = false;

        if (string.IsNullOrEmpty(systemPersona))
            Debug.LogWarning("WARNING: King Persona is EMPTY! Please paste the prompt in the Inspector.");

        if (egoSlider)
        {
            egoSlider.minValue = 0;
            egoSlider.maxValue = 100;
            egoSlider.value = 100;

            var fill = egoSlider.fillRect.GetComponent<Image>();
            if (fill) fill.color = Color.red;
        }

        if (winPanel) winPanel.SetActive(false);
    }

    private void Update()
    {
        if (isGameFinished) return;

        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
            if (sendButton) sendButton.interactable = false;
            if (buttonText) buttonText.text = $"صبر کن {Mathf.Ceil(currentCooldown)}s";
        }
        else if (sendButton && !sendButton.interactable)
        {
            sendButton.interactable = true;
            if (buttonText) buttonText.text = "ارسال";
        }
    }

    public void OnSendButtonClick()
    {
        if (string.IsNullOrEmpty(inputField.text) || isGameFinished) return;

        StartCoroutine(ProcessRequest(inputField.text));
        inputField.text = "";
    }

    private IEnumerator ProcessRequest(string prompt)
    {
        string activeKey = MetisConfig.GetApiKey();
        if (string.IsNullOrWhiteSpace(activeKey))
        {
            Debug.LogError("Google AI Studio API Key is empty! Please enter your API key in the Main Menu.");
            if (outputText) StartCoroutine(outputText.SetText("کلید API وارد نشده است."));
            currentCooldown = 0f;
            yield break;
        }

        var promptWithContext = $"[CURRENT_EGO: {currentEgo}]\n\nPlayer Attacks: {prompt}";
        currentCooldown = cooldownTime;

        int attempts = 0;
        bool success = false;
        bool nonRetryableError = false;
        long lastResponseCode = 0;
        int retryLimit = Mathf.Max(1, maxRetries);

        string jsonPayload = GeminiApiUtility.BuildTextRequestJson(
            systemPersona,
            promptWithContext,
            temperature: 1f,
            jsonResponse: true
        );

        while (attempts < retryLimit && !success)
        {
            if (outputText) StartCoroutine(outputText.SetText(attempts == 0 ? "..." : $"Retrying ({attempts})..."));

            string attemptModel = MetisConfig.ResolveModelForAttempt(modelName, attempts, lastResponseCode);
            string url = MetisConfig.GetGenerateContentUrl(attemptModel);

            using (var req = new UnityWebRequest(url, "POST"))
            {
                var body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.certificateHandler = new BossBypassCertificateHandler();

                MetisConfig.ApplyGoogleAuthHeaders(req, activeKey);

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    HandleResponse(req.downloadHandler.text);
                    success = true;
                }
                else if (MetisConfig.IsTransientHttpError(req.responseCode, req.result))
                {
                    lastResponseCode = req.responseCode;
                    attempts++;
                    Debug.LogError($"KingBoss Gemini FAILED (Attempt {attempts}, HTTP {req.responseCode}): {req.error}\nDetails: {req.downloadHandler?.text}");
                    yield return new WaitForSeconds(req.responseCode == 429 || req.responseCode == 503 ? 1.5f : 1f);
                }
                else
                {
                    nonRetryableError = true;
                    Debug.LogError($"KingBoss API Error (HTTP {req.responseCode}): {req.downloadHandler?.text}");
                    if (outputText) StartCoroutine(outputText.SetText($"Error: {req.responseCode}"));
                    break;
                }
            }
        }

        if (!success && !nonRetryableError && outputText)
            StartCoroutine(outputText.SetText("Error connecting."));
    }

    private void HandleResponse(string rawJson)
    {
        try
        {
            if (!GeminiApiUtility.ExtractTextFromGeminiResponse(rawJson, out string content))
            {
                Debug.LogError("Gemini returned empty response for KingBoss. Raw JSON: " + rawJson);
                return;
            }

            content = GeminiApiUtility.CleanJsonContent(content);
            var data = JsonUtility.FromJson<BossResponseData>(content);

            if (data == null)
            {
                Debug.LogError("JSON Data is null via JsonUtility. Raw content: " + content);
                return;
            }

            // نمایش دیالوگ (حذف تگ‌های رنگی احتمالی با Regex)
            var cleanDialogue = Regex.Replace(data.dialogue ?? string.Empty, "<.*?>", string.Empty);

            if (outputText)
                StartCoroutine(outputText.SetText(cleanDialogue));

            // آپدیت وضعیت
            currentEgo = Mathf.Clamp(data.ego, 0, 100);

            if (egoSlider) egoSlider.value = currentEgo;

            if (characterManager != null)
                characterManager.EV = currentEgo;

            Debug.Log($"Logic: {data.reasoning} | Ego: {currentEgo}");

            // شرط پایان
            if (data.is_defeated || currentEgo <= 0) OnKingDefeated();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Parse Error: {e.Message}");
        }
    }

    private void OnKingDefeated()
    {
        Debug.Log("VICTORY!");
        isGameFinished = true;

        if (winPanel) winPanel.SetActive(true);
        if (inputField) inputField.interactable = false;
        if (sendButton) sendButton.gameObject.SetActive(false);

        StartCoroutine(FinishLevelSequence());
    }

    private IEnumerator FinishLevelSequence()
    {
        Debug.Log("Game Won! Waiting for text to finish...");

        if (outputText != null)
        {
            yield return outputText.WaitUntilFinished(1.5f);
        }
        else
        {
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

    // --- Data Classes ---
    [System.Serializable]
    public class BossResponseData
    {
        public string reasoning;
        public string dialogue;
        public int ego;
        public bool is_defeated;
    }

    [System.Serializable]
    public class CharacterState
    {
        [Range(0, 100)] public int persuasion = 10; // میزان اقناع
        [Range(1, 10)] public int mood = 5;         // حال روحی
        public string current_emotion = "Neutral";  // حس (برای تغییر اسپرایت)
        public bool item_given = false;             // آیا آیتم را داد؟

        // >>>>> این دو خط حتماً باید باشند تا کد ویس کار کند <<<<<
        public bool voice_required = false;   // آیا الان نوبت ویس است؟
        public string expected_phrase = "";   // جمله‌ای که باید گفته شود
    }
}

public class BossBypassCertificateHandler : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData)
    {
        return true;
    }
}