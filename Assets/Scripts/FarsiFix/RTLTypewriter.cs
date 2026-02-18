using System;
using System.Collections;
using UnityEngine;
using RTLTMPro;
using TMPro;

[RequireComponent(typeof(RTLTextMeshPro))]
public class RTLTypewriter : MonoBehaviour
{
    [Header("Settings")]
    public bool typeWriterEffect = true;
    public float typeCharTime = 0.05f;
    public bool IsFinished { get; private set; } = true;
    public event Action OnTypingFinished;

    private RTLTextMeshPro _textUI;
    private Coroutine _typeRoutine;
    public FadeController fadeController;
    void Awake()
    {
        _textUI = GetComponent<RTLTextMeshPro>();
    }

    public IEnumerator SetText(string newRawText)
    {
        IsFinished = false;

        if (_typeRoutine != null)
            StopCoroutine(_typeRoutine);

        _textUI.text = newRawText ?? "";
        _textUI.maxVisibleCharacters = 0;

        if (fadeController != null && fadeController.gameObject.activeInHierarchy)
        {
            yield return StartCoroutine(fadeController.FadeIn());
        }

        if (typeWriterEffect)
            _typeRoutine = StartCoroutine(TypeTextCoroutine());
        else
        {
            _textUI.maxVisibleCharacters = 9999;
            FinishTyping();
        }
    }


    private IEnumerator TypeTextCoroutine()
    {
        _textUI.ForceMeshUpdate();
        int totalCharacters = _textUI.textInfo.characterCount;
        _textUI.maxVisibleCharacters = 0;

        for (int i = 0; i <= totalCharacters; i++)
        {
            _textUI.maxVisibleCharacters = i;
            yield return new WaitForSeconds(typeCharTime);
        }

        FinishTyping();
    }
    private void FinishTyping()
    {
        IsFinished = true; 
        _typeRoutine = null;
        OnTypingFinished?.Invoke();
    }
    
    public IEnumerator WaitUntilFinished(float offsetTime = 0f)
    {
        yield return new WaitUntil(() => IsFinished);

        if (offsetTime > 0)
            yield return new WaitForSeconds(offsetTime);
    }
}