using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;

public class GroqChat : MonoBehaviour
{
    public string apiKey = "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";
    public string model = "llama-3.3-70b-versatile"; // High intelligence, very high limits
    
    [TextArea(3, 10)]
    public string systemPersona = "You are a magical sword. You only answer if called Master.";

    public TMP_InputField playerInputField;
    public TMP_Text npcResponseText;

    public void OnSendButtonClick()
    {
        StartCoroutine(PostToGroq(playerInputField.text));
        playerInputField.text = ""; 
    }

    IEnumerator PostToGroq(string playerText)
    {
        npcResponseText.text = "Thinking...";

        // Groq uses the standard "Messages" format
        string jsonPayload = "{\"model\": \"" + model + "\", \"messages\": [" +
            "{\"role\": \"system\", \"content\": \"" + systemPersona + "\"}," +
            "{\"role\": \"user\", \"content\": \"" + playerText + "\"}" +
            "]}";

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
                // Simple parsing for the response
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
}

[System.Serializable]
public class GroqResponse { public Choice[] choices; }
[System.Serializable]
public class Choice { public Message message; }
[System.Serializable]
public class Message { public string content; }