using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CharacterUI : MonoBehaviour
{
    public Image faceImage;
    public List<DecisionImage> decisionImages;

    public void UpdateUI(DecisionType type, float value)
    {
        DecisionImage selected = null;

        foreach (var img in decisionImages)
        {
            if (img.type == type && value >= img.minValue)
            {
                if (selected == null || img.minValue > selected.minValue)
                    selected = img;
            }
        }

        if (selected != null)
            faceImage.sprite = selected.sprite;
    }
}