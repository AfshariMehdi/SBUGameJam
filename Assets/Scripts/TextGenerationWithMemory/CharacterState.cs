using UnityEngine;
using UnityEngine.UI; // برای استفاده از Image و Slider

[System.Serializable]
public class CharacterState {
    [Range(0, 100)] public int persuasion = 0; // درصد اقناع (0 تا 100)
    [Range(1, 10)] public int mood = 5;        // حال روحی (1=عصبانی، 10=خوشحال)
    public string current_emotion = "Neutral"; // برای تغییر اسپرایت (Happy, Angry, Suspicious)
    public bool item_given = false;            // آیا آیتم را داد؟
}

[System.Serializable]
public class AIResponseData {
    public string reasoning;      // تفکر هوش مصنوعی (فقط در کنسول)
    public string dialogue;       // چیزی که بازیکن می‌خواند/می‌شنود
    public CharacterState state;  // وضعیت جدید شخصیت
}