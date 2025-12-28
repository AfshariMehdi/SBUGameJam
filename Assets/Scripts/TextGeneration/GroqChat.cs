using UnityEngine;

public class GroqChat : OpenAIStyleBase
{
    // Clean dropdown with the best 2025 options
    public enum GroqModel { 
        GPT_OSS_120b_Reasoning, // Smartest (OpenAI)
        Llama_3_3_70b_Versatile, // Most Reliable (Meta)
        Llama_4_Maverick,        // Newest Tech (Meta)
        Qwen_3_32b_Logic         // Best Logic/Math (Qwen)
    }

    [Header("Groq Model Selection")]
    public GroqModel selectedModel = GroqModel.GPT_OSS_120b_Reasoning;

    protected override string GetApiUrl()
    {
        // Switch logic to set the exact string Groq expects
        switch (selectedModel)
        {
            case GroqModel.GPT_OSS_120b_Reasoning: 
                modelName = "openai/gpt-oss-120b"; 
                break;
                
            case GroqModel.Llama_3_3_70b_Versatile: 
                modelName = "llama-3.3-70b-versatile"; 
                break;
                
            case GroqModel.Llama_4_Maverick: 
                modelName = "meta-llama/llama-4-maverick-17b-128e-instruct"; 
                break;

            case GroqModel.Qwen_3_32b_Logic:
                modelName = "qwen/qwen3-32b";
                break;
        }

        // Return the standard Groq API URL
        return "https://api.groq.com/openai/v1/chat/completions";
    }
}