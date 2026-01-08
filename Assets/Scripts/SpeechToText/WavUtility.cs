using UnityEngine;
using System;
using System.Text;

public static class WavUtility
{
    public static byte[] FromAudioClip(AudioClip clip)
    {
        // 1. دریافت تمام نمونه‌های صدا
        var samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        // =========================================================
        // بخش جدید: حذف سکوت از انتهای فایل (Trimming Silence)
        // =========================================================
        int realSampleCount = samples.Length;
        
        // از آخر فایل به عقب برمی‌گردیم تا اولین جایی که صدا وجود دارد را پیدا کنیم
        for (int i = samples.Length - 1; i >= 0; i--)
        {
            // آستانه 0.001 برای تشخیص نویز زمینه کافی است
            if (Mathf.Abs(samples[i]) > 0.001f) 
            {
                realSampleCount = i + 1;
                break;
            }
        }

        // اگر کل فایل سکوت بود یا خیلی کوتاه شد، یک حداقل طولی در نظر می‌گیریم
        if (realSampleCount < 1000) realSampleCount = 1000;
        
        // طول باید زوج باشد (برای فرمت 16 بیتی)
        if (realSampleCount % 2 != 0) realSampleCount++;

        Debug.Log($"[WavUtility] Original: {samples.Length} samples | Trimmed: {realSampleCount} samples");

        // =========================================================
        // تبدیل و ساخت فایل WAV با طول واقعی (نه طول ۱۰ ثانیه)
        // =========================================================
        short[] intData = new short[realSampleCount];
        byte[] bytesData = new byte[realSampleCount * 2];

        const float rescaleFactor = 32767f;
        for (int i = 0; i < realSampleCount; i++)
        {
            // Clamp کردن برای جلوگیری از خرابی صدا در صورت بلند بودن بیش از حد
            float val = Mathf.Clamp(samples[i], -1f, 1f);
            intData[i] = (short)(val * rescaleFactor);
            byte[] byteArr = BitConverter.GetBytes(intData[i]);
            byteArr.CopyTo(bytesData, i * 2);
        }

        // WAV Header
        int headerSize = 44;
        byte[] wav = new byte[bytesData.Length + headerSize];

        // RIFF header
        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BitConverter.GetBytes(wav.Length - 8).CopyTo(wav, 4);
        Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        
        // fmt chunk
        Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BitConverter.GetBytes(16).CopyTo(wav, 16);
        BitConverter.GetBytes((short)1).CopyTo(wav, 20);
        BitConverter.GetBytes((short)clip.channels).CopyTo(wav, 22);
        BitConverter.GetBytes(clip.frequency).CopyTo(wav, 24);
        BitConverter.GetBytes(clip.frequency * clip.channels * 2).CopyTo(wav, 28);
        BitConverter.GetBytes((short)(clip.channels * 2)).CopyTo(wav, 32);
        BitConverter.GetBytes((short)16).CopyTo(wav, 34);
        
        // data chunk
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BitConverter.GetBytes(bytesData.Length).CopyTo(wav, 40);

        bytesData.CopyTo(wav, headerSize);

        return wav;
    }
}