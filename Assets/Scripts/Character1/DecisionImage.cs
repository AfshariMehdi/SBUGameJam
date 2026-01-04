using System;
using UnityEngine;

[Serializable]
public class DecisionImage
{
    public DecisionType type;

    [Range(0f, 100f)]
    public float minValue;

    public Sprite sprite;
}