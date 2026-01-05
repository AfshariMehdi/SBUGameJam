using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CharacterUI : MonoBehaviour
{
    public Sprite[] sprites;
    private Image targetImage;
    public List<int> minvalue;

    private void Start()
    {
        targetImage = GetComponent<Image>();
    }

    public void UpdateUI(float value)
    {
        int index = sprites.Length - 1; 
        for (int i = 0; i < minvalue.Count && i < sprites.Length; i++)
        {
            if (value < minvalue[i])
            {
                index = i;
                break;
            }
        }

        targetImage.sprite = sprites[index];
    }


}