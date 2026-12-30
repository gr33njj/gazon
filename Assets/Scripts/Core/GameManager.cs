using System;
using Gazon.Customers;
using Gazon.Net;
using Gazon.Player;
using Gazon.World;
using UnityEngine;
using UnityEngine.Events;

namespace Gazon.Core
{
    public enum GameState
    {
        Menu,
        Play,
        NightInventory,
        DaySummary,
        Fired,
        IrlEnding,
        Paused,
        Home,
        DreamEnding,
        Event,
        Garage
    }

    /// <summary>За что сотруднику прилетает лично.</summary>
    public enum Mishap { Accident, CaughtInToilet, CaughtSmoking }

    // UnityEvent<T> сам по себе не показывается в инспекторе — нужен конкретный сериализуемый подкласс.
    [Serializable] public class FloatEvent : UnityEvent<float> { }
    [Serializable] public class IntEvent : UnityEvent<int> { }
    [Serializable] public class StateEvent : UnityEvent<GameState> { }
    [Serializable] public class ToastEvent : UnityEvent<string, string> { } // (сообщение, вид: "" | "bad" | "warn" | "good")
    [Serializable] public class MessageEvent : UnityEvent<string> { }

    /// <summary>
    /// Экономика, состояние смены/дня, статистика, VILBERIS-ветка. Числа и правила — 1:1 из
    /// gamedev/pvz_simulator_mvp.html (см. Docs/GDD.md). Контент (штрафы/звания/апгрейды) — из
    /// ContentDatabase, не хардкожен здесь.
    ///
    /// Важная деталь fidelity: в MVP 3D-мир (вывеска, стойка) строится один раз при загрузке и
    /// НИКОГДА не перекрашивается после ребрендинга в VILBERIS — это осознанная шутка прототипа
    /// ("Стойка осталась синей: ребрендинг не завезли"), а не баг. Здесь она сохранена: Purple
    /// влияет только на HUD/меню (см. GameUI), не на геометрию, которую строит SceneBuilder.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Состояние")]
        [SerializeField] private GameState state = GameState.Menu;
        [SerializeField] private int day = 1;
        [SerializeField] private float money;
        [SerializeField] private float rating = 5.0f;
        [SerializeField] private float shiftTimeRemaining;
        [SerializeField] private bool purple;

        [Header("Статистика текущего дня")]
        [SerializeField] private float dayEarned;
        [SerializeField] private float finesTotal;
        [SerializeField] private int servedCount;
        [SerializeField] private int angryCount;
        [SerializeField] private int returnsDone;
        [SerializeField] private int stolenCount;

        [Header("Персистентно между днями (чехлы и апгрейды сгорают при увольнении)")]
        [SerializeField] private int casesInventory;
        [SerializeField] private bool matUpgrade;
        [SerializeField] private bool micUpgrade;
        [SerializeField] private bool troikaUpgrade;

        [SerializeField] private int scannerLevel;
        [SerializeField] private int premisesLevel; // куплено
        [SerializeField] private int premisesBuilt; // открыто: ремонт идёт ночью
        private CharacterData character;
        private int gifts;
        private bool dentForgiven;

        private HomeActivityData home; // вчерашний вечер, действует всю сегодняшнюю смену

        // MVP: G.fineT (16-30с, 35% шанс абсурдного штрафа) и G.phoneCheckT (раз в 1с, 10% шанс
        // штрафа за телефон при клиентах у окна) — оба тикают только пока идёт смена.
        private float ambientFineTimer;
        private float chatterTimer;
        private bool heroSpeaks; // приложение и герой говорят по очереди
        private float phoneCheckTimer;
        private float storiesTimer;

        [Header("События (подписка обычно из GameUI.Start(), код, не инспектор)")]
        public FloatEvent OnMoneyChanged;
        public FloatEvent OnRatingChanged;
        public FloatEvent OnShiftTimeChanged;
        public IntEvent OnDayChanged;
        public UnityEvent OnShiftEnded;
        public StateEvent OnStateChanged;
        public ToastEvent OnToast;
        public MessageEvent OnFired;

