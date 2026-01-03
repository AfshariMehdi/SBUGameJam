using UnityEngine;
using System.Collections;

public class MicRecorder : MonoBehaviour
{
    public AudioClip RecordedClip;
    public int sampleRate = 16000;

    private string _device;
    private bool _isRecording = false;

    public void StartRecording()
    {
        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("No microphone detected!");
            return;
        }

        _device = Microphone.devices[0];
        RecordedClip = Microphone.Start(_device, false, 10, sampleRate);
        _isRecording = true;
    }

    public AudioClip StopRecording()
    {
        if (!_isRecording) return null;

        Microphone.End(_device);
        _isRecording = false;

        return RecordedClip;
    }
}