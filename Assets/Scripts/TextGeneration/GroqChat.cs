using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using RTLTMPro;
using TMPro;
using UnityEngine.UI;

public class GroqChat : MonoBehaviour
{
    public string apiKey = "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";
    public string model = "llama-3.3-70b-versatile"; // High intelligence, very high limits

    [TextArea(3, 10)] public string systemPersona = "You are a magical sword. You only answer if called Master.";

    [Header("UI References")] public TMP_InputField playerInputField;
    public RTLTextMeshPro npcResponseText;
    public Button sendButton;
    public TMP_Text buttonText;

    [Header("Settings")] public float cooldownTime = 5f;
    private float currentCooldown = 0f;
    private string originalButtonText;

    void Start()
    {
        originalButtonText = buttonText.text;
    }

    void Update()
    {
        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
            sendButton.interactable = false;
            // Update button text to show "Wait 4s..."
            buttonText.text = $"Wait {Mathf.Ceil(currentCooldown)}s";
        }
        else if (!sendButton.interactable)
        {
            // Reset when timer hits 0
            sendButton.interactable = true;
            buttonText.text = originalButtonText;
        }
    }

    public void OnSendButtonClick()
    {
        StartCoroutine(PostToGroq(playerInputField.text));
        playerInputField.text = "";
    }

    IEnumerator PostToGroq(string playerText)
    {
        npcResponseText.text = "Thinking...";

        // 1. Create the data objects
        GroqRequest requestData = new GroqRequest();
        requestData.model = model;
        requestData.messages = new Message[]
        {
            new Message { role = "system", content = systemPersona },
            new Message { role = "user", content = playerText }
        };

        // 2. Turn the object into a safe JSON string
        string jsonPayload = JsonUtility.ToJson(requestData);

        string url = "https://api.groq.com/openai/v1/chat/completions";

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                GroqResponse response = JsonUtility.FromJson<GroqResponse>(request.downloadHandler.text);
                npcResponseText.text = response.choices[0].message.content;
            }
            else
            {
                Debug.LogError("Groq Error: " + request.downloadHandler.text);
                npcResponseText.text = "Error! Check console.";
            }
        }
    }

// --- ADD THESE CLASSES AT THE BOTTOM OF YOUR FILE ---

    [System.Serializable]
    public class GroqRequest
    {
        public string model;
        public Message[] messages;
    }

    [System.Serializable]
    public class GroqResponse
    {
        public Choice[] choices;
    }

    [System.Serializable]
    public class Choice
    {
        public Message message;
    }

    [System.Serializable]
    public class Message
    {
        public string role;
        public string content;
    }
}