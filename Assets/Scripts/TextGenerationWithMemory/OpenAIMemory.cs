using UnityEngine;

public class OpenAIMemory : OpenAIStyleBaseMemory
{
    // 1. Define the specific OpenAI models you want to use
    public enum OpenAIModel { 
        GPT_4o, 
        GPT_4o_mini, 
        GPT_3_5_Turbo 
    }

    [Header("OpenAI Settings")]
    public OpenAIModel selectedModel = OpenAIModel.GPT_4o_mini;

    protected override string GetApiUrl()
    {
        // 2. Set the 'modelName' string (inherited from Parent) based on your dropdown
        switch (selectedModel)
        {
            case OpenAIModel.GPT_4o:      modelName = "gpt-4o"; break;
            case OpenAIModel.GPT_4o_mini: modelName = "gpt-4o-mini"; break;
            case OpenAIModel.GPT_3_5_Turbo: modelName = "gpt-3.5-turbo"; break;
        }

        // 3. Return the official OpenAI endpoint
        return "https://api.openai.com/v1/chat/completions";
    }
}