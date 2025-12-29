using UnityEngine;

public class GroqMemory : OpenAIStyleBaseMemory
{
    public enum GroqModel {
        GPT_OSS_120b_Reasoning,
        Llama_3_3_70b_Versatile, 
        Llama_3_1_8b_Instant,
        Mixtral_8x7b_32k
    }

    [Header("Groq Settings")]
    public GroqModel selectedModel = GroqModel.GPT_OSS_120b_Reasoning;

    protected override string GetApiUrl()
    {
        switch (selectedModel)
        {
            case GroqModel.GPT_OSS_120b_Reasoning: modelName = "openai/gpt-oss-120b"; break;
            case GroqModel.Llama_3_3_70b_Versatile: modelName = "llama-3.3-70b-versatile"; break;
            case GroqModel.Llama_3_1_8b_Instant:    modelName = "llama-3.1-8b-instant"; break;
            case GroqModel.Mixtral_8x7b_32k:        modelName = "mixtral-8x7b-32k"; break;
        }
        return "https://api.groq.com/openai/v1/chat/completions";
    }
}