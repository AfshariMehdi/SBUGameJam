using UnityEngine;

[System.Serializable]
public class GameState {
    public int hp = 20;
    public int gold = 0;
    public System.Collections.Generic.List<string> inventory = new System.Collections.Generic.List<string>();

    public string ToJson() => JsonUtility.ToJson(this);
}