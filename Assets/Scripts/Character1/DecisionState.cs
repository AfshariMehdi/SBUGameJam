using System.Collections.Generic;
using UnityEngine;

public class DecisionState
{
    private Dictionary<DecisionType, float> values =
        new Dictionary<DecisionType, float>();

    public void SetValue(DecisionType type, float value)
    {
        values[type] = Mathf.Clamp01(value);
    }

    public float GetValue(DecisionType type)
    {
        return values.ContainsKey(type) ? values[type] : 0f;
    }
}