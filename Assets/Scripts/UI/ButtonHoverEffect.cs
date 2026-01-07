using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.EventSystems;


public class ButtonHoverEffect : MonoBehaviour
{
    [Header("Button")]
    public Button targetButton;  // دکمه‌ای که افکت روی آن اعمال می‌شود
    public float hoverScale = 1.2f;  // اندازه دکمه در حالت hover
    public float hoverDuration = 0.2f;  // مدت زمان انیمیشن

    private Vector3 originalScale;  // اندازه اصلی دکمه

    void Start()
    {
        // ذخیره اندازه اصلی دکمه
        originalScale = targetButton.transform.localScale;

        // افزودن Event Trigger به دکمه برای شناسایی hover
        EventTrigger trigger = targetButton.gameObject.AddComponent<EventTrigger>();
        
        // افزودن حالت hover برای ماوس روی دکمه
        EventTrigger.Entry entry = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerEnter  // زمانی که ماوس روی دکمه می‌رود
        };
        entry.callback.AddListener((eventData) => OnHoverEnter());
        trigger.triggers.Add(entry);

        // افزودن حالت hover برای زمانی که ماوس از دکمه خارج می‌شود
        entry = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerExit  // زمانی که ماوس از دکمه خارج می‌شود
        };
        entry.callback.AddListener((eventData) => OnHoverExit());
        trigger.triggers.Add(entry);
    }

    void OnHoverEnter()
    {
        // انیمیشن بالا آمدن و بزرگ شدن دکمه
        targetButton.transform.DOKill();  // متوقف کردن هر انیمیشن قبلی
        targetButton.transform.DOScale(hoverScale, hoverDuration).SetEase(Ease.OutQuad);  // انیمیشن بزرگ شدن
    }

    void OnHoverExit()
    {
        // بازگشت دکمه به اندازه اصلی خود
        targetButton.transform.DOKill();  // متوقف کردن هر انیمیشن قبلی
        targetButton.transform.DOScale(originalScale, hoverDuration).SetEase(Ease.OutQuad);  // انیمیشن کوچک شدن
    }
}
