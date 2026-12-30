using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gazon.Core
{
    [Serializable]
    public struct CustomerArchetypeData
    {
        public string name;
        public float spawnWeight;
        public float basePatience;
    }

    [Serializable]
    public struct DialogueLineData
    {
        public string category;
        public string archetype; // "" = общая реплика, не привязана к архетипу
        public string text;
    }

    [Serializable]
    public struct ShopUpgradeData
    {
        public string key;
        public string name;
        public string description;
        public int price;
    }

    [Serializable]
    public struct FineData
    {
        public string reason;
        public int amount;
        public bool isAbsurd;
    }

    [Serializable]
    public struct MemeData
    {
        public string emoji;
        public string text;
    }

    [Serializable]
    public struct BabkaItemData
    {
        public string name;
        public string hint;
    }

    [Serializable]
    public struct RankData
    {
        public string title;
        public int minDayEarned;
        public bool isPurpleVariant;
    }

    [Serializable]
    public struct CameraFrameData
    {
        public string time;
        public string text;
        public bool isCorrect;
    }

    [Serializable]
    public struct ConsumableData
    {
        public string key;
        public string name;
        public string description;
        public int price;
        public float seconds;
    }

    [Serializable]
    public struct HomeActivityData
    {
        public string key;
        public string name;
        public string description;
        public string morning;
        public float speedMultiplier;
        public float patienceMultiplier;
        public float dopamineSeconds;
        public float shiftDeltaSeconds;
    }

    /// <summary>За кого играем. Что значит каждое число — Database/schema.sql, таблица characters.</summary>
    [Serializable]
    public struct CharacterData
    {
        public string key;
        public string name;
        public string title;
        public string story;
        public string skill;
        public string plus;
        public string minus;
        public string quote;
        public string goal;
        public string ending;
        public int liftPresses;
        public float heavySpeed;
        public float dockSeconds;
        public float smileSeconds;
        public float counterPatience;
        public int eyeOptions;
        public bool unpacks;
        public float stealRisk;
        public float depositShare;
        public int camerasCrossed;
        public int nightReward;
        public float courierChance;
        public float mistakeMultiplier;
    }

    [Serializable]
    public struct ScannerData
    {
        public string key;
        public string name;
        public string description;
        public string sound;
        public int price;
        public float returnSeconds;
        public float qteSeconds;
        public float patienceMultiplier;
        public bool forgivesDent;
        public bool beam;
    }

    [Serializable]
    public struct PremisesData
    {
        public string key;
        public string name;
        public string description;
        public string morning;
        public int price;
        public int puddles;
        public float patienceMultiplier;
        public float payMultiplier;
        public int cells;
        public int windows;
    }

    [Serializable]
    public struct EventData
    {
        public string key;
        public string kind;
        public int day;
        public int fromMoney;
        public string title;
        public string text;
        public float speedMultiplier;
        public float patienceMultiplier;
        public float spawnMultiplier;
        public float payMultiplier;
        public float fineMultiplier;
        public float boxesMultiplier;
        public int goal;
        public int reward;
    }

    [Serializable]
    public struct BanterData
    {
        public string dialog;
        public string speaker; // CharacterData.key
        public string text;
    }

    [Serializable]
    public struct EventOptionData
    {
        public string eventKey;
        public string key;
        public string label;
        public string result;
        public int money;
        public float rating;
        public int cases;
        public int heat;
        public int seconds;
    }

    [Serializable]
    public struct GarageDealData
    {
        public string key;
        public string name;
        public string description;
        public int price;
    }

    [Serializable]
    public struct PhoneAppData
    {
        public string key;
        public float dopamineChance;
        public int dopamineSeconds;
    }

    [Serializable]
    public struct VacancyData
    {
        public string emoji;
        public string title;
        public string company;
        public string salary;
        public string rejection;
    }

    [Serializable]
    public struct PersonalFeedData
    {
        public string characterKey;
        public string app;
        public string emoji;
        public string text;
    }

    [Serializable]
    public struct RejectionData
    {
        public string text;
    }

    [Serializable]
    internal class GameContentFile
    {
        public CustomerArchetypeData[] customerArchetypes;
        public DialogueLineData[] dialogueLines;
        public ShopUpgradeData[] shopUpgrades;
        public FineData[] fines;
        public MemeData[] memes;
        public PhoneAppData[] phoneApps;
        public VacancyData[] vacancies;
        public PersonalFeedData[] personalFeed;
        public RejectionData[] rejections;
        public BabkaItemData[] babkaItems;
        public RankData[] ranks;
        public CameraFrameData[] cameraFrames;
        public ConsumableData[] consumables;
        public HomeActivityData[] homeActivities;
        public CharacterData[] characters;
        public ScannerData[] scanners;
        public PremisesData[] premises;
        public EventData[] events;
        public EventOptionData[] eventOptions;
        public GarageDealData[] garageDeals;
        public BanterData[] banter;
    }

    /// <summary>
    /// Загружает Assets/Resources/GameContent.json (экспорт из Database/project.sqlite —
    /// см. Tools/ai_suite/export_content.py и AI/Rules.md, "SQLite прежде всего").
    /// Контент не хардкодится в C# — только читается отсюда.
    /// </summary>
    public static class ContentDatabase
    {
        private static GameContentFile data;

        private static void EnsureLoaded()
        {
            if (data != null) return;

            var json = Resources.Load<TextAsset>("GameContent");
            if (json == null)
            {
                Debug.LogError("GameContent.json не найден в Resources — запусти Tools/ai_suite/export_content.py");
                data = new GameContentFile
                {
                    customerArchetypes = Array.Empty<CustomerArchetypeData>(),
                    dialogueLines = Array.Empty<DialogueLineData>(),
                    shopUpgrades = Array.Empty<ShopUpgradeData>(),
                    fines = Array.Empty<FineData>(),
                    memes = Array.Empty<MemeData>(),
                    phoneApps = Array.Empty<PhoneAppData>(),
                    vacancies = Array.Empty<VacancyData>(),
                    personalFeed = Array.Empty<PersonalFeedData>(),
                    rejections = Array.Empty<RejectionData>(),
                    babkaItems = Array.Empty<BabkaItemData>(),
                    ranks = Array.Empty<RankData>(),
                    cameraFrames = Array.Empty<CameraFrameData>(),
                    consumables = Array.Empty<ConsumableData>(),
                    homeActivities = Array.Empty<HomeActivityData>(),
                    characters = Array.Empty<CharacterData>(),
                    scanners = Array.Empty<ScannerData>(),
                    premises = Array.Empty<PremisesData>(),
                    events = Array.Empty<EventData>(),
                    eventOptions = Array.Empty<EventOptionData>(),
                    garageDeals = Array.Empty<GarageDealData>(),
                    banter = Array.Empty<BanterData>(),
                };
                return;
            }

            data = JsonUtility.FromJson<GameContentFile>(json.text);
        }

        public static IReadOnlyList<CustomerArchetypeData> CustomerArchetypes
        {
            get { EnsureLoaded(); return data.customerArchetypes; }
        }

        public static IReadOnlyList<ShopUpgradeData> ShopUpgrades
        {
            get { EnsureLoaded(); return data.shopUpgrades; }
        }

        public static IReadOnlyList<ConsumableData> Consumables
        {
            get { EnsureLoaded(); return data.consumables; }
        }

        public static IReadOnlyList<HomeActivityData> HomeActivities
        {
            get { EnsureLoaded(); return data.homeActivities; }
        }

        /// <summary>Неизвестный или пустой ключ (первый день, старое сохранение) — вечер без последствий.</summary>
        public static HomeActivityData GetHomeActivity(string key)
        {
            EnsureLoaded();
            foreach (var a in data.homeActivities)
                if (a.key == key) return a;
            return new HomeActivityData { key = "", morning = "", speedMultiplier = 1f, patienceMultiplier = 1f };
        }

        public static IReadOnlyList<CharacterData> Characters
        {
            get { EnsureLoaded(); return data.characters; }
        }

        public static IReadOnlyList<ScannerData> Scanners
        {
            get { EnsureLoaded(); return data.scanners; }
        }

        public static IReadOnlyList<PremisesData> Premises
        {
            get { EnsureLoaded(); return data.premises; }
        }

        public static IReadOnlyList<EventData> Events
        {
            get { EnsureLoaded(); return data.events; }
        }

        /// <summary>Перепалки напарников; реплики одного диалога идут подряд.</summary>
        public static IReadOnlyList<BanterData> Banter
        {
            get { EnsureLoaded(); return data.banter; }
        }

        public static IReadOnlyList<GarageDealData> GarageDeals
        {
            get { EnsureLoaded(); return data.garageDeals; }
        }

        /// <summary>Нет такого события (или его убрали из базы) — пустое: обычная смена.</summary>
        public static EventData GetEvent(string key)
        {
            EnsureLoaded();
            foreach (var e in data.events)
                if (e.key == key) return e;
            return new EventData
            {
                key = "", kind = "", title = "", text = "", speedMultiplier = 1f, patienceMultiplier = 1f,
                spawnMultiplier = 1f, payMultiplier = 1f, fineMultiplier = 1f, boxesMultiplier = 1f
            };
        }

        public static List<EventOptionData> GetEventOptions(string eventKey)
        {
            EnsureLoaded();
            var options = new List<EventOptionData>();
            foreach (var option in data.eventOptions)
                if (option.eventKey == eventKey) options.Add(option);
            return options;
        }

        public static PremisesData GetPremises(int level)
        {
            EnsureLoaded();
            if (data.premises.Length > 0) return data.premises[Mathf.Clamp(level, 0, data.premises.Length - 1)];
            return new PremisesData { name = "", description = "", morning = "", puddles = 4, patienceMultiplier = 1f, payMultiplier = 1f, cells = 24, windows = 2 };
        }

        /// <summary>Неизвестный или пустой ключ (старое сохранение) — первый в списке, Лёха.</summary>
        public static CharacterData GetCharacter(string key)
        {
            EnsureLoaded();
            foreach (var c in data.characters)
                if (c.key == key) return c;
            if (data.characters.Length > 0) return data.characters[0];
            return new CharacterData
            {
                key = "", name = "", goal = "", ending = "", liftPresses = 10, heavySpeed = 0.75f, dockSeconds = 60f,
                smileSeconds = 10f, counterPatience = 1f, eyeOptions = 3, stealRisk = 1f, nightReward = 50,
                courierChance = 0.55f, mistakeMultiplier = 1f
            };
        }

        public static ScannerData GetScanner(int level)
        {
            EnsureLoaded();
            if (data.scanners.Length > 0) return data.scanners[Mathf.Clamp(level, 0, data.scanners.Length - 1)];
            return new ScannerData { name = "", sound = "", returnSeconds = 1.3f, qteSeconds = 1.15f, patienceMultiplier = 1f };
        }

        public static ShopUpgradeData GetUpgrade(string key)
        {
            EnsureLoaded();
            foreach (var u in data.shopUpgrades)
                if (u.key == key) return u;
            return default;
        }

        public static string RandomDialogueLine(string category, string archetype = null)
        {
            EnsureLoaded();
            var matches = new List<string>();
            foreach (var line in data.dialogueLines)
            {
                if (line.category != category) continue;
                // archetype == "" в данных значит "общая" — подходит под любой запрошенный архетип.
                if (!string.IsNullOrEmpty(line.archetype) && line.archetype != archetype) continue;
                matches.Add(line.text);
            }
            if (matches.Count == 0) return string.Empty;
            if (matches.Count > 1 && lastLines.TryGetValue(category, out string last)) matches.Remove(last);
            return lastLines[category] = matches[UnityEngine.Random.Range(0, matches.Count)];
        }

        // Одна и та же шутка два раза подряд — уже не шутка.
        private static readonly Dictionary<string, string> lastLines = new Dictionary<string, string>();

        public static FineData RandomFine(bool onlyAbsurd)
        {
            EnsureLoaded();
            var matches = onlyAbsurd ? data.fines.Where(f => f.isAbsurd).ToList() : data.fines.ToList();
            if (matches.Count == 0) return default;
            return matches[UnityEngine.Random.Range(0, matches.Count)];
        }

        public static MemeData RandomMeme()
        {
            EnsureLoaded();
            if (data.memes.Length == 0) return default;
            return data.memes[UnityEngine.Random.Range(0, data.memes.Length)];
        }

        /// <summary>Нет такого приложения — без дофамина.</summary>
        public static PhoneAppData GetPhoneApp(string key)
        {
            EnsureLoaded();
            return Array.Find(data.phoneApps, a => a.key == key);
        }

        public static IReadOnlyList<VacancyData> Vacancies
        {
            get { EnsureLoaded(); return data.vacancies; }
        }

        /// <summary>Что в личном телефоне персонажа.</summary>
        public static List<PersonalFeedData> PersonalFeed(string characterKey)
        {
            EnsureLoaded();
            return data.personalFeed.Where(f => f.characterKey == characterKey).ToList();
        }

        public static IReadOnlyList<RejectionData> Rejections
        {
            get { EnsureLoaded(); return data.rejections; }
        }

        public static BabkaItemData RandomBabkaItem(BabkaItemData? exclude = null)
        {
            EnsureLoaded();
            var pool = data.babkaItems.AsEnumerable();
            if (exclude.HasValue)
                pool = pool.Where(i => i.name != exclude.Value.name);
            var list = pool.ToList();
            if (list.Count == 0) list = data.babkaItems.ToList();
            return list[UnityEngine.Random.Range(0, list.Count)];
        }

        public static BabkaItemData GetBabkaItem(string name)
        {
            EnsureLoaded();
            foreach (var item in data.babkaItems)
                if (item.name == name) return item;
            return default;
        }

        /// <summary>Номер персонажа в Characters.</summary>
        public static int CharacterIndex(string key)
        {
            for (int i = 0; i < Characters.Count; i++)
                if (Characters[i].key == key) return i;
            return 0;
        }

        public static List<BabkaItemData> RandomBabkaItems(int count, BabkaItemData exclude)
        {
            EnsureLoaded();
            var pool = data.babkaItems.Where(i => i.name != exclude.name).ToList();
            Shuffle(pool);
            return pool.Take(count).ToList();
        }

        /// <summary>Кадры для ночной инвентаризации: улики + пустышки, перемешанные.</summary>
        public static List<CameraFrameData> RandomCameraFrames(int correct, int wrong)
        {
            EnsureLoaded();
            var pool = data.cameraFrames.ToList();
            Shuffle(pool);
            var frames = pool.Where(f => f.isCorrect).Take(correct)
                .Concat(pool.Where(f => !f.isCorrect).Take(wrong)).ToList();
            Shuffle(frames);
            return frames;
        }

        /// <summary>
        /// Некоторые пороги (сейчас только верхний, 1100) имеют два варианта звания —
        /// синий и фиолетовый (см. GDD "Итоги дня и звания"). Для таких порогов берём
        /// вариант, соответствующий текущему PURPLE-флагу; для остальных цвет неважен.
        /// </summary>
        public static string RankFor(float dayEarned, bool purple)
        {
            EnsureLoaded();
            RankData best = default;
            bool found = false;
            foreach (var r in data.ranks)
            {
                if (HasBothColorVariants(r.minDayEarned) && r.isPurpleVariant != purple) continue;
                if (dayEarned >= r.minDayEarned && (!found || r.minDayEarned > best.minDayEarned))
                {
                    best = r;
                    found = true;
                }
            }
            return found ? best.title : "Стажёр склада";
        }

        private static bool HasBothColorVariants(int threshold)
        {
            bool hasPurple = false, hasBlue = false;
            foreach (var r in data.ranks)
            {
                if (r.minDayEarned != threshold) continue;
                if (r.isPurpleVariant) hasPurple = true; else hasBlue = true;
            }
            return hasPurple && hasBlue;
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
