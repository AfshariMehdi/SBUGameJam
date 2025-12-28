using UnityEngine;
using RTLTMPro;

[RequireComponent(typeof(RTLTextMeshPro))]
[RequireComponent(typeof(RTLTypewriter))]
public class TextChangeListener : MonoBehaviour
{
    private RTLTextMeshPro _textComponent;
    private RTLTypewriter _typewriter;
    private string _lastKnownText;
    private bool _isTyping;

    void Awake()
    {
        _textComponent = GetComponent<RTLTextMeshPro>();
        _typewriter = GetComponent<RTLTypewriter>();
    }

    void Start()
    {
        _lastKnownText = _textComponent.text;
        _typewriter.OnTypingFinished += OnTypingFinishedHandler;
    }

    void OnDestroy()
    {
        if (_typewriter != null)
            _typewriter.OnTypingFinished -= OnTypingFinishedHandler;
    }

    void Update()
    {
        // If text hasn't changed, do nothing
        if (_textComponent.text == _lastKnownText) return;

        // If we are currently typing, update the cache and ignore
        if (_isTyping)
        {
            _lastKnownText = _textComponent.text;
            return;
        }

        // A change was detected from an outside source (like your Groq script)
        string newText = _textComponent.text;
        
        if (_typewriter.typeWriterEffect)
        {
            _isTyping = true;
        }

        _typewriter.SetText(newText);
        _lastKnownText = _textComponent.text;
    }

    private void OnTypingFinishedHandler()
    {
        _isTyping = false;
        // Important: Update cache after finishing so we don't trigger again
        _lastKnownText = _textComponent.text;
    }
}