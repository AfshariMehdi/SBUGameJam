using UnityEngine;

public class DeepSeekMemory : OpenAIStyleBaseMemory
{
    // Define your dropdown
    public enum DeepSeekModel { DeepSeek_Chat, DeepSeek_Reasoner }
    public DeepSeekModel selectedModelEnum = DeepSeekModel.DeepSeek_Chat;

    protected override string GetApiUrl()
    {
        // Update the string modelName based on the dropdown before sending
        modelName = (selectedModelEnum == DeepSeekModel.DeepSeek_Chat) 
            ? "deepseek-chat" : "deepseek-reasoner";
        
        return "https://api.deepseek.com/chat/completions";
    }
}