        public GameState State => state;
        public int Day => day;
        public float Money => money;
        public float Rating => rating;
        public float ShiftTimeRemaining => shiftTimeRemaining;
        public bool Purple => purple;
        public float DayEarned => dayEarned;
        public float FinesTotal => finesTotal;
        public int ServedCount => servedCount;
        public int AngryCount => angryCount;
        public int ReturnsDone => returnsDone;
        public int StolenCount => stolenCount;
        public int CasesInventory => casesInventory;
        public bool MatUpgrade => matUpgrade;
        public bool MicUpgrade => micUpgrade;
        public bool TroikaUpgrade => troikaUpgrade;
        /// <summary>Чьи числа действуют сейчас: в смене «Перепутали бейджи» — чужие.</summary>
        public CharacterData Character => state == GameState.Play || state == GameState.Paused ? Events.Wearing(character) : character;
        public ScannerData Scanner => ContentDatabase.GetScanner(scannerLevel);
        public bool HasNextScanner => scannerLevel + 1 < ContentDatabase.Scanners.Count;
        public ScannerData NextScanner => ContentDatabase.GetScanner(scannerLevel + 1);
        /// <summary>Помещение, в котором идёт смена.</summary>
        public PremisesData Premises => ContentDatabase.GetPremises(premisesBuilt);
        public int PremisesBuilt => premisesBuilt;
        /// <summary>Ремонт куплен и начнётся ночью.</summary>
        public bool RepairPending => premisesLevel > premisesBuilt;
        public bool HasNextPremises => premisesBuilt + 1 < ContentDatabase.Premises.Count;
        public PremisesData NextPremises => ContentDatabase.GetPremises(premisesBuilt + 1);
        public ShiftEvents Events { get; private set; }
        public Garage Garage { get; private set; }
        /// <summary>Вчерашний вечер и сегодняшнее событие вместе.</summary>
        public float ShiftSpeed => home.speedMultiplier * Events.Current.speedMultiplier;
        public float ShiftPatience => home.patienceMultiplier * Events.PatienceMultiplier;
        public float ReturnSeconds => Scanner.returnSeconds * (Garage.HotScanner ? 0.5f : 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 0f; // стартуем в меню
            FrameLimit.Apply(GameState.Menu);
            Garage = new Garage(this);
            Events = gameObject.AddComponent<ShiftEvents>();
            gameObject.AddComponent<StillFrame>();
            gameObject.AddComponent<Coop>();
            var save = SaveSystem.Load();
            purple = save?.purple ?? false; // чтобы меню сразу было нужного цвета
            character = ContentDatabase.GetCharacter(save?.character);
        }

        private void SetState(GameState s)
        {
            state = s;
            // Вне смены мир стоит: иначе на паузе и в меню у клиентов таяло терпение,
            // а коробки на приёмке копили штраф за просрочку.
            Time.timeScale = s == GameState.Play ? 1f : 0f;
            FrameLimit.Apply(s);
            OnStateChanged?.Invoke(s);
        }

        /// <param name="shared">Касается всех: напарники увидят то же самое.</param>
        public void Toast(Phrase message, string kind = "", bool shared = false)
        {
            if (shared || Council.Applying) Coop.PassOn(message, kind);
            OnToast?.Invoke(message.ToString(), kind);
        }

        /// <summary>Случилось в зале: видят все, кто на смене.</summary>
        public void Announce(Phrase message, string kind = "") => Toast(message, kind, shared: true);

        // ---------- Экономика ----------

        // У гостя кошелёк только на экране: деньги, штрафы и рейтинг считает хост (Follow).

        /// <summary>Заработок — засчитывается и в money, и в dayEarned (для звания в конце дня).</summary>
        public void Earn(float amount)
        {
            if (Coop.IsGuest) return;
            money += amount;
            dayEarned += amount;
            OnMoneyChanged?.Invoke(money);
            Sfx.Play(Sound.Cash);
        }

        /// <summary>Сдельная оплата (приёмка, выдача, возврат): растёт с разрядом и помещением. Возвращает сумму для тоста.</summary>
        public float EarnPay(float baseAmount)
        {
            float amount = Mathf.Round(baseAmount * PayMultiplierForDay(day) * Premises.payMultiplier * Events.Current.payMultiplier);
            Earn(amount);
            return amount;
        }

