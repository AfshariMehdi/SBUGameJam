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

    [Header("Typing Audio")]
    public bool playTypingSound = false;
    public AudioSource typingAudioSource;
    public AudioClip[] typingClips;
    [Range(0f, 1f)] public float typingVolume = 0.8f;
    [Range(0f, 0.2f)] public float pitchRange = 0.08f;
    public float minSoundInterval = 0.05f;
    public bool skipWhitespaceSound = true;

    private RTLTextMeshPro _textUI;
    private Coroutine _typeRoutine;
    private float _lastSoundTime = -10f;
    public FadeController fadeController;
    void Awake()
    {
        _textUI = GetComponent<RTLTextMeshPro>();
    }

    void OnDisable()
    {
        if (_typeRoutine != null)
        {
            StopCoroutine(_typeRoutine);
            _typeRoutine = null;
        }
    }

    public IEnumerator SetText(string newRawText)
    {
        if (_textUI == null)
            _textUI = GetComponent<RTLTextMeshPro>();

        IsFinished = false;
        _lastSoundTime = -10f;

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
            if (i > 0)
                TryPlayTypingSound(i - 1);

            yield return new WaitForSeconds(typeCharTime);
        }

        FinishTyping();
    }

    private void TryPlayTypingSound(int charIndex)
    {
        if (!playTypingSound || typingClips == null || typingClips.Length == 0)
            return;

        if (skipWhitespaceSound &&
            _textUI.textInfo != null &&
            _textUI.textInfo.characterInfo != null &&
            charIndex >= 0 &&
            charIndex < _textUI.textInfo.characterInfo.Length)
        {
            char ch = _textUI.textInfo.characterInfo[charIndex].character;
            if (char.IsWhiteSpace(ch) || ch == '\u200B' || ch == '\0')
                return;
        }

        if (Time.unscaledTime - _lastSoundTime < minSoundInterval)
            return;

        AudioClip clip = GetRandomTypingClip();
        if (clip == null)
            return;

        EnsureAudioSource();
        typingAudioSource.pitch = UnityEngine.Random.Range(1f - pitchRange, 1f + pitchRange);
        typingAudioSource.PlayOneShot(clip, typingVolume);
        _lastSoundTime = Time.unscaledTime;
    }

    private AudioClip GetRandomTypingClip()
    {
        int startIndex = UnityEngine.Random.Range(0, typingClips.Length);
        for (int offset = 0; offset < typingClips.Length; offset++)
        {
            AudioClip candidate = typingClips[(startIndex + offset) % typingClips.Length];
            if (candidate != null)
                return candidate;
        }
        return null;
    }

    private void EnsureAudioSource()
    {
        if (typingAudioSource != null)
            return;

        typingAudioSource = GetComponent<AudioSource>();
        if (typingAudioSource == null)
            typingAudioSource = gameObject.AddComponent<AudioSource>();

        typingAudioSource.playOnAwake = false;
        typingAudioSource.spatialBlend = 0f;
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