using System;
using UnityEngine;

[Serializable]
public class CharacterPersonality
{
    public string characterName;

    [Range(0f, 2f)]
    public float logicalMultiplier = 1f;

    [Range(0f, 2f)]
    public float emotionalMultiplier = 1f;

    [Range(0f, 2f)]
    public float happinessMultiplier = 1f;

    public float GetMultiplier(DecisionType type)
    {
        switch (type)
        {
            case DecisionType.Logical: return logicalMultiplier;
            case DecisionType.Emotional: return emotionalMultiplier;
            case DecisionType.Happiness: return happinessMultiplier;
            default: return 1f;
        }
    }
}