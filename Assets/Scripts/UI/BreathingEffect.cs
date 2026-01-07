using UnityEngine;
using DG.Tweening;

public class BreathingEffect : MonoBehaviour
{
    public float breathingDuration = 2f;  // مدت زمان یک چرخه نفس کشیدن
    public float scaleFactor = 1.05f;     // میزان افزایش اندازه در هنگام نفس کشیدن
    private Vector3 originalScale;        // اندازه اصلی شیء

    void Start()
    {
        originalScale = transform.localScale;  // ذخیره اندازه اصلی شیء
        StartBreathingEffect();  // شروع انیمیشن نفس کشیدن
    }

    void StartBreathingEffect()
    {
        // انیمیشن برای نفس کشیدن
        transform.DOScale(originalScale * scaleFactor, breathingDuration)
            .SetLoops(-1, LoopType.Yoyo)  // تکرار شدن انیمیشن به صورت بی‌پایان
            .SetEase(Ease.InOutSine);    // استفاده از یک Ease نرم برای حرکت ملایم
    }
}