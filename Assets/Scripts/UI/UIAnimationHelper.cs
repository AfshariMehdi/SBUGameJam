using UnityEngine;

public class UIAnimationHelper : MonoBehaviour
{
    public void HideWindow()
    {
        UIAnimationManager.Instance.HideWindow(this.GetComponent<RectTransform>(), 0.5f);
    }
}
