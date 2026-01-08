using RTLTMPro;
using UnityEngine;
using UnityEngine.UI;

public class VoiceController : MonoBehaviour
{
    public MicRecorder mic;
    public WhisperManager whisper;

    [Header("UI")]
    public Image micButtonImage;
    public Sprite idleSprite;
    public Sprite recordingSprite;

    public RTLTextMeshPro sendingIndicator;

    void Start()
    {
        if (whisper != null)
        {
            whisper.onSendStarted.AddListener(OnSendStarted);
            whisper.onSendFinished.AddListener(OnSendFinished);
        }
    }

    public void ToggleRecAndSend()
    {
        if (mic == null || whisper == null)
        {
            Debug.LogError("VoiceController: mic or whisper is not assigned!");
            return;
        }

        bool willStartRecording = !mic.IsRecording;

        mic.ToggleRecording();

    
        if (micButtonImage != null)
            micButtonImage.sprite = willStartRecording ? recordingSprite : idleSprite;

    
        if (!willStartRecording)
        {
            var clip = mic.RecordedClip;

            if (clip == null)
            {
                Debug.LogError("VoiceController: RecordedClip is null!");
                return;
            }

            StartCoroutine(whisper.TranscribeAudioClip(clip));
        }
    }

    
    private void OnSendStarted()
    {
        if (sendingIndicator != null)
            sendingIndicator.gameObject.SetActive(true);
    }

   
    private void OnSendFinished()
    {
        if (sendingIndicator != null)
            sendingIndicator.gameObject.SetActive(false);
    }
}