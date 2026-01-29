using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement; // برای تغییر صحنه

[System.Serializable]
public class StorySegment
{
    [Header("Basic Text")]
    [TextArea] public string cleanText; // متنی که اول تایپ می‌شود (بدون تگ)
    
    [Header("Special Effects")]
    public string finalText; // متن نهایی (برای افکت شکستن یا تغییر ناگهانی)
    public bool triggerBreakEffect; // آیا افکت شکستن (صدا + لرزش) اجرا شود؟
    
    [Header("Color Fade Settings")]
    public bool triggerColorFade; // آیا افکت تغییر رنگ نرم اجرا شود؟
    public Color targetColor = Color.red; // رنگ نهایی چی باشد؟ (قرمز، طلایی، فیروزه‌ای...)
    public string textBeforeColor; // متنِ قبل از کلمه رنگی (مثلاً: "نه با شمشیر، که با ")
    public string textToColor;     // کلمه‌ای که رنگ عوض می‌کند (مثلاً: "حقیقت")
    public string textAfterColor;  // متنِ بعد از کلمه رنگی (مثلاً: " او را به زانو درآوردی.")
}

public class StorySequenceManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text storyText; 
    public RTLTypewriter tw; // رفرنس به اسکریپت تایپ‌رایتر
    public AudioSource audioSource;
    public AudioClip breakSound;

    [Header("Timing Settings")]
    public float startDelay = 1f;      
    public float readTime = 2f;        
    public float fadeOutTime = 1f;
    public float colorTransitionDuration = 1.5f;

    [Header("Scene Management")]
    public string nextSceneName; // نام صحنه‌ای که بعد از اتمام متن‌ها لود می‌شود (مثلاً VideoScene)

    [Header("Sentences")]
    public StorySegment[] segments;

    void Start()
    {
        StartCoroutine(PlaySequence());
    }

    IEnumerator PlaySequence()
    {
        storyText.text = "";
        storyText.alpha = 0;

        yield return new WaitForSeconds(startDelay);

        for (int i = 0; i < segments.Length; i++)
        {
            StorySegment seg = segments[i];

            // 1. نمایش و تایپ متن ساده
            storyText.alpha = 1; 
            tw.SetText(seg.cleanText); 
            
            // 2. محاسبه زمان انتظار برای اتمام تایپ (تعداد کاراکتر * سرعت تقریبی)
            // نکته: اگر سرعت تایپ‌رایتر شما ثابت است، این عدد 0.05f را تنظیم کنید
            yield return new WaitForSeconds((seg.cleanText.Length * 0.06f) + 1f); 

            // 3. اجرای افکت‌ها بعد از پایان تایپ
            
            // الف) افکت شکستن
            if (seg.triggerBreakEffect)
            {
                if(audioSource && breakSound) audioSource.PlayOneShot(breakSound);
                yield return new WaitForSeconds(0.1f); // سینک شدن صدا
                if (!string.IsNullOrEmpty(seg.finalText)) storyText.text = seg.finalText;
            }

            // ب) افکت تغییر رنگ نرم (Color Fade)
            if (seg.triggerColorFade)
            {
                yield return StartCoroutine(FadeTextToColor(seg.textBeforeColor, seg.textToColor, seg.textAfterColor, seg.targetColor));
            }
            // ج) جایگزینی ساده (اگر افکت شکستن نبود ولی متن نهایی داشتیم)
            else if (!string.IsNullOrEmpty(seg.finalText) && !seg.triggerBreakEffect)
            {
                storyText.text = seg.finalText;
            }

            // 4. زمان خواندن (مکث روی جمله کامل)
            yield return new WaitForSeconds(readTime);

            // 5. فید اوت (محو شدن)
            float t = 1;
            while (t > 0)
            {
                t -= Time.deltaTime / fadeOutTime;
                storyText.alpha = t;
                yield return null;
            }
            
            yield return new WaitForSeconds(0.5f); // وقفه کوتاه بین جملات
        }

        Debug.Log("Sequence Finished. Loading Next Scene...");
        if(!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    // --- کوروتین تغییر رنگ نرم ---
    IEnumerator FadeTextToColor(string pre, string colored, string post, Color target)
    {
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / colorTransitionDuration;
            
            // تبدیل رنگ از سفید به رنگ هدف
            Color currentColor = Color.Lerp(Color.white, target, t);
            
            // تبدیل به کد هگز
            string hexColor = ColorUtility.ToHtmlStringRGB(currentColor);

            // ساختن متن جدید: (متن قبل) + (کلمه رنگی) + (متن بعد)
            storyText.text = $"{pre}<color=#{hexColor}>{colored}</color>{post}";

            yield return null;
        }
        
        // اطمینان از رنگ نهایی
        string finalHex = ColorUtility.ToHtmlStringRGB(target);
        storyText.text = $"{pre}<color=#{finalHex}>{colored}</color>{post}";
    }
}