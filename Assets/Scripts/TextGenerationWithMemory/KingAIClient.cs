using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using System.Text.RegularExpressions; // برای حذف تگ‌های HTML


public class KingBossController : MonoBehaviour

{
    private string apiKey = "tpsg-69bSPhQjGp2CURHQgEeJrkdBXxLbMtg";


    [Header("--- API Settings ---")] public string modelName = "gpt-4o-mini";


    [Header("--- King Persona ---")] [Tooltip("متن پرسونای پادشاه را اینجا پیست کنید")] [TextArea(10, 25)]
    public string systemPersona; // اینجا خالی است تا از اینسپکتور پر شود


    [Header("--- Boss Stats ---")] [Range(0, 100)]
    public int currentEgo = 100;
    public CharacterManager characterManager;
    
    public bool isGameFinished = false;

    [Header("--- UI References ---")] public TMP_InputField inputField;

    public RTLTypewriter outputText;

    public Button sendButton;

    public TMP_Text buttonText;
    
    public FadeController fadeController;

    public Slider egoSlider;

    public GameObject winPanel;
        
    private StageManager _sm;


    [Header("--- Settings ---")] public float cooldownTime = 4f;

    private float currentCooldown = 0f;


    private void Start()

    {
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

            if (buttonText) buttonText.text =$"صبر کن {Mathf.Ceil(currentCooldown)}s";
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
        var promptWithContext = $"[CURRENT_EGO: {currentEgo}]\n\nPlayer Attacks: {prompt}";
        
        currentCooldown = cooldownTime;

        if (outputText) outputText.SetText("...");


// ارسال پرسونای اینسپکتور + وضعیت فعلی

        var url = "https://api.metisai.ir/openai/v1/chat/completions";

        var jsonPayload = GetJsonPayload(promptWithContext);


        using (var req = new UnityWebRequest(url, "POST"))

        {
            var body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);

            req.uploadHandler = new UploadHandlerRaw(body);

            req.downloadHandler = new DownloadHandlerBuffer();

            req.certificateHandler = new BossBypassCertificateHandler();


            req.SetRequestHeader("Content-Type", "application/json");

            req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());


            yield return req.SendWebRequest();


            if (req.result == UnityWebRequest.Result.Success)

            {
                HandleResponse(req.downloadHandler.text);
            }

            else

            {
                Debug.LogError("Network Error: " + req.error);

                if (outputText) outputText.SetText("Error connecting.");
            }
        }
    }


    private void HandleResponse(string rawJson)

    {
        try

        {

            var cleanJson = rawJson;

            var startIndex = rawJson.IndexOf('{');

            var endIndex = rawJson.LastIndexOf('}');


            if (startIndex != -1 && endIndex != -1)
                cleanJson = rawJson.Substring(startIndex, endIndex - startIndex + 1);


// 2. پارس کردن پاسخ سرور

            var response = JsonUtility.FromJson<MetisResponse>(cleanJson);

            if (response == null || response.choices == null || response.choices.Length == 0) return;


            var content = response.choices[0].message.content;


// 3. تمیزکاری محتوای داخلی (اگر هوش مصنوعی دوباره JSON را داخل متن گذاشته بود)

            if (content.Contains("{"))

            {
                var first = content.IndexOf('{');

                var last = content.LastIndexOf('}');

                if (first != -1 && last != -1)

                    content = content.Substring(first, last - first + 1);
            }


            var data = JsonUtility.FromJson<BossResponseData>(content);


            if (data == null)

            {
                Debug.LogError("JSON Data is null via JsonUtility. Raw content: " + content);

                return;
            }


// 4. نمایش دیالوگ (حذف تگ‌های رنگی احتمالی با Regex)

            var cleanDialogue = Regex.Replace(data.dialogue, "<.*?>", string.Empty);

            if (outputText)
                StartCoroutine(outputText.SetText(cleanDialogue));


// 5. آپدیت وضعیت

            currentEgo = Mathf.Clamp(data.ego, 0, 100);

            if (egoSlider) egoSlider.value = currentEgo;
            
            if (characterManager != null)
                characterManager.EV = currentEgo;
            
            Debug.Log($"Logic: {data.reasoning} | Ego: {currentEgo}");


// 6. شرط پایان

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


    private string GetJsonPayload(string userMessage)

    {
        var payload = new RequestPayload();

        payload.model = modelName;

        payload.temperature = 1f;

        payload.messages = new List<MessageData>

        {
            new() { role = "system", content = systemPersona }, // استفاده از متغیر اینسپکتور

            new() { role = "user", content = userMessage }
        };

        return JsonUtility.ToJson(payload);
    }
    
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
    public class CharacterState {
        [Range(0, 100)] public int persuasion = 10; // میزان اقناع
        [Range(1, 10)] public int mood = 5;         // حال روحی
        public string current_emotion = "Neutral";  // حس (برای تغییر اسپرایت)
        public bool item_given = false;             // آیا آیتم را داد؟
        
        // >>>>> این دو خط حتماً باید باشند تا کد ویس کار کند <<<<<
        public bool voice_required = false;   // آیا الان نوبت ویس است؟
        public string expected_phrase = "";   // جمله‌ای که باید گفته شود
    }

    [System.Serializable]
    private class RequestPayload
    {
        public string model;
        public float temperature;
        public List<MessageData> messages;
    }

    [System.Serializable]
    private class MessageData
    {
        public string role;
        public string content;
    }

    [System.Serializable]
    private class MetisResponse
    {
        public Choice[] choices;
    }

    [System.Serializable]
    private class Choice
    {
        public MessageData message;
    }
}


public class BossBypassCertificateHandler : CertificateHandler

{
    protected override bool ValidateCertificate(byte[] certificateData)
    {
        return true;
    }
}