        /// <summary>Трата (покупка апгрейда/ирл-концовки) — НЕ считается заработком дня.</summary>
        public void Spend(float amount)
        {
            if (Coop.IsGuest) return;
            money -= amount;
            OnMoneyChanged?.Invoke(money);
        }

        /// <summary>Подарки, премии и сделки на стороне: заработком дня тоже не считаются.</summary>
        public void Receive(float amount)
        {
            if (amount == 0f || Coop.IsGuest) return;
            money += amount;
            OnMoneyChanged?.Invoke(money);
            if (amount > 0f) Sfx.Play(Sound.Cash);
        }

        /// <param name="who">Чей это личный позор; пусто — общий.</param>
        public void Fine(float amount, Phrase reason, Phrase who = default)
        {
            if (Coop.IsGuest) return;
            amount = Mathf.Round(amount * Events.FineMultiplier);
            if (amount <= 0f)
            {
                Announce(Events.FreeFineToast(reason), "good");
                return;
            }
            money -= amount;
            finesTotal += amount;
            OnMoneyChanged?.Invoke(money);
            Sfx.Play(Sound.Fine);
            Announce(who.IsEmpty ? Phrase.F("⚠ {0}. −{1:0} ₽", reason.NoDot, amount) : Phrase.F("⚠ {0}: {1}. −{2:0} ₽", who, reason.NoDot, amount), "bad");
        }

        /// <summary>Личный позор сотрудника. Платят из общих, поэтому гость просит хоста.</summary>
        public void PayForMishap(Mishap mishap) => PayForMishap(mishap, Coop.MyPlace);

        public void PayForMishap(Mishap mishap, int player)
        {
            if (Coop.IsGuest)
            {
                Errand.Ask(Errand.Verb.Mishap, (int)mishap);
                return;
            }
            Phrase who = Coop.PlayerCount > 1 ? Coop.Who(player) : ""; // иначе каждый думает, что это про него
            switch (mishap)
            {
                case Mishap.Accident:
                    AddRating(-0.3f);
                    Fine(50f, "Не дотерпел. Химчистка формы за ваш счёт", who);
                    break;
                case Mishap.CaughtInToilet:
                    AddRating(-0.1f);
                    Fine(60f, "Спалили: ПВЗ закрыт, сотрудник «на складе». Жалоба", who);
                    break;
                case Mishap.CaughtSmoking:
                    AddRating(-0.2f);
                    Fine(60f, "Спалили на перекуре. Жалоба в поддержку", who);
                    break;
            }
        }

        public void AddRating(float delta)
        {
            if (Coop.IsGuest) return;
            rating = Mathf.Clamp(rating + delta, 1f, 5f);
            OnRatingChanged?.Invoke(rating);
        }

        public void RecordServed()
        {
            servedCount++;
            Events.Signal(ShiftSignal.Served);
        }

        public void RecordAngryCustomer() => angryCount++;
        public void RecordReturnProcessed() => returnsDone++;

        public void RecordStolenItem()
        {
            stolenCount++;
            casesInventory++;
            Garage.AddHeat(Garage.StealHeat);
        }

        public void ChangeCases(int delta) => casesInventory = Mathf.Max(0, casesInventory + delta);

        // ---------- Донат-магазин ----------

        public bool BuyUpgrade(string key)
        {
            var data = ContentDatabase.GetUpgrade(key);
            if (string.IsNullOrEmpty(data.key) || money < data.price) return false;
            if (IsUpgradeBought(key)) return false;

            money -= data.price;
            switch (key)
            {
                case "mat": matUpgrade = true; break;
                case "mic": micUpgrade = true; break;
                case "troika": troikaUpgrade = true; break;
            }
            OnMoneyChanged?.Invoke(money);
            Toast(Phrase.F("💳 Куплено: {0}", data.name), "good");
            return true;
        }

        public bool IsUpgradeBought(string key)
        {
            return key switch
            {
                "mat" => matUpgrade,
                "mic" => micUpgrade,
                "troika" => troikaUpgrade,
                _ => false
            };
        }

        /// <summary>Еда и расходники: действуют сразу, купить можно сколько угодно раз.</summary>
        /// <param name="eatHere">false — заказал напарник, ему и употреблять.</param>
        public bool BuyConsumable(ConsumableData item, bool eatHere = true)
        {
            if (money < item.price || PlayerBuffs.Instance == null) return false;
            Spend(item.price);
            if (eatHere) PlayerBuffs.Instance.Consume(item);
            Toast(Phrase.F("{0}. Пошло!", item.name), "good");
            return true;
        }

