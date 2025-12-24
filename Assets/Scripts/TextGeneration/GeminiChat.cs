using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro; // Make sure you have TextMeshPro installed

public class GeminiChat : MonoBehaviour
{
    public string apiKey = "AIzaSyDV6z6gU8R5aT1MfJAykh16LtaapUsdEm4";
    public string model = "gemini-2.5-flash";  // The fast one
    
    [TextArea(3, 10)]
    public string systemPersona = "You are a grumpy dwarf blacksmith. Keep answers short.";

    public TMP_InputField playerInputField;
    public TMP_Text npcResponseText;

    public void OnSendButtonClick()
    {
        StartCoroutine(PostToGemini(playerInputField.text));
        playerInputField.text = ""; // Clear input after sending
    }

    IEnumerator PostToGemini(string playerText)
    {
        npcResponseText.text = "Connecting...";

        GeminiRequest requestData = new GeminiRequest();
        requestData.system_instruction = new SystemInstruction { parts = new Parts[] { new Parts { text = systemPersona } } };
        requestData.contents = new Contents[] { new Contents { parts = new Parts[] { new Parts { text = playerText } } } };

        string jsonPayload = JsonUtility.ToJson(requestData);
    
        // Using the stable late-2025 model
        string currentModel = "gemini-2.5-flash"; 
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{currentModel}:generateContent?key={apiKey.Trim()}";
    
        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
        
            // THE FIX: This ignores local SSL errors that cause "Error 0"
            request.certificateHandler = new BypassCertificate(); 

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(request.downloadHandler.text);
                npcResponseText.text = response.candidates[0].content.parts[0].text;
            }
            else
            {
                // This will now give you a real error if SSL wasn't the issue
                Debug.LogError($"Network Error: {request.error}");
                npcResponseText.text = "Connection failed. Check Unity Console!";
            }
        }
    }
    
    public class BypassCertificate : UnityEngine.Networking.CertificateHandler
    {
        protected override bool ValidateCertificate(byte[] certificateData)
        {
            return true; // Trust everything for the Game Jam
        }
    }
}