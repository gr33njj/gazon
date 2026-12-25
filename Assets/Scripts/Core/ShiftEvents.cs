using System.Collections.Generic;
using Gazon.Customers;
using Gazon.Player;
using Gazon.World;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// События смены: выбирает карточку на утро, применяет выбор и ведёт особые правила. Тексты, кнопки и простые числа —
    /// таблицы events и event_options, здесь только то, что числом не запишешь (гость, кот, урна, день грязнулек).
    /// Замысел и список на 60 дней — Design/Quests/events.md.
    /// </summary>
    public class ShiftEvents : MonoBehaviour
    {
        private const int RandomFromDay = 5;
        private const float RandomChance = 0.4f;
        private const int GuestNumber = 3;                // гость приходит третьим: первые минуты и так горячие
        private const int BaddieFirst = 2, BaddieLast = 6; // пять подряд
        private const float CatArrives = 12f;

        private readonly List<string> log = new List<string>();
        private int pickedDay;
        private string pickedKey = "";

        private int spawned;
        private Customer guest;
        private bool smiled, viral, sashaPaid;
        private float catTimer;

        /// <summary>Событие этой смены (ночью — событие ночи). Нет события — пустой ключ и множители 1.</summary>
        public EventData Current { get; private set; }
        public bool HasCard => Current.key.Length > 0;
        public float SpawnIntervalMultiplier => viral ? 0.5f : 1f;

        private void Awake() => Current = ContentDatabase.GetEvent("");

        // ---------- Сохранение ----------

        public void Load(SaveData data)
        {
            log.Clear();
            if (data.eventLog != null) log.AddRange(data.eventLog);
            pickedDay = data.eventDay;
            pickedKey = data.eventKey ?? "";
        }

        public void Store(SaveData data)
        {
            data.eventLog = new List<string>(log);
            data.eventDay = pickedDay;
            data.eventKey = pickedKey;
        }

        /// <summary>Что выбрали в этом событии; null — его ещё не было.</summary>
        public string ChoiceIn(string eventKey)
        {
            foreach (string entry in log)
                if (entry.StartsWith(eventKey + "=")) return entry.Substring(eventKey.Length + 1);
            return null;
        }

        // ---------- Утро ----------

        public void ResetForShift()
        {
            spawned = 0;
            guest = null;
            smiled = viral = sashaPaid = false;
            catTimer = CatArrives;
            Cat.Remove();
        }

        public void StartShift(int day)
        {
            if (pickedDay != day)
            {
                pickedDay = day;
                pickedKey = Pick(day);
            }
            Current = ContentDatabase.GetEvent(pickedKey);
            KeepUrn();
        }

        /// <summary>Обыск важнее всего, потом пропущенные события по дням (по одному в смену), потом случайные.</summary>
        private string Pick(int day)
        {
            var garage = GameManager.Instance.Garage;
            if (garage.RaidDue) return garage.Favor ? "raid_favor" : "raid";

            foreach (var e in ContentDatabase.Events)
                if (e.kind == "day" && e.day <= day && ChoiceIn(e.key) == null) return e.key;

            if (day < RandomFromDay || Random.value >= RandomChance) return "";
            var fresh = FreshRandom();
            if (fresh.Count == 0) // список кончился — по второму кругу
            {
                foreach (var e in ContentDatabase.Events)
                    if (e.kind == "random") log.RemoveAll(entry => entry.StartsWith(e.key + "="));
                fresh = FreshRandom();
            }
            return fresh.Count == 0 ? "" : fresh[Random.Range(0, fresh.Count)];
        }

        private List<string> FreshRandom()
        {
            var keys = new List<string>();
            foreach (var e in ContentDatabase.Events)
                if (e.kind == "random" && ChoiceIn(e.key) == null) keys.Add(e.key);
            return keys;
        }

        public void ShowNight(string key) => Current = ContentDatabase.GetEvent(key);

        // ---------- Выбор ----------

        public static bool CanChoose(EventOptionData option) =>
            option.money >= 0 || GameManager.Instance.Money + option.money >= 0f;

        public void Choose(EventOptionData option)
        {
            var gm = GameManager.Instance;
            if (gm.State != GameState.Event || option.eventKey != Current.key || !CanChoose(option)) return;

            if (Current.kind == "day" || Current.kind == "random") log.Add(Current.key + "=" + option.key);
            gm.Receive(option.money);
            if (option.rating != 0f) gm.AddRating(option.rating);
            gm.ChangeCases(option.cases);
            gm.Garage.AddHeat(option.heat);

            bool night = Current.kind == "night";
            switch (option.key)
            {
                case "share": if (night) gm.Garage.TakeShare(); break; // утренняя доля — за сегодня, честную смену она не портит
                case "silent": gm.Garage.OweFavor(); break;
                case "report": if (night) gm.Earn(gm.Character.nightReward); break;
                case "keep": KeepUrn(); break;
            }
            if (Current.kind == "raid") gm.Garage.Raid();

            if (night) gm.ShowDaySummary();
            else gm.OpenShift();
            gm.Toast(option.result);
        }

        // ---------- Смена ----------

        /// <summary>Кем должен стать следующий посетитель. false — кем получится.</summary>
        public bool TryPlan(out EventGuest who, out CustomerArchetype archetype)
        {
            spawned++;
            who = EventGuest.None;
            archetype = CustomerArchetype.Normal;
            if (Current.key == "baddie_day" && spawned >= BaddieFirst && spawned <= BaddieLast)
            {
                archetype = CustomerArchetype.Baddie;
                return true;
            }
            if (spawned != GuestNumber) return false;
            who = Current.key switch
            {
                "secret" => EventGuest.SecretShopper,
                "blogger" => EventGuest.Blogger,
                "grandpa" => EventGuest.Grandpa,
                _ => EventGuest.None
            };
            return who != EventGuest.None;
        }

        public void GuestArrived(Customer customer) => guest = customer;

        public void GuestLeft(Customer customer, bool served)
        {
            var gm = GameManager.Instance;
            guest = null;
            switch (customer.Guest)
            {
                case EventGuest.SecretShopper:
                    if (!smiled) gm.Toast("📝 Блокнот закрылся. Вы записаны как «серая масса, слева».", "warn");
                    break;
                case EventGuest.Blogger when served && !customer.SawMistake:
                    gm.AddRating(0.2f);
                    gm.Toast("📱 Ролик «ПВЗ без жертв» набрал 12 просмотров. Скучно. +0.2 ★", "good");
                    break;
                case EventGuest.Blogger:
                    viral = true;
                    gm.Toast("📱 Ролик «ПВЗ АД» завирусился. Клиентов вдвое больше: всем интересно.", "bad");
                    break;
                case EventGuest.Grandpa when served:
                    gm.Earn(100f);
                    gm.Toast("👴 Дед доплатил монетами. Монеты холодные, две штуки. С глаз. +100 ₽", "good");
                    break;
                case EventGuest.Grandpa:
                    gm.Toast("👴 Дед не дождался. Сказал, теперь он вас подождёт. Там.", "warn");
                    break;
            }
        }

        private void Update()
        {
            if (GameManager.Instance.State != GameState.Play) return;
            KeepUrn();
            if (Current.key == "cat") UpdateCat();

            if (smiled || guest == null || guest.Guest != EventGuest.SecretShopper || !guest.IsWaiting || !Crew.AnySmiling) return;
            smiled = true;
            GameManager.Instance.Earn(200f);
            GameManager.Instance.Toast("📝 Записал: «улыбался до последнего». Он пишет некрологи, но платят одинаково. +200 ₽", "good");
        }

        private void UpdateCat()
        {
            if (Cat.InRoom) return;
            catTimer -= Time.deltaTime;
            if (catTimer <= 0f) Cat.Arrive();
        }

        private void KeepUrn()
        {
            if (ChoiceIn("urn") == "keep") ShelfCell.PlaceUrn();
        }

        /// <summary>Первый абсурдный штраф за смену уходит Саше, если он стоит на полке.</summary>
        public bool SashaTakes(string reason)
        {
            if (sashaPaid || ChoiceIn("urn") != "keep") return false;
            sashaPaid = true;
            GameManager.Instance.Toast(Loc.F("⚱ {0}. Штраф выписали Саше. Ему всё равно.", reason), "good");
            return true;
        }

        public void SettleShift()
        {
            if (Current.key != "baddie_day") return;
            if (Puddle.Count > 0)
            {
                GameManager.Instance.Toast("👖 Праздник прошёл. Пол остался. Премии за чистоту нет.", "warn");
                return;
            }
            GameManager.Instance.Receive(1000f);
            GameManager.Instance.Toast("👖 Пол сухой, парни влюблены. Премия +1000 ₽", "good");
        }
    }
}