        public void SellCase()
        {
            if (casesInventory < 1) return;
            casesInventory--;
            Earn(150f);
            Toast("📱 Чехол ушёл за 150 ₽. Улицы помнят.", "good");
        }

        /// <summary>Сканеры берутся только по очереди: продавец не уверен, что вы справитесь.</summary>
        public bool BuyScanner()
        {
            if (!HasNextScanner || money < NextScanner.price) return false;
            Spend(NextScanner.price);
            scannerLevel++;
            Toast(Phrase.F("🎁 Новый сканер: {0}", Scanner.name), "good");
            return true;
        }

        /// <summary>Помещение расширяется по одной ступени за ночь: бригада одна.</summary>
        public bool BuyPremises()
        {
            if (RepairPending || !HasNextPremises || money < NextPremises.price) return false;
            Spend(NextPremises.price);
            premisesLevel = premisesBuilt + 1;
            Toast("🔨 Бригада приедет ночью. Просили убрать ценное и не спрашивать.", "good");
            return true;
        }

        /// <summary>С МЕРТВЕХа и дальше первая помятая коробка за смену сходит с рук.</summary>
        public bool TryForgiveDent()
        {
            if (dentForgiven || !Scanner.forgivesDent) return false;
            dentForgiven = true;
            Announce("📦 МЕРТВЕХ заметил вмятину раньше вас. Штрафа нет.", "good");
            return true;
        }

        // ---------- Мечта ----------

        /// <summary>Цель у каждого своя (characters.goal), цена одна — Design/Economy/upgrades.md.</summary>
        public const float DreamPrice = 150000f;

        private static readonly (float money, float gift)[] Gifts =
        {
            (10000f, 1000f), (25000f, 2000f), (50000f, 3000f), (75000f, 4000f)
        };

        public bool BuyDream()
        {
            if (state != GameState.Home || money < DreamPrice) return false;
            Spend(DreamPrice);
            SaveSystem.Clear();
            SetState(GameState.DreamEnding);
            return true;
        }

        private void GiveGifts()
        {
            while (gifts < Gifts.Length && money >= Gifts[gifts].money)
            {
                float gift = Gifts[gifts++].gift;
                Receive(gift);
                Toast(Phrase.F("🎁 Мама нашла в куртке {0} ₽ и доложила в чемодан. Записка: «4 звезды».", gift), "good");
            }
        }

        public const float IrlEndingPrice = 400000f;

        public bool BuyIrlEnding()
        {
            if (money < IrlEndingPrice) return false;
            money -= IrlEndingPrice;
            OnMoneyChanged?.Invoke(money);
            SaveSystem.Clear();
            ShiftReset.CancelModals();
            SetState(GameState.IrlEnding);
            return true;
        }

        // ---------- Цикл смены/дня ----------

        /// <summary>"Новая игра" из меню — полностью с нуля, включая цвет работодателя.</summary>
        public void StartNewGame(string characterKey) => StartFrom(new SaveData { character = characterKey });

        /// <summary>"Продолжить" из меню — с начала дня, на котором остановились.</summary>
        public void ContinueGame() => StartFrom(SaveSystem.Load() ?? new SaveData());

        /// <summary>Смена с напарниками: сохранение у неё своё, хозяин — тот, кто её создал.</summary>
        public void StartCoop(bool fresh)
        {
            var data = fresh ? new SaveData() : SaveSystem.Load() ?? new SaveData();
            data.character = Coop.MyCharacter;
            StartFrom(data);
        }

        // ---------- Кооператив ----------

        /// <summary>Мир на этом компьютере живёт своей жизнью: идёт смена, и мы не в гостях.</summary>
        public static bool RunsWorld => Instance != null && Instance.state == GameState.Play && !Coop.IsGuest;

        private string firedFor = "";
        private float shownMoney; // гость: с какой суммой рисовали экран
        private bool thirdWindow; // на троих и четверых открывают третье окно, даже если его не купили
        private int shift; // номер смены с запуска игры; у гостя — какую смену хоста уже начали

