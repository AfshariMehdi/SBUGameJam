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
        int index = 0; 
        for (int i = 0; i < minvalue.Count && i < sprites.Length; i++)
        {
            if (value > minvalue[i])
            {
                index = i;
            }
        }

        targetImage.sprite = sprites[index];
    }


}