using UnityEngine;

public class VoiceController : MonoBehaviour
{
    public MicRecorder mic;
    public WhisperManager whisper;

    public void ToggleRecAndSend()
    {
        if (mic == null || whisper == null)
        {
            Debug.LogError("VoiceController: mic or whisper is not assigned!");
            return;
        }

        if (!mic.IsRecording)
        {
            mic.ToggleRecording(); // شروع ضبط
        }
        else
        {
            mic.ToggleRecording(); // قطع ضبط
            var clip = mic.RecordedClip;

            if (clip == null)
            {
                Debug.LogError("VoiceController: RecordedClip is null!");
                return;
            }

            StartCoroutine(whisper.TranscribeAudioClip(clip));
        }
    }
}
