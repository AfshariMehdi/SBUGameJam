using System;
using UnityEngine;

[Serializable]
public class DecisionImage
{
    public DecisionType type;

    [Range(0f, 1f)]
    public float minValue;

    public Sprite sprite;
}