        public ShiftNews News => new ShiftNews
        {
            shift = state == GameState.Menu ? 0 : shift, state = state, day = day, premises = premisesBuilt, money = money, rating = rating,
            timeLeft = shiftTimeRemaining, purple = purple, thirdWindow = thirdWindow,
            eventKey = Events.Current.key
        };

        /// <summary>Гость повторяет за хостом: число, деньги, время и какой сейчас экран.</summary>
        public void Follow(ShiftNews news)
        {
            if (news.shift == 0) return; // ещё собираемся
            bool started = state == GameState.Menu || news.shift != shift;
            if (started)
            {
                shift = news.shift;
                day = news.day;
                purple = news.purple;
                character = ContentDatabase.GetCharacter(Coop.MyCharacter);
                premisesBuilt = Mathf.Clamp(news.premises, 0, ContentDatabase.Premises.Count - 1);
                ShiftReset.Run(keepShelves: false);
                if (PremisesController.Instance != null) PremisesController.Instance.Apply(premisesBuilt, thirdWindow = news.thirdWindow);
                Events.Follow(news.eventKey);
                OnDayChanged?.Invoke(day);
            }
            shiftTimeRemaining = news.timeLeft;
            if (money != news.money)
            {
                if (news.money > money && !started && state == GameState.Play) Sfx.Play(Sound.Cash);
                money = news.money;
                OnMoneyChanged?.Invoke(money);
            }
            bool stale = money != shownMoney && news.state == state && !started; // на открытой карточке цены и сумма старые
            shownMoney = money;
            if (rating != news.rating)
            {
                rating = news.rating;
                OnRatingChanged?.Invoke(rating);
            }
            if (stale) Council.Refresh();
            if (news.state == state && !started) return;
            if (news.state != GameState.Play) ShiftReset.CancelModals();
            else if (state != GameState.Play) Sfx.Play(Sound.Bell);
            SetState(news.state);
            if (state == GameState.Play) Events.OpenAsGuest();
        }

        public ShiftSheet Sheet
        {
            get
            {
                var sheet = new ShiftSheet
                {
                    save = Snapshot(day), card = Events.Card.key, garagePrice = Garage.Price, dealDone = Garage.DealDone, garageQuote = Garage.Quote,
                    served = servedCount, angry = angryCount, returns = returnsDone, stolen = stolenCount, earned = dayEarned, fines = finesTotal,
                    firedFor = firedFor
                };
                if (state == GameState.NightInventory) NightInventoryController.Instance.Store(sheet);
                return sheet;
            }
        }

        /// <summary>Гость: то, что видно на карточках и в магазине. Деньги и время приходят чаще, в Follow.</summary>
        public void Follow(ShiftSheet sheet)
        {
            var data = sheet.save;
            casesInventory = data.cases;
            matUpgrade = data.mat;
            micUpgrade = data.mic;
            troikaUpgrade = data.troika;
            scannerLevel = Mathf.Clamp(data.scanner, 0, ContentDatabase.Scanners.Count - 1);
            premisesLevel = data.premises;
            home = ContentDatabase.GetHomeActivity(data.home);
            Events.Load(data);
            Events.ShowNight(sheet.card);
            Garage.Load(data);
            Garage.Follow(sheet);
            NightInventoryController.Instance.Follow(sheet);
            servedCount = sheet.served;
            angryCount = sheet.angry;
            returnsDone = sheet.returns;
            stolenCount = sheet.stolen;
            dayEarned = sheet.earned;
            finesTotal = sheet.fines;
            if (sheet.firedFor != firedFor) OnFired?.Invoke(firedFor = sheet.firedFor);
            Council.Refresh();
        }

        private void StartFrom(SaveData data)
        {
            money = data.money;
            rating = data.rating;
            casesInventory = data.cases;
            matUpgrade = data.mat;
            micUpgrade = data.mic;
            troikaUpgrade = data.troika;
            purple = data.purple;
            home = ContentDatabase.GetHomeActivity(data.home);
            character = ContentDatabase.GetCharacter(data.character);
            scannerLevel = data.scanner;
            premisesLevel = data.premises;
            premisesBuilt = data.premisesBuilt;
            gifts = data.gifts;
            Events.Load(data);
            Garage.Load(data);
            StartShift(data.day, keepShelves: false);
        }

