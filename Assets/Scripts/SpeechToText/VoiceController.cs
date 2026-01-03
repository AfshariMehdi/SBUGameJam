using UnityEngine;

public class VoiceController : MonoBehaviour
{
    public MicRecorder mic;
    public WhisperManager whisper;

    public void StartRec()
    {
        mic.StartRecording();
    }

    public void StopRecAndSend()
    {
        var clip = mic.StopRecording();
        StartCoroutine(whisper.TranscribeAudioClip(clip));
    }
}