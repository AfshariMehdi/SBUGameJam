using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using TMPro;
// If you use RTLTMPro, uncomment the next line and change 'TMP_Text' to 'RTLTextMeshPro'
// using RTLTMPro; 

public abstract class BaseAIChat : MonoBehaviour
{
    [Header("Base Settings")]
    public string apiKey = "PASTE_NEW_KEY_HERE";
    [TextArea(3, 10)] public string systemPersona = "You are a Game Master. Respond only in JSON.";
    
    [Header("UI References")]
    public TMP_InputField inputField;
    public TMP_Text outputText; // Change to RTLTextMeshPro if needed
    public Button sendButton;
    public TMP_Text buttonText;

    [Header("Cooldown")]
    public float cooldownTime = 5f;
    private float currentCooldown = 0f;

    // --- SHARED LOGIC ---
    
    void Update()
    {
        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
            if (sendButton) sendButton.interactable = false;
            if (buttonText) buttonText.text = $"Wait {Mathf.Ceil(currentCooldown)}s";
        }
        else if (sendButton && !sendButton.interactable)
        {
            sendButton.interactable = true;
            if (buttonText) buttonText.text = "Send";
        }
    }

    public void OnSendButtonClick()
    {
        if (string.IsNullOrEmpty(inputField.text)) return;
        StartCoroutine(ProcessRequest(inputField.text));
        inputField.text = "";
        currentCooldown = cooldownTime;
    }

    // --- THE CORE NETWORK LOGIC ---
    
    IEnumerator ProcessRequest(string prompt)
    {
        if (outputText) outputText.text = "Thinking...";

        string url = GetApiUrl();
        string jsonPayload = GetJsonPayload(prompt);

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            
            // Allow children to override headers (e.g. Gemini doesn't use Bearer)
            SetupHeaders(req);

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                try {
                    string content = ParseResponse(req.downloadHandler.text);
                    if (outputText) outputText.text = content;
                } catch (System.Exception e) {
                    if (outputText) outputText.text = "Error Parsing: " + e.Message;
                }
            }
            else
            {
                Debug.LogError("API Error: " + req.downloadHandler.text);
                if (outputText) outputText.text = $"Error: {req.responseCode}";
            }
        }
    }

    // --- ABSTRACT METHODS (Children MUST implement these) ---
    protected abstract string GetApiUrl();
    protected abstract string GetJsonPayload(string userMessage);
    protected abstract string ParseResponse(string jsonResponse);

    // Virtual method (Children CAN override if needed, default is Bearer Auth)
    protected virtual void SetupHeaders(UnityWebRequest req)
    {
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
    }
}