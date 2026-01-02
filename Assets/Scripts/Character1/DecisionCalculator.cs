using UnityEngine;

public static class DecisionCalculator
{
    public static float Calculate(
        DecisionType type,
        DecisionState state,
        CharacterPersonality personality)
    {
        return Mathf.Clamp01(
            state.GetValue(type) * personality.GetMultiplier(type)
        );
    }
}