        private SaveData Snapshot(int forDay)
        {
            var data = new SaveData
            {
                day = forDay, money = money, rating = rating, cases = casesInventory,
                mat = matUpgrade, mic = micUpgrade, troika = troikaUpgrade, purple = purple, home = home.key,
                character = character.key, scanner = scannerLevel, gifts = gifts,
                premises = premisesLevel, premisesBuilt = premisesBuilt
            };
            Events.Store(data);
            Garage.Store(data);
            return data;
        }

        private bool renovated; // утром открылся ремонт: сказать об этом, когда закроется карточка события

        private void StartShift(int startDay, bool keepShelves)
        {
            shift++;
            ShiftReset.Run(keepShelves);
            System.GC.Collect(); // прибираемся в памяти до открытия, а не посреди очереди
            day = startDay;
            renovated = RepairPending;
            premisesBuilt = premisesLevel;
            thirdWindow = Coop.PlayerCount > 2;
            if (PremisesController.Instance != null) PremisesController.Instance.Apply(premisesBuilt, thirdWindow);
            Events.StartShift(day);
            SaveSystem.Write(Snapshot(day));
            shiftTimeRemaining = ShiftDurationForDay(day) + (troikaUpgrade ? 20f : 0f) + home.shiftDeltaSeconds;
            if (home.dopamineSeconds > 0f && PlayerBuffs.Instance != null)
                PlayerBuffs.Instance.GrantDopamine(home.dopamineSeconds);
            dayEarned = 0f;
            finesTotal = 0f;
            servedCount = 0;
            angryCount = 0;
            returnsDone = 0;
            stolenCount = 0;
            dentForgiven = false;

            OnMoneyChanged?.Invoke(money);
            OnRatingChanged?.Invoke(rating);
            OnDayChanged?.Invoke(day);
            OnShiftTimeChanged?.Invoke(shiftTimeRemaining);
            chatterTimer = 25f + UnityEngine.Random.value * 15f;
            heroSpeaks = UnityEngine.Random.value < 0.5f;
            ambientFineTimer = 14f + UnityEngine.Random.value * 10f; // MVP: G.fineT=14+Math.random()*10
            phoneCheckTimer = 1f;
            storiesTimer = StoriesInterval;
            if (Events.HasCard) SetState(GameState.Event);
            else OpenShift();
        }

        /// <summary>Карточка события (если была) закрыта — двери открыты.</summary>
        public void OpenShift()
        {
            SetState(GameState.Play);
            Sfx.Play(Sound.Bell);

            if (!string.IsNullOrEmpty(home.morning)) Announce(home.morning);
            if (renovated)
            {
                Announce(Premises.morning, "good");
                Announce("📱 GAZON: «Поздравляем с ростом! Аренда выросла вместе с вами»", "warn");
            }
            if (troikaUpgrade)
                Announce("🚌 Приехал на автобусе. +20 секунд к смене.", "good");
            if (Garage.Inspected)
                Announce("🕵 По залу ходит проверяющий в штатском. Воровать вдвое опаснее.", "warn");
        }

        /// <summary>Находка посреди смены: карточка открыта — время стоит.</summary>
        public void OpenCard()
        {
            ShiftReset.CancelModals();
            SetState(GameState.Event);
        }

        public void CloseCard() => SetState(GameState.Play);

        public void AddShiftTime(float seconds) => shiftTimeRemaining = Mathf.Max(30f, shiftTimeRemaining + seconds);

        private void Update()
        {
            FrameLimit.FitResolution();
            if (state != GameState.Play) return;

            shiftTimeRemaining -= Time.deltaTime;
            OnShiftTimeChanged?.Invoke(Mathf.Max(0f, shiftTimeRemaining));
            if (Coop.IsGuest) return; // конец смены и штрафы объявит хост

            if (shiftTimeRemaining <= 0f)
            {
                EndShift();
                return;
            }

            UpdateAmbientFine();
            UpdateChatter();
            UpdatePhoneRisk();
            UpdateStories();
        }

        private const float StoriesInterval = 5.3f;

