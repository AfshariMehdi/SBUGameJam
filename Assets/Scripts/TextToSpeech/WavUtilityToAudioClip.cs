// WavUtilityToAudioClip.cs
using UnityEngine;

public static class WavUtilityToAudioClip
{
    // Convert WAV byte data to an AudioClip
    public static AudioClip ToAudioClip(byte[] wavData)
    {
        // Your implementation
        int sampleCount = wavData.Length / 2; // Assuming 16-bit PCM data
        float[] audioData = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            short sample = System.BitConverter.ToInt16(wavData, i * 2);
            audioData[i] = sample / 32768.0f; // Normalize to [-1, 1]
        }

        AudioClip clip = AudioClip.Create("TTS Clip", sampleCount, 1, 44100, false);
        clip.SetData(audioData, 0);

        return clip;
    }
}
