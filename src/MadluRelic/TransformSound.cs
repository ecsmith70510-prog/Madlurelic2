using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Builds the transformation sound in code (a rising magical shimmer), so
    /// the test build needs no audio files. Pitch is changed per form.
    /// </summary>
    public static class TransformSound
    {
        private static AudioClip cached;

        public static AudioClip Create()
        {
            if (cached != null) return cached;
            const int sampleRate = 44100;
            const float seconds = 0.5f;
            int length = (int)(sampleRate * seconds);
            float[] samples = new float[length];
            System.Random random = new System.Random(7);
            float phaseA = 0f, phaseB = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = Mathf.Lerp(220f, 880f, t * t);
                phaseA += 2f * Mathf.PI * freq / sampleRate;
                phaseB += 2f * Mathf.PI * freq * 1.5f / sampleRate;
                float tone = Mathf.Sin(phaseA) * 0.5f + Mathf.Sin(phaseB) * 0.25f;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0) * 0.25f * (1f - t);
                float envelope = Mathf.Min(1f, t * 12f) * Mathf.Pow(1f - t, 1.5f);
                samples[i] = (tone + noise) * envelope * 0.6f;
            }
            cached = AudioClip.Create("MadluRelicTransform", length, 1, sampleRate, false);
            cached.SetData(samples, 0);
            return cached;
        }
    }
}