        /// <summary>MVP: с микрофоном каждые ~5.3 сек 25% шанс, что фристайл попал в сторис (+20 ₽).</summary>
        private void UpdateStories()
        {
            if (!micUpgrade) return;
            storiesTimer -= Time.deltaTime;
            if (storiesTimer > 0f) return;

            storiesTimer = StoriesInterval;
            if (UnityEngine.Random.value >= 0.25f) return;
            Earn(20f);
            Announce("🎤 Ваш фристайл попал в сторис. +20 ₽", "good");
        }

        /// <summary>MVP: каждые 16-30 сек, 35% шанс случайного абсурдного штрафа.</summary>
        private void UpdateAmbientFine()
        {
            ambientFineTimer -= Time.deltaTime;
            if (ambientFineTimer > 0f) return;

            ambientFineTimer = 16f + UnityEngine.Random.value * 14f;
            if (UnityEngine.Random.value < 0.35f)
            {
                var f = ContentDatabase.RandomFine(onlyAbsurd: true);
                if (!string.IsNullOrEmpty(f.reason) && !Events.TakesAbsurdFine(f.reason, f.amount)) Fine(f.amount, f.reason);
            }
        }

        /// <summary>Раз в 40–65 секунд приложение пишет что-нибудь заботливое или герой думает вслух. На игру не влияет.</summary>
        private void UpdateChatter()
        {
            chatterTimer -= Time.deltaTime;
            if (chatterTimer > 0f) return;

            chatterTimer = 40f + UnityEngine.Random.value * 25f;
            string line = ContentDatabase.RandomDialogueLine(heroSpeaks ? "hero_" + character.key : "app");
            if (line.Length > 0)
                Toast(heroSpeaks
                    ? Loc.F("{0}: «{1}»", Loc.T(character.name).Split(',')[0], line)
                    : Loc.F("📱 GAZON: «{0}»", line));
            heroSpeaks = !heroSpeaks;
        }

        /// <summary>MVP: пока открыт телефон, раз в секунду 10% шанс штрафа, если кто-то ждёт у окна.</summary>
        private void UpdatePhoneRisk()
        {
            if (!Crew.AnyOnPhone) return;

            phoneCheckTimer -= Time.deltaTime;
            if (phoneCheckTimer > 0f) return;

            phoneCheckTimer = 1f;
            if (UnityEngine.Random.value < 0.1f && AnyCustomerAtWindow())
                Fine(25f, "Залипание в телефон при клиентах");
        }

        public static bool AnyCustomerAtWindow()
        {
            foreach (var c in Customer.Active)
                if (c.State == CustomerState.AtWindow) return true;
            return false;
        }

        private void EndShift()
        {
            ShiftReset.CancelModals();
            Sfx.Play(Sound.ShiftEnd);
            OnShiftEnded?.Invoke(); // до смены состояния: экран ночи сразу рисует выбранные кадры
            SetState(GameState.NightInventory);

            // Расчёт — после смены экрана: он убирает старые тосты, и эти игрок бы не увидел.
            Events.SettleShift();
            int late = Box.CountLateLeft();
            int fined = Mathf.Min(late, DockSpawner.Instance.LateCount);
            if (fined > 0 && !Garage.TryExcuse())
                Fine(LateBoxFine * fined, fined < late
                    ? Phrase.F("Приёмка не разложена: {0} шт. Вычли за {1}, остальные вам простили", late, fined)
                    : Phrase.F("Приёмка не разложена: {0} шт.", late));

            // Данил и двадцать второй депозит
            float deposit = Mathf.Floor(dayEarned * character.depositShare);
            if (deposit > 0f)
            {
                Spend(deposit);
                Toast(Phrase.F("💸 Данил внёс депозит: −{0} ₽. День в карете.", deposit), "warn");
            }
        }

        /// <summary>Ночью нашли Санька: пока он не предлагал долю, просто награда, потом — выбор.</summary>
        public void SanyokCaught()
        {
            if (Garage.Open)
            {
                Events.ShowNight("sanyok_caught");
                SetState(GameState.Event);
                return;
            }
            int reward = character.nightReward;
            Earn(reward);
            Toast(Phrase.F("📹 Товар найден в шкафчике Санька. Санёк говорит «это не то, чем кажется». +{0} ₽", reward), "good");
            ShowDaySummary();
        }

