using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    public CharacterPersonality character;
    public CharacterUI characterUI;

    DecisionState state = new DecisionState();
    public float EV = 0.7f;
    void Update()
    {
        state.SetValue(DecisionType.Emotional, EV);

        float finalValue = DecisionCalculator.Calculate(
            DecisionType.Emotional,
            state,
            character
        );

        characterUI.UpdateUI(DecisionType.Emotional, finalValue);
    }
}