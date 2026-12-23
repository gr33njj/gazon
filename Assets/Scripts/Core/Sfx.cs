using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gazon.Core
{
    public enum Sound { Click, PickUp, Place, Cash, Fine, Good, Warn, Angry, Bell, Step, Truck, Swipe, QteStart, ShiftEnd, Beam }

    /// <summary>
    /// Все звуки синтезируются кодом при первом обращении — в проекте нет ни одного аудиофайла,
    /// а так ничего не нужно импортировать и лицензировать. Захочется живых звуков —
    /// достаточно подменить Build() на Resources.Load.
    /// </summary>
    public static class Sfx
    {
        private const int Rate = 22050;
        private static readonly Dictionary<Sound, AudioClip> Clips = new Dictionary<Sound, AudioClip>();
        private static AudioSource source;

        public static void Play(Sound sound, float volume = 1f)
        {
            if (source == null)
            {
                var go = new GameObject("Sfx");
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                GameSettings.ApplyVolume();
            }
            if (!Clips.TryGetValue(sound, out var clip) || clip == null)
                Clips[sound] = clip = Build(sound);
            source.PlayOneShot(clip, volume);
        }

        private static AudioClip Build(Sound sound)
        {
            switch (sound)
            {
                case Sound.Click: return Notes(sound, 0.05f, 0.25f, Square, 900f);
                case Sound.PickUp: return Notes(sound, 0.07f, 0.3f, Triangle, 330f, 495f);
                case Sound.Place: return Noise(sound, 0.13f, 0.5f, 0.12f);
                case Sound.Cash: return Notes(sound, 0.08f, 0.35f, Triangle, 988f, 1319f, 1976f);
                case Sound.Fine: return Notes(sound, 0.13f, 0.3f, Square, 220f, 165f);
                case Sound.Good: return Notes(sound, 0.08f, 0.3f, Triangle, 523f, 659f, 784f);
                case Sound.Warn: return Notes(sound, 0.1f, 0.25f, Triangle, 440f, 440f);
                case Sound.Angry: return Notes(sound, 0.11f, 0.35f, Saw, 196f, 185f, 130f);
                case Sound.Bell: return Notes(sound, 0.22f, 0.25f, Sine, 1175f, 880f);
                case Sound.Step: return Noise(sound, 0.06f, 0.16f, 0.06f);
                case Sound.Truck: return Notes(sound, 0.28f, 0.2f, Square, 1000f, 0f, 1000f, 0f, 1000f);
                case Sound.Swipe: return Noise(sound, 0.12f, 0.2f, 0.5f);
                case Sound.Beam: return Notes(sound, 0.045f, 0.35f, Saw, 1760f, 1320f, 990f, 1480f, 740f, 520f);
                case Sound.QteStart: return Notes(sound, 0.05f, 0.35f, Square, 880f, 1175f);
                default: return Notes(sound, 0.2f, 0.35f, Triangle, 784f, 659f, 523f, 392f);
            }
        }

        private static float Sine(float phase) => Mathf.Sin(phase * 2f * Mathf.PI);
        private static float Square(float phase) => phase < 0.5f ? 0.6f : -0.6f;
        private static float Saw(float phase) => phase * 2f - 1f;
        private static float Triangle(float phase) => 1f - 4f * Mathf.Abs(phase - 0.5f);

        /// <summary>Последовательность нот одинаковой длины, у каждой быстрая атака и затухание. 0 Гц = пауза.</summary>
        private static AudioClip Notes(Sound name, float noteSeconds, float volume, Func<float, float> wave, params float[] hz)
        {
            int perNote = (int)(noteSeconds * Rate);
            var data = new float[perNote * hz.Length];
            for (int n = 0; n < hz.Length; n++)
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / perNote;
                    float envelope = Mathf.Min(1f, i / 60f) * (1f - t) * (1f - t);
                    data[n * perNote + i] = hz[n] <= 0f ? 0f : wave(i * hz[n] / Rate % 1f) * envelope * volume;
                }
            return ToClip(name, data);
        }

        /// <summary>Шум через однополюсный фильтр: меньше cutoff — глуше (шаг, коробка на полку).</summary>
        private static AudioClip Noise(Sound name, float seconds, float volume, float cutoff)
        {
            var random = new System.Random(7);
            var data = new float[(int)(seconds * Rate)];
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / data.Length;
                low += ((float)random.NextDouble() * 2f - 1f - low) * cutoff;
                data[i] = low / Mathf.Sqrt(cutoff) * (1f - t) * (1f - t) * volume;
            }
            return ToClip(name, data);
        }

        private static AudioClip ToClip(Sound name, float[] data)
        {
            var clip = AudioClip.Create(name.ToString(), data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
