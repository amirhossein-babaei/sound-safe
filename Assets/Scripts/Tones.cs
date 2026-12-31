// Sound Safe - تیم همدل
// همهٔ صداها با کد ساخته می‌شن؛ هیچ فایل صوتی لازم نیست.
using UnityEngine;

namespace Hamdel.SoundSafe
{
    public static class Tones
    {
        const int Rate = 44100;

        // یه بوق ساده با پوشش نرم (که تق نزنه)
        public static AudioClip Beep(string name, float freq, float seconds, float volume = 0.5f, bool square = false)
        {
            int n = Mathf.Max(1, (int)(Rate * seconds));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Envelope(i, n);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t);
                if (square) s = s >= 0 ? 0.6f : -0.6f;
                data[i] = s * env * volume;
            }
            return Make(name, data);
        }

        // چند نت پشت سر هم (برای صدای برد و باز شدن قفل)
        public static AudioClip Melody(string name, float[] freqs, float noteSeconds, float volume = 0.45f)
        {
            int per = (int)(Rate * noteSeconds);
            var data = new float[per * freqs.Length];
            for (int k = 0; k < freqs.Length; k++)
                for (int i = 0; i < per; i++)
                {
                    float t = (float)i / Rate;
                    data[k * per + i] = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * Envelope(i, per) * volume;
                }
            return Make(name, data);
        }

        // صدای «تیک» چرخیدن قفل
        public static AudioClip Click(string name)
        {
            int n = (int)(Rate * 0.03f);
            var data = new float[n];
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
                data[i] = (float)(rnd.NextDouble() * 2 - 1) * (1f - (float)i / n) * 0.35f;
            return Make(name, data);
        }

        // بوق «گرم و سرد»: هرچی به رقم درست نزدیک‌تر، صدا زیرتر و تندتر
        // distance: 0 یعنی درسته، 9 یعنی خیلی دور
        public static AudioClip Proximity(int distance)
        {
            distance = Mathf.Clamp(distance, 0, 9);
            if (distance == 0)
                return Melody("prox0", new[] { 880f, 1320f }, 0.09f, 0.5f);
            float freq = Mathf.Lerp(900f, 220f, (distance - 1) / 8f);
            int pulses = Mathf.Clamp(5 - distance / 2, 1, 4);
            float pulse = 0.07f, gap = 0.05f;
            int per = (int)(Rate * (pulse + gap));
            int on = (int)(Rate * pulse);
            var data = new float[per * pulses];
            for (int p = 0; p < pulses; p++)
                for (int i = 0; i < on; i++)
                {
                    float t = (float)i / Rate;
                    data[p * per + i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Envelope(i, on) * 0.45f;
                }
            return Make("prox" + distance, data);
        }

        static float Envelope(int i, int n)
        {
            int edge = Mathf.Max(1, Mathf.Min(n / 5, 400));
            if (i < edge) return (float)i / edge;
            if (i > n - edge) return (float)(n - i) / edge;
            return 1f;
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
