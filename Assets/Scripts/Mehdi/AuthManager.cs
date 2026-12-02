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

    [Header("Google AI Studio Config")]
    public string modelName = MetisConfig.DefaultModelName;

    private void Start()
    {
        // اگر قبلاً کلید گوگل ذخیره شده، لود کن
        if (PlayerPrefs.HasKey(MetisConfig.ApiKeyPlayerPrefsKey))
        {
            keyInputField.text = PlayerPrefs.GetString(MetisConfig.ApiKeyPlayerPrefsKey);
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

        // اعتبارسنجی کلید از طریق لیست مدل‌های Google AI Studio (بدون نیاز به بار پردازشی مدل و بدون خطای 503 شلوغی مدل)
        string url = MetisConfig.GeminiBaseUrl;
        const int maxAttempts = 2;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                req.certificateHandler = new BypassCertificateHandler();
                MetisConfig.ApplyGoogleAuthHeaders(req, apiKey);

                yield return req.SendWebRequest();

                string responseBody = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;

                if (req.result == UnityWebRequest.Result.Success && GeminiApiUtility.HasValidModelsList(responseBody))
                {
                    // === موفقیت ===
                    statusText.text = "تایید شد! ورود به بازی...";
                    statusText.color = Color.green;

                    // ذخیره در حافظه موقت و PlayerPrefs
                    MetisConfig.SetApiKey(apiKey, persist: true);

                    yield return new WaitForSeconds(1f);
                    SceneManager.LoadScene(gameSceneName);
                    yield break;
                }

                bool canRetry = attempt + 1 < maxAttempts && MetisConfig.IsTransientHttpError(req.responseCode, req.result);
                if (canRetry)
                {
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                // === شکست ===
                confirmButton.interactable = true;
                long code = req.responseCode;

                if (req.result == UnityWebRequest.Result.Success)
                {
                    statusText.text = "خطا: پاسخ نامعتبر از سرور دریافت شد (احتمال اختلال شبکه یا پروکسی).";
                }
                else
                {
                    statusText.text = GeminiApiUtility.FormatFriendlyError(code, responseBody);
                }

                statusText.color = Color.red;
                Debug.LogError(req.error + " | " + responseBody);
                yield break;
            }
        }
    }
}