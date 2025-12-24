using System;
using System.Collections.Generic;

[Serializable]
public class GeminiRequest
{
    public Contents[] contents;
    public SystemInstruction system_instruction;
}

[Serializable]
public class Contents
{
    public Parts[] parts;
}

[Serializable]
public class SystemInstruction
{
    public Parts[] parts;
}

[Serializable]
public class Parts
{
    public string text;
}

// These classes are for the response we get BACK from Google
[Serializable]
public class GeminiResponse
{
    public Candidate[] candidates;
    // This helps us see why it failed
    public PromptFeedback promptFeedback; 
}

[Serializable]
public class PromptFeedback {
    public string blockReason;
}

[Serializable]
public class Candidate
{
    public Content content;
}

[Serializable]
public class Content
{
    public Parts[] parts;
}