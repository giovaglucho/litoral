using UnityEngine;

namespace Litoral.Client.Robo
{
    /// <summary>Sonidos de prueba generados por código (sin archivos de audio de terceros).</summary>
    public static class ProceduralSounds
    {
        private const int Rate = 44100;

        /// <summary>Timbre de alarma: dos tonos que se alternan, en bucle de 1 s.</summary>
        public static AudioClip Alarm()
        {
            var data = new float[Rate];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float freq = (int)(t * 8f) % 2 == 0 ? 1250f : 950f;
                data[i] = 0.25f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * Envelope(t * 8f % 1f);
            }
            return Make("Alarma", data);
        }

        /// <summary>Sirena de patrullero: sube y baja, en bucle de 2 s.</summary>
        public static AudioClip Siren()
        {
            var data = new float[Rate * 2];
            double phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float sweep = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t);
                float freq = Mathf.Lerp(650f, 1350f, sweep);
                phase += 2.0 * Mathf.PI * freq / Rate;
                float s = Mathf.Sin((float)phase);
                data[i] = 0.3f * (s + 0.3f * Mathf.Sin((float)phase * 2f));
            }
            return Make("Sirena", data);
        }

        /// <summary>Clic corto (acción completada).</summary>
        public static AudioClip Click()
        {
            var data = new float[Rate / 10];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                data[i] = 0.35f * Mathf.Sin(2f * Mathf.PI * 700f * t) * Mathf.Exp(-t * 40f);
            }
            return Make("Clic", data);
        }

        /// <summary>Golpe con vidrio o chapa: ruido que cae rápido, con un tintineo agudo.</summary>
        public static AudioClip Crash()
        {
            var data = new float[Rate * 7 / 10];
            var random = new System.Random(5);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                float ring = Mathf.Sin(2f * Mathf.PI * 3100f * t) * Mathf.Sin(2f * Mathf.PI * 13f * t);
                data[i] = 0.45f * noise * Mathf.Exp(-t * 9f) + 0.12f * ring * Mathf.Exp(-t * 4f);
            }
            return Make("Golpe", data);
        }

        private static float Envelope(float x) => Mathf.Clamp01(x * 30f) * Mathf.Clamp01((1f - x) * 30f);

        private static AudioClip Make(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}