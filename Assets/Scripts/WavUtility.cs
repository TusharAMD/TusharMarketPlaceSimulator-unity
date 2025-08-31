using UnityEngine;
using System.IO;

public static class WavUtility
{

    public static byte[] FromAudioClip(AudioClip clip)
    {
        using (MemoryStream stream = new MemoryStream())
        {
            int sampleCount = clip.samples * clip.channels;
            float[] samples = new float[sampleCount];
            clip.GetData(samples, 0);

            short[] intData = new short[samples.Length];
            byte[] bytesData = new byte[samples.Length * 2];

            int rescaleFactor = 32767; 

            for (int i = 0; i < samples.Length; i++)
            {
                intData[i] = (short)(samples[i] * rescaleFactor);
                byte[] byteArr = System.BitConverter.GetBytes(intData[i]);
                byteArr.CopyTo(bytesData, i * 2);
            }

            // Write WAV header
            int hz = clip.frequency;
            int channels = clip.channels;
            int byteRate = hz * channels * 2;

            stream.Write(System.Text.Encoding.UTF8.GetBytes("RIFF"), 0, 4);
            stream.Write(System.BitConverter.GetBytes(36 + bytesData.Length), 0, 4);
            stream.Write(System.Text.Encoding.UTF8.GetBytes("WAVE"), 0, 4);
            stream.Write(System.Text.Encoding.UTF8.GetBytes("fmt "), 0, 4);
            stream.Write(System.BitConverter.GetBytes(16), 0, 4);
            stream.Write(System.BitConverter.GetBytes((ushort)1), 0, 2);
            stream.Write(System.BitConverter.GetBytes((ushort)channels), 0, 2);
            stream.Write(System.BitConverter.GetBytes(hz), 0, 4);
            stream.Write(System.BitConverter.GetBytes(byteRate), 0, 4);
            stream.Write(System.BitConverter.GetBytes((ushort)(channels * 2)), 0, 2);
            stream.Write(System.BitConverter.GetBytes((ushort)16), 0, 2);
            stream.Write(System.Text.Encoding.UTF8.GetBytes("data"), 0, 4);
            stream.Write(System.BitConverter.GetBytes(bytesData.Length), 0, 4);
            stream.Write(bytesData, 0, bytesData.Length);

            return stream.ToArray();
        }
    }
}
