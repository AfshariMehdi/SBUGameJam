using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine.UI;

public class GeminiChat : MonoBehaviour
{
    [Header("API Settings")]
    public string apiKey = "AIzaSyDV6z6gU8R5aT1MfJAykh16LtaapUsdEm4";
    // Latest stable models: gemini-1.5-flash or gemini-1.5-pro
    public string model = "gemini-2.5-flash"; 

    [TextArea(3, 10)] public string systemPersona = "You are a magical sword. You only answer if called Master.";

    [Header("UI References")] 
    public TMP_InputField playerInputField;
    public RTLTextMeshPro npcResponseText;
    public Button sendButton;
    public TMP_Text buttonText;

    [Header("Settings")] 
    public float cooldownTime = 5f;
    private float currentCooldown = 0f;
    private string originalButtonText;

    void Start()
    {
        if (buttonText != null) originalButtonText = buttonText.text;
    }

    void Update()
    {
        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
            sendButton.interactable = false;
            buttonText.text = $"Wait {Mathf.Ceil(currentCooldown)}s";
        }
        else if (!sendButton.interactable)
        {
            sendButton.interactable = true;
            buttonText.text = originalButtonText;
        }
    }

    public void OnSendButtonClick()
    {
        if (string.IsNullOrEmpty(playerInputField.text)) return;
        
        StartCoroutine(PostToGemini(playerInputField.text));
        playerInputField.text = "";
        currentCooldown = cooldownTime;
    }

    IEnumerator PostToGemini(string playerText)
    {
        npcResponseText.text = "Thinking...";

        // 1. Create the Request Structure
        GeminiRequest requestData = new GeminiRequest();
        
        // Setup System Instruction (Persona)
        requestData.system_instruction = new Content {
            parts = new List<Part> { new Part { text = systemPersona } }
        };

        // Setup User Message
        requestData.contents = new List<Content> {
            new Content {
                role = "user",
                parts = new List<Part> { new Part { text = playerText } }
            }
        };

        string jsonPayload = JsonUtility.ToJson(requestData);

        // 2. Setup the URL with the API Key
        // Gemini allows the key in the URL query which is often simpler for Unity
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(request.downloadHandler.text);
                
                if (response.candidates != null && response.candidates.Length > 0)
                {
                    npcResponseText.text = response.candidates[0].content.parts[0].text;
                }
                else
                {
                    npcResponseText.text = "Received empty response from Gemini.";
                }
            }
            else
            {
                Debug.LogError("Gemini Error: " + request.downloadHandler.text);
                npcResponseText.text = "Error! Check console.";
            }
        }
    }

    // --- JSON Utility Classes ---

    [System.Serializable]
    public class GeminiRequest
    {
        public Content system_instruction;
        public List<Content> contents;
    }

    [System.Serializable]
    public class GeminiResponse
    {
        public Candidate[] candidates;
    }

    [System.Serializable]
    public class Candidate
    {
        public Content content;
    }

    [System.Serializable]
    public class Content
    {
        public string role;
        public List<Part> parts;
    }

    [System.Serializable]
    public class Part
    {
        public string text;
    }
}