using UnityEngine;
using UnityEngine.Events;

public class MicRecorder : MonoBehaviour
{
    public AudioClip RecordedClip;
    public int sampleRate = 16000;

    public UnityEvent onRecordStart;
    public UnityEvent onRecordStop;

    private string _device;
    private bool _isRecording = false;

    public bool IsRecording => _isRecording;

    public void ToggleRecording()
    {
        if (_isRecording)
            StopInternal();
        else
            StartInternal();
    }

    private void StartInternal()
    {
        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("No microphone detected!");
            return;
        }

        _device = Microphone.devices[0];
        RecordedClip = Microphone.Start(_device, false, 10, sampleRate);
        _isRecording = true;

        onRecordStart?.Invoke();
        Debug.Log("🎙️ Recording started");
    }

    private void StopInternal()
    {
        Microphone.End(_device);
        _isRecording = false;

        onRecordStop?.Invoke();
        Debug.Log("🛑 Recording stopped");
    }
}
