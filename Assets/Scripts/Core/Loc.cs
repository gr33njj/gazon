using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Русский и английский. Ключ перевода — сам русский текст: логика и сохранения живут на русском,
    /// перевод подставляется в момент показа (UiKit.Label, EmojiText.Split, Hud), поэтому язык можно
    /// менять в любой момент. Строки со значениями пишутся через F("… {0}", x), а не $"…".
    /// Переводы: Tools/ai_suite/translations_en.py → таблица translations → Resources/LocalizationEn.json.
    /// </summary>
    public static class Loc
    {
        [Serializable]
        private struct Entry
        {
            public string ru;
            public string en;
        }

        [Serializable]
        private class EntryFile
        {
            public Entry[] entries;
        }

        private const string Key = "gazon.language";
        private static Dictionary<string, string> table;
        private static bool loaded, english;

        public static event Action Changed;

        /// <summary>До первого выбора — по языку системы (в WebGL — браузера).</summary>
        public static bool English
        {
            get
            {
                if (loaded) return english;
                loaded = true;
                bool russianSystem = Application.systemLanguage == SystemLanguage.Russian
                    || Application.systemLanguage == SystemLanguage.Belarusian;
                english = PlayerPrefs.GetInt(Key, russianSystem ? 0 : 1) == 1;
                return english;
            }
            set
            {
                loaded = true;
                english = value;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Перевод строки; если его нет (или язык русский) — она сама.</summary>
        public static string T(string ru)
        {
            if (!English || string.IsNullOrEmpty(ru)) return ru;
            return Table.TryGetValue(ru, out var en) ? en : ru;
        }

        /// <summary>string.Format по переведённому шаблону; строковые аргументы тоже переводятся.</summary>
        public static string F(string ru, params object[] args)
        {
            for (int i = 0; i < args.Length; i++)
                if (args[i] is string s) args[i] = T(s);
            return string.Format(T(ru), args);
        }

        /// <summary>Рейтинг: 4,5 по-русски, 4.5 по-английски — независимо от языка системы.</summary>
        public static string Rating(float value)
        {
            string text = value.ToString("0.0", CultureInfo.InvariantCulture);
            return English ? text : text.Replace('.', ',');
        }

        /// <summary>Метка ячейки: А1/Б1/В1 по-русски, A1/B1/C1 по-английски (как на английских ценниках).</summary>
        public static string Cell(string label)
        {
            if (!English) return label;
            int rack = "АБВГДЕ".IndexOf(label[0]);
            return rack < 0 ? label : "ABCDEF"[rack] + label.Substring(1);
        }

        private static Dictionary<string, string> Table
        {
            get
            {
                if (table != null) return table;
                table = new Dictionary<string, string>();
                var json = Resources.Load<TextAsset>("LocalizationEn");
                if (json == null)
                {
                    Debug.LogError("LocalizationEn.json не найден в Resources — запусти Tools/ai_suite/export_content.py");
                    return table;
                }
                foreach (var entry in JsonUtility.FromJson<EntryFile>(json.text).entries) table[entry.ru] = entry.en;
                return table;
            }
        }
    }
}
