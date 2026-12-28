using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Gazon.Core
{
    public enum Sound
    {
        Click, PickUp, Place, Cash, Fine, Good, Warn, Angry, Bell, Step, Jump, Land, Truck, Swipe, QteStart, ShiftEnd, Beam,
        DoorOpen, DoorClose, GateOpen, GateClose, Slip, Splat, Dizzy
    }

    /// <summary>
    /// Звуки — обычные файлы в Assets/Resources/Sounds, имя файла = имя из enum Sound: заменил файл — заменился звук.
    /// Step_1, Step_2, … — варианты, играет случайный. Громкость каждого — в volume.txt там же. Подробно: Docs/Sounds.md.
    /// </summary>
    public static class Sfx
    {
        private const string Folder = "Sounds";

        private class Entry
        {
            public readonly List<AudioClip> Clips = new List<AudioClip>();
            public float Volume = 1f;
            public int Last = -1;
        }

        private static Dictionary<Sound, Entry> entries;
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
                entries = Load();
            }
            var entry = entries[sound];
            int count = entry.Clips.Count;
            if (count == 0) return;
            // Один и тот же вариант два раза подряд не играем: шаги иначе звучат как пулемёт.
            int next = entry.Last < 0 || count == 1 ? UnityEngine.Random.Range(0, count)
                : (entry.Last + UnityEngine.Random.Range(1, count)) % count;
            entry.Last = next;
            source.PlayOneShot(entry.Clips[next], volume * entry.Volume);
        }

        private static Dictionary<Sound, Entry> Load()
        {
            var result = new Dictionary<Sound, Entry>();
            foreach (Sound sound in Enum.GetValues(typeof(Sound))) result[sound] = new Entry();

            foreach (var clip in Resources.LoadAll<AudioClip>(Folder))
                if (TryParse(clip.name.Split('_')[0], out var sound)) result[sound].Clips.Add(clip);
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
