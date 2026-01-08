using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using System.Collections;
using System.Text;

public class AuthManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField keyInputField;
    public Button confirmButton;
    public TextMeshProUGUI statusText;
    public string gameSceneName = "GameScene"; // اسم صحنه بازی

    private void Start()
    {
        // اگر قبلاً کلیدی ذخیره شده، لود کن
        if (PlayerPrefs.HasKey("SavedMetisKey"))
        {
            keyInputField.text = PlayerPrefs.GetString("SavedMetisKey");
        }

        confirmButton.onClick.AddListener(OnConfirmClicked);
    }

    void OnConfirmClicked()
    {
        string key = keyInputField.text.Trim();
        if (string.IsNullOrEmpty(key))
        {
            statusText.text = "لطفاً کلید را وارد کنید!";
            statusText.color = Color.yellow;
            return;
        }

        StartCoroutine(TestKeyValidity(key));
    }

    IEnumerator TestKeyValidity(string apiKey)
    {
        confirmButton.interactable = false;
        statusText.text = "در حال بررسی اعتبار کلید...";
        statusText.color = Color.white;

        // ارسال یک درخواست بسیار سبک (۱ توکن) برای تست
        string url = "https://api.metisai.ir/openai/v1/chat/completions";
        string jsonPayload = "{\"model\": \"gpt-4o-mini\", \"messages\": [{\"role\": \"user\", \"content\": \"hi\"}], \"max_tokens\": 1}";

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(jsonPayload);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", "Bearer " + apiKey);

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                // === موفقیت ===
                statusText.text = "تایید شد! ورود به بازی...";
                statusText.color = Color.green;

                // 1. ذخیره در حافظه موقت (برای استفاده در بازی)
                MetisConfig.APIKey = apiKey;

                // 2. ذخیره دائمی (برای دفعه بعد)
                PlayerPrefs.SetString("SavedMetisKey", apiKey);
                PlayerPrefs.Save();

                yield return new WaitForSeconds(1f);
                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                // === شکست ===
                confirmButton.interactable = true;
                long code = req.responseCode;

                if (code == 401)
                {
                    statusText.text = "خطا: کلید نامعتبر است (401).";
                }
                else if (code == 429)
                {
                    statusText.text = "خطا: اعتبار (شارژ) کلید تمام شده است (429).";
                }
                else if (code == 0)
                {
                    statusText.text = "خطا: اینترنت قطع است.";
                }
                else
                {
                    statusText.text = $"خطای ناشناخته: {code}";
                }
                statusText.color = Color.red;
                Debug.LogError(req.error + " | " + req.downloadHandler.text);
            }
        }
    }
}