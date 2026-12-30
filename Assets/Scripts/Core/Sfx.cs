using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Gazon.Core
{
    public enum Sound
    {
        Click, PickUp, Place, Cash, Fine, Good, Warn, Angry, Bell, Step, Jump, Land, Truck, Swipe, QteStart, ShiftEnd, Beam,
        DoorOpen, DoorClose, GateOpen, GateClose, Slip, Splat, Dizzy, FallVoice
    }

    /// <summary>
    /// Звуки — обычные файлы в Assets/Resources/Sounds, имя файла = имя из enum Sound: заменил файл — заменился звук.
    /// FallVoice_en — запись для английской версии. Step_1, Step_2, … — варианты, играет случайный. Громкость каждого — в volume.txt там же. Подробно: Docs/Sounds.md.
    /// </summary>
    public static class Sfx
    {
        private const string Folder = "Sounds";

        private class Entry
        {
            public readonly List<AudioClip> Clips = new List<AudioClip>();
            public readonly List<AudioClip> English = new List<AudioClip>(); // только у голосов
            public float Volume = 1f;
            public int Last = -1;
        }

        private static Dictionary<Sound, Entry> entries;
        private static AudioSource source;
        private static float speaksUntil;

        public static void Play(Sound sound, float volume = 1f)
        {
            var entry = Find(sound);
            Play(entry, entry.Clips, volume);
        }

        /// <summary>Есть ли запись голоса на языке игры.</summary>
        public static bool HasVoice(Sound voice) => Voices(Find(voice)).Count > 0;

        /// <summary>Голос на языке игры. Пока прошлый говорит, новый молчит: хором ничего не разобрать.</summary>
        public static void Speak(Sound voice)
        {
            var entry = Find(voice);
            if (Voices(entry).Count == 0 || Time.unscaledTime < speaksUntil) return;
            speaksUntil = Time.unscaledTime + Play(entry, Voices(entry), 1f).length;
        }

        private static List<AudioClip> Voices(Entry entry) => Loc.English ? entry.English : entry.Clips;

        private static Entry Find(Sound sound)
        {
            if (source == null)
            {
                speaksUntil = 0f;
                var go = new GameObject("Sfx");
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                GameSettings.ApplyVolume();
                entries = Load();
            }
            return entries[sound];
        }

        private static AudioClip Play(Entry entry, List<AudioClip> clips, float volume)
        {
            int count = clips.Count;
            if (count == 0) return null;
            // Один и тот же вариант два раза подряд не играем: шаги иначе звучат как пулемёт.
            int next = entry.Last < 0 || entry.Last >= count || count == 1 ? UnityEngine.Random.Range(0, count)
                : (entry.Last + UnityEngine.Random.Range(1, count)) % count;
            entry.Last = next;
            source.PlayOneShot(clips[next], volume * entry.Volume);
            return clips[next];
        }

        private static Dictionary<Sound, Entry> Load()
        {
            var result = new Dictionary<Sound, Entry>();
            foreach (Sound sound in Enum.GetValues(typeof(Sound))) result[sound] = new Entry();

            foreach (var clip in Resources.LoadAll<AudioClip>(Folder))
                if (TryParse(clip.name.Split('_')[0], out var sound)) (clip.name.Contains("_en") ? result[sound].English : result[sound].Clips).Add(clip);
                else Debug.LogWarning($"Звук '{clip.name}': такого имени игра не знает, список — Docs/Sounds.md.");
            foreach (var pair in result)
                if (pair.Value.Clips.Count == 0) Debug.LogWarning($"Нет звука Resources/{Folder}/{pair.Key} — в игре будет тишина.");

            var volumes = Resources.Load<TextAsset>(Folder + "/volume");
            if (volumes == null) return result;
            foreach (string line in volumes.text.Split('\n'))
            {
                var parts = line.Split('#')[0].Split('=');
                if (parts.Length == 2 && TryParse(parts[0].Trim(), out var sound) && float.TryParse(parts[1].Trim().Replace(',', '.'),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out float volume))
                    result[sound].Volume = volume;
            }
            return result;
        }

        private static bool TryParse(string name, out Sound sound) => Enum.TryParse(name, true, out sound) && Enum.IsDefined(typeof(Sound), sound);
    }
}
