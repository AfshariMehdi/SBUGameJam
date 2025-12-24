using System;
using System.Collections;
using UnityEngine;
using ArabicSupport;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class NewFarsiTypewriter : MonoBehaviour
{
    [Header("Settings")]
    public float startDelay = 0.2f; 
    public float typeCharTime = 0.05f;

    private TextMeshProUGUI _textUI;
    private string _lastObservedText = "";
    private Coroutine _typingCoroutine;
    private bool _isInternalChange = false;

    void Awake()
    {
        _textUI = GetComponent<TextMeshProUGUI>();
        // Required for ArabicFixer to look right
        _textUI.isRightToLeftText = false; 
        _textUI.alignment = TextAlignmentOptions.TopRight;
    }

    void LateUpdate()
    {
        // If the AI API (or anything else) changed the text component's string
        if (_textUI.text != _lastObservedText && !_isInternalChange)
        {
            string newTextFromAPI = _textUI.text;
            _lastObservedText = newTextFromAPI;

            // Stop any current typing and restart with the new text
            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            _typingCoroutine = StartCoroutine(TypeTextCoroutine(newTextFromAPI));
        }
    }

    private IEnumerator TypeTextCoroutine(string rawText)
    {
        // 1. Clear the UI so the raw/broken AI text isn't visible
        _isInternalChange = true;
        _textUI.text = "";
        _isInternalChange = false;

        // 2. The 0.2s Offset you requested
        yield return new WaitForSeconds(startDelay);

        if (string.IsNullOrEmpty(rawText)) yield break;

        string currentProgress = "";
        foreach (char c in rawText)
        {
            currentProgress += c;

            // Process for Persian connectivity and line order
            string processed = ProcessPersianText(currentProgress);

            _isInternalChange = true;
            _textUI.text = processed;
            _lastObservedText = processed; // Update this so LateUpdate doesn't loop
            _isInternalChange = false;

            yield return new WaitForSeconds(typeCharTime);
        }
    }

    private string ProcessPersianText(string input)
    {
        // Fixes the Persian letters (connecting shapes)
        string fixedText = ArabicFixer.Fix(input, true, true);
        
        // Handle multi-line: ArabicFixer + TMP often requires reversed lines
        string[] lines = fixedText.Split('\n');
        Array.Reverse(lines);
        return string.Join("\n", lines);
    }
}