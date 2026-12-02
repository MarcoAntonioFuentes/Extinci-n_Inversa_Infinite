using UnityEngine;

namespace ExtincionInversa.Core
{
    /// <summary>
    /// SCRIPT TEMPORAL DE PRUEBA — se eliminará cuando se importen los clips de audio reales del proyecto.
    /// Genera dos AudioClip sintéticos (tonos) para probar el crossfade de AudioManager.
    /// </summary>
    public static class DEBUG_ToneGenerator
    {
        public static AudioClip GenerateTone(float frequency, float duration, int sampleRate = 44100)
        {
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            AudioClip clip = AudioClip.Create("DEBUG_Tone", sampleCount, 1, sampleRate, false);

            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * 0.3f;
            }

            clip.SetData(samples, 0);
            return clip;
        }
    }
}