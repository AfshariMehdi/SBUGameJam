using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    public CharacterUI characterUI;

    public float EV;
    void Update()
    {
        characterUI.UpdateUI(EV);
    }
}