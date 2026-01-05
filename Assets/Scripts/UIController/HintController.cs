using UnityEngine;
using TMPro;
using DG.Tweening;

public class HintController : MonoBehaviour
{
    [Header("Hints")]
    public TextMeshProUGUI[] hints;

    [Header("Settings")]
    public float fadeDuration = 0.5f;
    public float delayBetweenHints = 0.7f;

    private bool isShowing = false;

    public void ShowHints()
    {
        if (isShowing) return;
        isShowing = true;

        Sequence seq = DOTween.Sequence();

        foreach (TextMeshProUGUI hint in hints)
        {
            hint.alpha = 0f;

            seq.Append(
                hint.DOFade(1f, fadeDuration)
            );

            seq.AppendInterval(delayBetweenHints);
        }
    }
}
