using UnityEngine;
using DG.Tweening;

public class UIAnimationManager : MonoBehaviour
{
    private static UIAnimationManager _instance;

    public static UIAnimationManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<UIAnimationManager>();
                if (_instance == null)
                {
                    var go = new GameObject("UIAnimationManager");
                    _instance = go.AddComponent<UIAnimationManager>();
                }
            }
            return _instance;
        }
    }

    private void Awake()
    {
        // Keep UIAnimationManager scene-scoped so returning to MainMenu never destroys the new scene's UIManager GameObject
        if (_instance != null && _instance != this && _instance.gameObject.scene == gameObject.scene)
        {
            Destroy(this);
            return;
        }

        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public void ShowWindow(RectTransform window, float showWindowDuration)
    {
        if (window == null) return;
    
        window.gameObject.SetActive(true);
        window.DOKill();
    
        window.DOScale(1f, showWindowDuration).From(0f).SetEase(Ease.OutBack).SetUpdate(true);
    }
    
    public void ShowDialogueWindow(RectTransform window, float showWindowDuration, FarsiTypewriter fw)
    {
        if (window == null) return;

        window.gameObject.SetActive(true);
        window.DOKill();

        window.DOScale(1f, showWindowDuration)
            .From(0f)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (fw == null) return;
                if (!fw.gameObject.activeInHierarchy)
                    fw.gameObject.SetActive(true);
                
                fw.StartTyping();
            });
    }
    
    public void HideWindow(RectTransform window, float hidWindowDuration)
    {
        if (window == null) return;
    
        window.DOKill();
        window.DOScale(0f, hidWindowDuration).SetEase(Ease.InQuad).OnComplete(() =>
        {
            if (window != null)
                window.gameObject.SetActive(false);
        }).SetUpdate(true);
    }
}