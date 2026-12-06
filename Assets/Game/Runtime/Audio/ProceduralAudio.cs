using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Generates the ambience loops and the elevator ding at startup, so no audio files ship.</summary>
    public static class ProceduralAudio
    {
        const int Rate = 22050;

        public static AudioClip CityStreet(float seconds = 12f)
        {
            var rng = new System.Random(11);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float brown = 0f, rumble = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2 - 1);
                brown = (brown + 0.02f * white) / 1.02f;
                rumble += (white - rumble) * 0.004f;
                float t = (float)i / Rate;
                float swell = 0.75f + 0.25f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.23f + 1f);
                data[i] = (brown * 3.2f + rumble * 6f) * swell;
            }
            AddHorn(data, 2.4f, 0.6f, 311f, 392f, 0.05f);
            AddHorn(data, 7.9f, 0.35f, 349f, 440f, 0.035f);
            AddHorn(data, 8.4f, 0.25f, 349f, 440f, 0.03f);
            return Finish("CityStreet", data);
        }

        public static AudioClip InteriorHum(float seconds = 8f)
        {
            var rng = new System.Random(5);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.01f;
                data[i] = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.03f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.012f + lp * 0.5f;
            }
            return Finish("InteriorHum", data);
        }

        public static AudioClip Wind(float seconds = 14f)
        {
            var rng = new System.Random(23);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float a = 0f, b = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float white = (float)(rng.NextDouble() * 2 - 1);
                float gust = 0.45f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.9f + Mathf.Sin(t * 0.31f) * 2f), 2f);
                float cutoff = 0.02f + 0.06f * gust;
                a += (white - a) * cutoff;
                b += (a - b) * cutoff;
                data[i] = (a - b) * 4.5f * gust;
            }
            return Finish("Wind", data);
        }

        public static AudioClip ElevatorMotor(float seconds = 6f)
        {
            var rng = new System.Random(3);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.03f;
                data[i] = Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.06f + Mathf.Sin(2f * Mathf.PI * 740f * t) * 0.006f + lp * 0.35f;
            }
            return Finish("ElevatorMotor", data);
        }

        /// <summary>Refrigerator compressor: 50 Hz hum with a buzzy harmonic and a slow wobble.</summary>
        public static AudioClip FridgeHum(float seconds = 8f)
        {
            var rng = new System.Random(7);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.02f;
                float wobble = 1f + 0.15f * Mathf.Sin(t * 1.3f);
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 100f * t)) * 0.008f;
                data[i] = (Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.05f + Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.015f + buzz) * wobble + lp * 0.35f;
            }
            return Finish("FridgeHum", data);
        }

        /// <summary>Indistinct voices (band-limited noise in syllable bursts) with the odd cup clink.</summary>
        public static AudioClip CafeChatter(float seconds = 8f)
        {
            var rng = new System.Random(19);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            const int voices = 5;
            var a = new float[voices];
            var b = new float[voices];
            var rate = new float[voices];
            var phase = new float[voices];
            for (int v = 0; v < voices; v++) { rate[v] = 3f + (float)rng.NextDouble() * 3f; phase[v] = (float)rng.NextDouble() * 10f; }
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, sum = 0f;
                for (int v = 0; v < voices; v++)
                {
                    float white = (float)(rng.NextDouble() * 2 - 1);
                    float cut = 0.08f + 0.02f * v;
                    a[v] += (white - a[v]) * cut;
                    b[v] += (a[v] - b[v]) * cut * 0.5f;
                    float syllable = Mathf.Max(0f, Mathf.Sin(t * rate[v] * Mathf.PI + phase[v]));
                    float phrase = Mathf.Clamp01(Mathf.Sin(t * 0.6f + phase[v] * 0.7f) * 2f + 0.3f);
                    sum += (a[v] - b[v]) * syllable * phrase;
                }
                data[i] = sum * 1.2f;
            }
            foreach (float at in new[] { 1.3f, 3.9f, 4.1f, 6.6f })
            {
                int s = (int)(at * Rate);
                for (int i = 0; i < Rate / 4 && s + i < n; i++)
                {
                    float t = (float)i / Rate;
                    data[s + i] += Mathf.Exp(-t * 30f) * (Mathf.Sin(2f * Mathf.PI * 2600f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 4100f * t)) * 0.06f;
                }
            }
            return Finish("CafeChatter", data);
        }

        /// <summary>A big marble hall: a low murmur of many distant voices, soft room tone and the odd far-off heel click with a tail.</summary>
        public static AudioClip LobbyMurmur(float seconds = 10f)
        {
            var rng = new System.Random(31);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            const int voices = 9;
            var a = new float[voices];
            var b = new float[voices];
            var rate = new float[voices];
            var phase = new float[voices];
            for (int v = 0; v < voices; v++)
            {
                rate[v] = 2f + (float)rng.NextDouble() * 2.5f;
                phase[v] = (float)rng.NextDouble() * 20f;
            }
            float room = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, sum = 0f;
                for (int v = 0; v < voices; v++)
                {
                    float white = (float)(rng.NextDouble() * 2 - 1), cut = 0.035f + 0.008f * v;
                    a[v] += (white - a[v]) * cut;
                    b[v] += (a[v] - b[v]) * cut * 0.5f;
                    float syllable = Mathf.Max(0f, Mathf.Sin(t * rate[v] * Mathf.PI + phase[v]));
                    float phrase = Mathf.Clamp01(Mathf.Sin(t * 0.35f + phase[v]) * 1.5f + 0.4f);
                    sum += (a[v] - b[v]) * syllable * phrase;
                }
                room += ((float)(rng.NextDouble() * 2 - 1) - room) * 0.004f;
                data[i] = sum * 0.8f + room * 0.6f;
            }
            foreach (float at in new[] { 0.7f, 1.25f, 3.4f, 3.95f, 6.2f, 8.1f })
            {
                int start = (int)(at * Rate);
                for (int i = 0; i < Rate && start + i < n; i++)
                {
                    float t = (float)i / Rate;
                    float click = Mathf.Exp(-t * 90f) + 0.35f * Mathf.Exp(-t * 6f) * Mathf.Exp(-Mathf.Repeat(t, 0.11f) * 40f);
                    data[start + i] += click * (float)(rng.NextDouble() * 2 - 1) * 0.08f;
                }
            }
            return Finish("LobbyMurmur", data);
        }

        /// <summary>Slow four-chord loop: soft bass, electric-piano chords and a muffled kick.</summary>
        public static AudioClip BarMusic(float seconds = 8f)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float[][] chords = { new[] { 220f, 261.6f, 329.6f }, new[] { 174.6f, 220f, 261.6f }, new[] { 196f, 246.9f, 293.7f }, new[] { 164.8f, 207.7f, 246.9f } };
            float bar = seconds / chords.Length, beat = bar / 4f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                int c = Mathf.Min(chords.Length - 1, (int)(t / bar));
                float inBar = t - c * bar, inBeat = t % beat;
                float chordEnv = Mathf.Exp(-inBar * 1.2f) * 0.8f + 0.2f;
                float s = 0f;
                foreach (float f in chords[c]) s += Mathf.Sin(2f * Mathf.PI * f * t) * 0.05f * chordEnv;
                s += Mathf.Sin(2f * Mathf.PI * chords[c][0] * 0.5f * t) * 0.09f * Mathf.Exp(-inBeat * 3f);
                s += Mathf.Sin(2f * Mathf.PI * (55f + 60f * Mathf.Exp(-inBeat * 40f)) * inBeat) * 0.12f * Mathf.Exp(-inBeat * 12f);
                data[i] = s;
            }
            return Finish("BarMusic", data);
        }

        public static AudioClip Ding()
        {
            int n = (int)(1.6f * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t * 400f);
                data[i] = env * (Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2093f * t) * 0.15f + Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.12f);
            }
            var clip = AudioClip.Create("Ding", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void AddHorn(float[] data, float start, float length, float f1, float f2, float gain)
        {
            int s = (int)(start * Rate);
            int n = (int)(length * Rate);
            for (int i = 0; i < n && s + i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((length - t) * 20f);
                float saw1 = 2f * (t * f1 % 1f) - 1f;
                float saw2 = 2f * (t * f2 % 1f) - 1f;
                data[s + i] += (saw1 + saw2) * gain * env;
            }
        }

        /// <summary>Crossfades the tail into the head so the clip loops seamlessly, then normalizes.</summary>
        static AudioClip Finish(string name, float[] data)
        {
            int fade = Rate / 2;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                data[i] = data[i] * w + data[data.Length - fade + i] * (1f - w);
            }
            int length = data.Length - fade;
            float peak = 0.0001f;
            for (int i = 0; i < length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float scale = 0.8f / peak;
            var trimmed = new float[length];
            for (int i = 0; i < length; i++) trimmed[i] = data[i] * scale;

            var clip = AudioClip.Create(name, length, 1, Rate, false);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
