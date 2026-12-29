using System;
using System.Collections.Generic;
using Gazon.Net;
using UnityEngine;

namespace Gazon.Core
{
    [Serializable]
    public class SaveData
    {
        public int day = 1;
        public float money;
        public float rating = 5f;
        public int cases;
        public bool mat;
        public bool mic;
        public bool troika;
        public bool purple;
        public string home = ""; // чем занимался вечером перед этим днём (home_activities.key)
        public string character = ""; // characters.key
        public int scanner;           // уровень, индекс в scanners
        public int premises;          // купленная ступень помещения, индекс в premises
        public int premisesBuilt;     // уже открытая: ремонт идёт ночью
        public int gifts;             // сколько раз мама уже докладывала в чемодан
        public List<string> eventLog = new List<string>(); // что случилось и что выбрано: "dimon=give"
        public int eventDay;          // для какого дня уже выбрано событие: перезаход его не меняет
        public string eventKey = "";
        public int heat;              // палево, 0–100
        public bool favor;            // Санёк должен услугу
        public bool alibi;            // справка «Был на смене»
        public bool hotScanner;       // «почти новый» сканер из гаража
    }

    /// <summary>
    /// Одно сохранение, пишется на границе дней: выход посреди смены = переиграть этот день.
    /// PlayerPrefs, а не файл, чтобы одинаково работало в Steam-сборке и в WebGL-превью.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>У смены с напарниками своё сохранение, лежит у хоста.</summary>
        private static string Key => Coop.Active ? "gazon.save.coop" : "gazon.save";

        public static bool Exists => PlayerPrefs.HasKey(Key);

        public static void Write(SaveData data)
        {
            if (Coop.IsGuest) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static SaveData Load()
        {
            if (!Exists) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
            }
            catch (ArgumentException)
            {
                Clear(); // битое сохранение — честнее начать заново, чем падать в меню
                return null;
            }
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