        /// <summary>Вызывается NightInventoryController-ом после того, как игрок ответил на камеру.</summary>
        public void ShowDaySummary()
        {
            home = ContentDatabase.GetHomeActivity("");
            Garage.EndShift(honest: stolenCount == 0);
            GiveGifts();
            SaveSystem.Write(Snapshot(day + 1));
            SetState(GameState.DaySummary);
        }

        public const float LateBoxFine = 50f;

        public void GoHome()
        {
            Garage.StartEvening();
            SetState(GameState.Home);
        }

        /// <summary>Вечер в гараже — вместо отдыха: утром ни бонусов, ни похмелья.</summary>
        public void GoToGarage()
        {
            if (state == GameState.Home && Garage.Open) SetState(GameState.Garage);
        }

        /// <summary>Вечер выбран — наступает следующий день.</summary>
        public void SpendEvening(string activityKey)
        {
            if (state != GameState.Home && state != GameState.Garage) return;
            home = ContentDatabase.GetHomeActivity(activityKey);
            StartShift(day + 1, keepShelves: true);
        }

        public void GoToMenu()
        {
            if (Coop.Active)
            {
                Coop.Leave();
                ReturnToOwnGame();
            }
            ShiftReset.CancelModals();
            SetState(GameState.Menu);
        }

        /// <summary>В меню за спиной снова своё помещение и свой работодатель, а не те, что были с напарниками.</summary>
        private void ReturnToOwnGame()
        {
            var save = SaveSystem.Load() ?? new SaveData();
            purple = save.purple;
            character = ContentDatabase.GetCharacter(save.character);
            if (PremisesController.Instance != null) PremisesController.Instance.Apply(save.premisesBuilt);
        }

        public void TogglePause()
        {
            // С напарниками мир не ждёт: пауза — только меню у себя на экране.
            if (Coop.Active && state == GameState.Play)
            {
                InputLock.CoopPause = !InputLock.CoopPause;
                OnStateChanged?.Invoke(state);
                return;
            }
            if (state == GameState.Play) SetState(GameState.Paused);
            else if (state == GameState.Paused) SetState(GameState.Play);
        }

        public void Fire(string reason)
        {
            ShiftReset.CancelModals();
            Sfx.Play(Sound.Angry);
            // Пишем сразу: перезаход в игру от увольнения не спасает. День и половина денег остаются,
            // чехлы, апгрейды и товар на полках — нет. Долг VILBERIS не прощает.
            var data = new SaveData
            {
                day = day, money = money > 0f ? Mathf.Floor(money / 2f) : money, purple = true,
                character = character.key, gifts = gifts
            };
            Events.Store(data);
            data.eventKey = ""; // день тот же, но событие в нём уже было
            SaveSystem.Write(data);
            firedFor = reason;
            OnFired?.Invoke(reason); // до смены состояния: экран увольнения сразу рисует причину
            SetState(GameState.Fired);
        }

        public void RehireAtVilberis()
        {
            StartFrom(SaveSystem.Load() ?? new SaveData { purple = true, character = character.key });
        }

        public string CurrentRankTitle() => ContentDatabase.RankFor(dayEarned / PayMultiplierForDay(day), purple);

        // ---------- Формулы MVP (см. Docs/GDD.md) ----------

        /// <summary>Разряд: +3,5% к сдельной оплате за день, потолок ×3.2 (см. Design/Economy/upgrades.md).</summary>
        public static float PayMultiplierForDay(int forDay) => Mathf.Min(3.2f, 1f + 0.035f * (forDay - 1));

        /// <summary>MVP: Math.max(120, 180-(day-1)*5).</summary>
        public static float ShiftDurationForDay(int forDay) => Mathf.Max(120f, 180f - (forDay - 1) * 5f);

        /// <summary>Чуть реже, чем в MVP (там 30 и 48): на первых днях не успевали разложить партию.</summary>
        public static float TruckIntervalForDay(int forDay) => Mathf.Max(36f, 56f - forDay * 2f);

        /// <summary>MVP: Math.min(4+day*2, 12).</summary>
        public static int BoxesPerTruckForDay(int forDay) => Mathf.Min(4 + forDay * 2, 12);

        /// <summary>Чуть реже, чем в MVP (там 3.2 и 8).</summary>
        public static float CustomerSpawnIntervalForDay(int forDay) => Mathf.Max(4.2f, 9.5f - forDay);
    }
}
