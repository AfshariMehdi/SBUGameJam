using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIHintButton : MonoBehaviour
{
    [Header("UI Elements")]
    public Button openButton;
    public RectTransform panel;
    public Image backgroundImage;
    public GameObject clickableArea;  // یک GameObject که تمام صفحه را پوشش دهد برای کلیک کردن

    void Start()
    {
        openButton.onClick.AddListener(OpenPanel);

        // اضافه کردن لیسنر برای کلیک روی صفحه
        if (clickableArea != null)
        {
            EventTrigger trigger = clickableArea.AddComponent<EventTrigger>();
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.PointerClick;
            entry.callback.AddListener((data) => ClosePanel());
            trigger.triggers.Add(entry);
        }
    }

    public void OpenPanel()
    {
        backgroundImage.DOFade(0.5f, 0.5f);  // محو کردن پس زمینه

        panel.gameObject.SetActive(true);     // نمایش پنل
        panel.localScale = Vector3.zero;     // پنل ابتدا پنهان است
        panel.DOScale(1f, 0.5f).SetEase(Ease.OutBack);  // انیمیشن برای نمایش پنل

        // فعال کردن clickableArea وقتی پنل باز می‌شود
        clickableArea.SetActive(true);  
    }

    public void ClosePanel()
    {
        // انیمیشن برای بسته شدن پنل و محو پس زمینه
        panel.DOScale(0f, 0.5f).SetEase(Ease.InBack).OnComplete(() => panel.gameObject.SetActive(false));  // انیمیشن برای کوچک شدن پنل
        backgroundImage.DOFade(0f, 0.5f);  // انیمیشن محو پس زمینه

        // غیرفعال کردن clickableArea وقتی پنل بسته می‌شود
        clickableArea.SetActive(false);
    }
}
