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

    public event Action OnTypingFinished;

    private RTLTextMeshPro _textUI;
    private Coroutine _typeRoutine;

    void Awake()
    {
        _textUI = GetComponent<RTLTextMeshPro>();
    }

    public void SetText(string newRawText)
    {
        if (_typeRoutine != null)
            StopCoroutine(_typeRoutine);

        // 1. Set the WHOLE text immediately. 
        // This lets RTLTMPro fix the ligatures for the entire sentence.
        _textUI.text = newRawText;
        
        if (typeWriterEffect)
        {
            _typeRoutine = StartCoroutine(TypeTextCoroutine());
        }
        else
        {
            _textUI.maxVisibleCharacters = 9999;
            OnTypingFinished?.Invoke();
        }
    }

    private IEnumerator TypeTextCoroutine()
    {
        // 2. IMPORTANT FOR UNITY 6: 
        // We must force the mesh to update so Unity knows how many characters exist.
        _textUI.ForceMeshUpdate();
        
        // Get the count of characters AFTER they have been fixed/reshaped.
        TMP_TextInfo textInfo = _textUI.textInfo;
        int totalCharacters = textInfo.characterCount;

        // 3. Start with 0 visible
        _textUI.maxVisibleCharacters = 0;

        for (int i = 0; i <= totalCharacters; i++)
        {
            _textUI.maxVisibleCharacters = i;
            yield return new WaitForSeconds(typeCharTime);
        }

        // Ensure everything is visible at the end
        _textUI.maxVisibleCharacters = 9999;
        _typeRoutine = null;
        OnTypingFinished?.Invoke();
    }
}