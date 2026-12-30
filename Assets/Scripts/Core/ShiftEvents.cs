using System.Collections.Generic;
using System.IO;
using Gazon.Customers;
using Gazon.Net;
using Gazon.Player;
using Gazon.UI;
using Gazon.World;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// События смены: выбирает карточку на утро, применяет выбор и ведёт особые правила. Тексты, кнопки и простые числа —
    /// таблицы events и event_options, здесь только то, что числом не запишешь.
    /// Замысел и список на 60 дней — Design/Quests/events.md, задания — DailyTask.
    /// </summary>
    public class ShiftEvents : MonoBehaviour
    {
        private const int RandomFromDay = 5;
        private const float RandomChance = 0.7f, RandomChanceWithTasks = 0.5f; // во втором акте остальное занимают задания
        private const int GuestNumber = 3;                // гость приходит третьим: первые минуты и так горячие
        private const int BaddieFirst = 2, BaddieLast = 6; // пять подряд
        private const int ZinaFirst = 2, ZinaLast = 5;     // четыре бабушки
        private const float CatArrives = 12f;
        private const float SilenceStarts = 12f, SilenceSeconds = 60f, SilencePatience = 0.25f;
        private const int ManualHandOvers = 3;
        private const float RivalsPatience = 1.1f;       // с четвёртого акта клиентов манит VILBERIS
        private const float AlarmFine = 50f;

        private readonly List<string> log = new List<string>();
        private int pickedDay;
        private string pickedKey = "";

        private int spawned;
        private Customer guest;
        private bool smiled, viral, sashaPaid;
        private float catTimer;
        private float silenceIn, silenceLeft;
        private bool silenceKept, notePlaced;
        private int manualLeft;
        private CharacterData badge;
        private readonly DailyTask task = new DailyTask();

        /// <summary>Событие этой смены, его правила действуют до вечера. Нет события — пустой ключ и множители 1.</summary>
        public EventData Current { get; private set; }
        /// <summary>Что написано на открытой карточке: событие смены, находка посреди неё (записка) или ночь.</summary>
        public EventData Card { get; private set; }
        public bool HasCard => Card.key.Length > 0;

        public float SpawnIntervalMultiplier => Current.spawnMultiplier * (viral ? 0.5f : 1f);
        public float PatienceMultiplier => Current.patienceMultiplier * (Silence ? SilencePatience : 1f)
            * (ChoiceIn("act_rivals") != null ? RivalsPatience : 1f);
        public float FineMultiplier => Current.key == "promotion" && ChoiceIn("promotion") != "accept" ? 1f : Current.fineMultiplier;
        /// <summary>Идёт минута молчания: терпят все, говорить нельзя.</summary>
        private bool Silence => silenceLeft > 0f;
        public bool Blackout => Current.key == "blackout";
        public bool Driverless => Current.key == "driverless";
        public bool Quiet => Current.key == "quiet";
        public bool Calm => Current.key == "calm";
        /// <summary>Бабушки сами помнят, что заказывали.</summary>
        public bool GranniesRemember => Current.key == "zina";
        public bool WantsHeavy => task.WantsHeavy;

        private void Awake() => Current = Card = ContentDatabase.GetEvent("");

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
            silenceIn = SilenceStarts;
            silenceLeft = 0f;
            silenceKept = notePlaced = false;
            manualLeft = ManualHandOvers;
            task.Reset();
            Cat.Remove();
            SashaNote.Remove();
        }

        public void StartShift(int day)
        {
            if (pickedDay != day)
            {
                pickedDay = day;
                pickedKey = Pick(day);
            }
            Current = Card = ContentDatabase.GetEvent(pickedKey);
            KeepUrn();
        }

        /// <summary>У гостя то же событие, что у хоста: свет, скорость, особые правила. Выбирает и ведёт его хост.</summary>
        public void Follow(string key)
        {
            Current = ContentDatabase.GetEvent(key);
            badge = default;
        }

        /// <summary>Гость: двери открылись. Бейджи перепутали всем, у каждого свой чужой.</summary>
        public void OpenAsGuest()
        {
            if (Current.key == "badges" && string.IsNullOrEmpty(badge.key)) SwapBadge();
        }

        /// <summary>Что сейчас идёт: для плашек у гостей.</summary>
        public void StoreProgress(BinaryWriter writer)
        {
            writer.Write(task.Key);
            writer.Write((byte)Mathf.Min(task.Done, 255));
            writer.Write((byte)Mathf.CeilToInt(Mathf.Max(0f, silenceLeft)));
            writer.Write((byte)manualLeft);
        }

        public void FollowProgress(BinaryReader reader)
        {
            string key = reader.ReadString();
            task.Follow(key, reader.ReadByte());
            silenceLeft = reader.ReadByte();
            manualLeft = reader.ReadByte();
        }

        /// <summary>Обыск важнее всего, потом акт, потом пропущенные события по дням (по одному в смену), потом случайное
        /// или задание приложения.</summary>
        private string Pick(int day)
        {
            var gm = GameManager.Instance;
            if (gm.Garage.RaidDue) return gm.Garage.Favor ? "raid_favor" : "raid";

            foreach (var e in ContentDatabase.Events)
                if (e.kind == "act" && gm.Money >= e.fromMoney && ChoiceIn(e.key) == null) return e.key;

            var due = new EventData { key = "", day = int.MaxValue };
            foreach (var e in ContentDatabase.Events)
                if (e.kind == "day" && e.day <= day && e.day < due.day && ChoiceIn(e.key) == null) due = e;
            if (due.key.Length > 0) return due.key;

            bool tasks = ChoiceIn("act_family") != null;
            if (day >= RandomFromDay && Random.value < (tasks ? RandomChanceWithTasks : RandomChance)) return PickAny("random");
            return tasks ? PickAny("task") : "";
        }

        /// <summary>Без повторов, пока список не кончится, потом по второму кругу.</summary>
        private string PickAny(string kind)
        {
            var fresh = new List<string>();
            foreach (var e in ContentDatabase.Events)
                if (e.kind == kind && ChoiceIn(e.key) == null) fresh.Add(e.key);
            if (fresh.Count == 0)
                foreach (var e in ContentDatabase.Events)
                {
                    if (e.kind != kind) continue;
                    log.RemoveAll(entry => entry.StartsWith(e.key + "="));
                    if (e.key != pickedKey) fresh.Add(e.key); // вчерашнее сегодня не повторяем
                }
            return fresh[Random.Range(0, fresh.Count)];
        }

        /// <summary>Открыть не утреннюю карточку. Гость так открывает любую: какую именно, говорит хост.</summary>
        public void ShowNight(string key) => Card = ContentDatabase.GetEvent(key);

        // ---------- Записки Саши ----------

        /// <summary>Какая записка следующая; пусто — ещё рано или уже все. Последняя ждёт пятого акта: в ней чемодан.</summary>
        private string NextNote()
        {
            if (ChoiceIn("act_sasha") == null) return "";
            foreach (var e in ContentDatabase.Events)
                if (e.kind == "note" && ChoiceIn(e.key) == null)
                    return e.key == "note8" && ChoiceIn("act_suitcase") == null ? "" : e.key;
            return "";
        }

        public void ReadNote()
        {
            Card = ContentDatabase.GetEvent(NextNote());
            GameManager.Instance.OpenCard();
        }

        // ---------- Выбор ----------

        public static bool CanChoose(EventOptionData option) =>
            option.money >= 0 || GameManager.Instance.Money + option.money >= 0f;

        public void Choose(EventOptionData option)
        {
            var gm = GameManager.Instance;
            if (gm.State != GameState.Event || option.eventKey != Card.key || !CanChoose(option)) return;

            if (Card.kind != "night" && Card.kind != "raid")
            {
                log.RemoveAll(entry => entry.StartsWith(Card.key + "="));
                log.Add(Card.key + "=" + option.key);
            }
            gm.Receive(option.money);
            if (option.rating != 0f) gm.AddRating(option.rating);
            gm.ChangeCases(option.cases);
            gm.Garage.AddHeat(option.heat);
            gm.AddShiftTime(option.seconds);

            bool night = Card.kind == "night";
            switch (option.key)
            {
                case "share": if (night) gm.Garage.TakeShare(); break; // утренняя доля — за сегодня, честную смену она не портит
                case "silent": gm.Garage.OweFavor(); break;
                case "report": if (night) gm.Earn(gm.Character.nightReward); break;
                case "keep": KeepUrn(); break;
            }
            if (Card.kind == "raid") gm.Garage.Raid();
            if (Card.kind == "task" && option.key == "accept") task.Start(Card);

            if (night) gm.ShowDaySummary();
            else if (Card.kind == "note") gm.CloseCard();
            else gm.OpenShift();
            gm.Toast(option.result);
            if (Card.key == "badges") SwapBadge();
        }

        /// <summary>Прачечная перепутала бейджи: до конца смены умения чужие.</summary>
        private void SwapBadge()
        {
            var others = new List<CharacterData>();
            foreach (var c in ContentDatabase.Characters)
                if (c.key != GameManager.Instance.Character.key) others.Add(c);
            badge = others[Random.Range(0, others.Count)];
            GameManager.Instance.Toast(Loc.F("🪪 На бейдже «{0}». Спина уже поверила.", EmojiText.Split(Loc.T(badge.name), out _)), "warn");
        }

        /// <summary>Чьи умения действуют в этой смене.</summary>
        public CharacterData Wearing(CharacterData own) => Current.key == "badges" && !string.IsNullOrEmpty(badge.key) ? badge : own;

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
            if (GranniesRemember && spawned >= ZinaFirst && spawned <= ZinaLast)
            {
                archetype = CustomerArchetype.Babka;
                return true;
            }
            if (Current.key == "wedding" && spawned % 3 != 0)
            {
                who = EventGuest.WeddingGuest;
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
                    if (!smiled) gm.Announce("📝 Блокнот закрылся. Вы записаны как «серая масса, слева».", "warn");
                    break;
                case EventGuest.Blogger when served && !customer.SawMistake:
                    gm.AddRating(0.2f);
                    gm.Announce("📱 Ролик «ПВЗ без жертв» набрал 12 просмотров. Скучно. +0.2 ★", "good");
                    break;
                case EventGuest.Blogger:
                    viral = true;
                    gm.Announce("📱 Ролик «ПВЗ АД» завирусился. Клиентов вдвое больше: всем интересно.", "bad");
                    break;
                case EventGuest.Grandpa when served:
                    gm.Earn(100f);
                    gm.Announce("👴 Дед доплатил монетами. Монеты холодные, две штуки. С глаз. +100 ₽", "good");
                    break;
                case EventGuest.Grandpa:
                    gm.Announce("👴 Дед не дождался. Сказал, теперь он вас подождёт. Там.", "warn");
                    break;
            }
        }

        private void Update()
        {
            if (!GameManager.RunsWorld) return;
            KeepUrn();
            KeepNote();
            if (Current.key == "cat") UpdateCat();
            if (Current.key == "cooler") UpdateSilence();
            if (Crew.AnyOnPhone) Signal(ShiftSignal.PhoneUsed);

            if (smiled || guest == null || guest.Guest != EventGuest.SecretShopper || !guest.IsWaiting || !Crew.AnySmiling) return;
            smiled = true;
            GameManager.Instance.Earn(200f);
            GameManager.Instance.Announce("📝 Записал: «улыбался до последнего». Он пишет некрологи, но платят одинаково. +200 ₽", "good");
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

        private void KeepNote()
        {
            if (notePlaced || NextNote().Length == 0) return;
            notePlaced = true; // одна за смену, даже если нашли сразу
            SashaNote.Place();
        }

        private void UpdateSilence()
        {
            if (silenceIn > 0f)
            {
                silenceIn -= Time.deltaTime;
                if (silenceIn > 0f) return;
                silenceLeft = SilenceSeconds;
                silenceKept = true;
                GameManager.Instance.Announce("🪦 Минута молчания. Не выдавать, не говорить, не вздыхать.", "warn");
                return;
            }
            if (!Silence) return;
            silenceLeft -= Time.deltaTime;
            if (Silence || !silenceKept) return;
            GameManager.Instance.AddRating(0.2f);
            GameManager.Instance.Announce("🪦 Дотерпели. Кулер молчал дольше всех. +0.2 ★", "good");
        }

        /// <summary>Мир сообщает, что случилось, — смотрим, касается ли это сегодняшнего события или задания.</summary>
        public void Signal(ShiftSignal signal)
        {
            if (Coop.IsGuest)
            {
                Errand.Ask(Errand.Verb.Signal, (int)signal);
                return;
            }
            task.Signal(signal);
            if (signal == ShiftSignal.Spoke && Silence)
            {
                silenceKept = false;
                silenceLeft = 0f;
                GameManager.Instance.Announce("🪦 Вы заговорили. Кулер бы промолчал.", "warn");
            }
            if (Current.key == "alarm" && (signal == ShiftSignal.ToiletUsed || signal == ShiftSignal.SmokeBreak))
                GameManager.Instance.Fine(AlarmFine, "Оставили пост во время учебной тревоги");
            if (Current.key == "livequeue" && signal == ShiftSignal.Angry) LeaveTogether();
        }

        private static void LeaveTogether()
        {
            bool someone = false;
            foreach (var customer in Customer.Active)
            {
                if (customer.State != CustomerState.AtWindow) continue;
                customer.LeaveWithoutOrder("livequeue_leave");
                someone = true;
            }
            if (someone) GameManager.Instance.Announce("🚶 Чат проголосовал: уходят все. Один был против, но он бот.", "bad");
        }

        /// <summary>Сканер сломан: первые выдачи только вручную, через QTE.</summary>
        public bool TakeManualHandOver()
        {
            if (Current.key != "scanner_broke" || manualLeft == 0) return false;
            manualLeft--;
            return true;
        }

        /// <summary>Плашки справа: что сейчас идёт и сколько осталось.</summary>
        public IEnumerable<(string icon, string text)> Status()
        {
            if (task.Active) yield return ("1f4cb", task.Status);
            if (Silence) yield return ("1faa6", Loc.F("Молчание: {0}с", Mathf.CeilToInt(silenceLeft)));
            if (Current.key == "scanner_broke" && manualLeft > 0) yield return ("1f52b", Loc.F("Без сканера: ещё {0}", manualLeft));
            if (SashaNote.Exists) yield return ("1f4dc", Loc.T("Записка под полками"));
        }

        /// <summary>Абсурдный штраф, который сегодня достался не вам. Саша с полки берёт только первый за смену.</summary>
        public bool TakesAbsurdFine(string reason, float amount)
        {
            if (Current.key == "sick")
            {
                GameManager.Instance.Receive(amount);
                GameManager.Instance.Announce(Loc.F("🤒 Вам чужая благодарность: «{0}». +{1} ₽", reason, amount), "good");
                return true;
            }
            if (FineMultiplier == 0f) return false; // платит и так не игрок, см. GameManager.Fine
            if (sashaPaid || ChoiceIn("urn") != "keep") return false;
            sashaPaid = true;
            GameManager.Instance.Announce(Loc.F("⚱ {0}. Штраф выписали Саше. Ему всё равно.", reason), "good");
            return true;
        }

        /// <summary>Кому ушёл штраф, когда вам они сегодня не положены.</summary>
        public string FreeFineToast(string reason) => Loc.F(Current.key == "sick"
            ? "🤒 {0}. Штраф ушёл незнакомому человеку. Удачи ему." : "🪪 {0}. Штраф выписан Саше. Это вы, но платит он.", reason);

        public void SettleShift()
        {
            task.Settle();
            if (Current.key != "baddie_day") return;
            if (Puddle.Count > 0)
            {
                GameManager.Instance.Announce("👖 Праздник прошёл. Пол остался. Премии за чистоту нет.", "warn");
                return;
            }
            GameManager.Instance.Receive(1000f);
            GameManager.Instance.Announce("👖 Пол сухой, парни влюблены. Премия +1000 ₽", "good");
        }
    }
}
