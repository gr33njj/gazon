using System.Collections.Generic;
using System.IO;
using Gazon.Core;
using Gazon.Net;
using Gazon.Player;
using Gazon.World;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>
    /// Клиент. Архетипы (обычный/бабушка/шопоголичка), очередь у стойки, терпение, примерочная,
    /// Глаз Бога/крокодил — см. Docs/GDD.md. Пузырь реплики читается GameUI через CurrentBubble().
    /// </summary>
    public class Customer : MonoBehaviour
    {
        private static readonly List<Customer> ActiveList = new List<Customer>();
        public static List<Customer> Active => ActiveList;

        private static int lastId;
        /// <summary>Номер один и тот же на всех компьютерах, выдаёт хост. 0 — уже исчез.</summary>
        public int Id { get; private set; }
        /// <summary>Какая это модель, см. CustomerSpawner.Create.</summary>
        public int Model { get; set; }

        public static Customer Find(int id)
        {
            foreach (var customer in ActiveList)
                if (customer.Id == id) return customer;
            return null;
        }

        /// <summary>Сколько клиентов в зале или на подходе. Кто вышел и идёт домой — уже не наш.</summary>
        public static int ActiveCount
        {
            get
            {
                int n = 0;
                foreach (var c in ActiveList)
                    if (!c.goingHome) n++;
                return n;
            }
        }

        /// <summary>На улице: реплик не слышно, терпение не тает.</summary>
        public bool Outside { get; private set; } = true;

        /// <summary>Для HUD: клиенты в зале, не считая тех, кто уже уходит (MVP: state!=='leave').</summary>
        public static int CountNotLeaving()
        {
            int n = 0;
            foreach (var c in ActiveList)
                if (c.State != CustomerState.Leaving) n++;
            return n;
        }

        [SerializeField] private float moveSpeed = 2.2f;

        public CustomerState State { get; private set; } = CustomerState.Queue;
        public Box OrderBox { get; set; }
        public WindowStation AssignedWindow { get; private set; }
        public CustomerArchetype Archetype { get; private set; }
        public BabkaItemData Item { get; private set; }
        public string ColorName { get; private set; }
        public bool NeedsCode { get; private set; }
        public bool CodeFixed { get; set; }
        public bool Guessed { get; set; }
        public int Wrongs { get; set; }
        public float Patience { get; private set; }
        public float MaxPatience { get; private set; }

        /// <summary>Пришёл за коробкой, в которой сидит родственник (MondeoScanner).</summary>
        public bool IsRelative { get; private set; }
        public bool Female { get; private set; }

        /// <summary>Особый посетитель из события смены (ShiftEvents).</summary>
        public EventGuest Guest { get; private set; }
        /// <summary>Поскользнулся и ещё не встал.</summary>
        public bool Fallen => fallTimer > 0f;
        /// <summary>При нём ошиблись: помяли, перепутали или довели.</summary>
        public bool SawMistake { get; set; }
        public bool IsWaiting => State == CustomerState.AtWindow && !Fallen && Arrived(0.6f);

        private const float TipSeconds = 15f;
        private const float PuddleStep = 1.5f;
        private string followUp = "";
        private float windowTimer;
        private const float SlipRest = 8f;     // встал — до двери или окна уже дойдёт
        private const float SlipPatience = 4f; // лёжа не злится, но и довольнее не становится
        private float puddleDistance;
        private float fallTimer; // секунд до конца падения
        private float slipRest;
        private int puddlesLeft;

        private float fitTimer;
        private string overridePhrase = "";
        private float overridePhraseTimer;
        private Vector3 target;
        private bool passedDoor;
        private bool goingHome;
        private int seat = -1; // место во втором зале
        private CharacterAnimator animator;
        private string noCodePhrase = "";
        private string babkaPhrase = "";

        private int outfit, lookSeed;

        private void Awake() => Id = ++lastId;

        private void OnEnable() => ActiveList.Add(this);
        private void OnDisable() => ActiveList.Remove(this);

        public void Initialize(Box orderBox, CustomerArchetype archetype, float basePatience,
            int color, bool needsCode, BabkaItemData item, int queueIndex, bool female)
        {
            Female = female;
            IsRelative = orderBox.IsPerson;
            OrderBox = orderBox;
            orderBox.OrderedBy = this;
            Archetype = archetype;
            Patience = basePatience;
            MaxPatience = basePatience;
            ColorName = CustomerColors.Names[color];
            NeedsCode = needsCode;
            Item = item;
            Guessed = archetype != CustomerArchetype.Babka || GameManager.Instance.Events.GranniesRemember;

            State = CustomerState.Queue;
            target = QueuePlace(queueIndex);
            noCodePhrase = needsCode ? ContentDatabase.RandomDialogueLine("nocode", "normal") : "";

            if (archetype == CustomerArchetype.Babka)
                babkaPhrase = ContentDatabase.RandomDialogueLine("babka_wait", "babka");

            string spawnCategory = IsRelative ? "relative_spawn" : archetype == CustomerArchetype.Normal ? "spawn" : archetype.ToDbName() + "_spawn";
            if (archetype == CustomerArchetype.Babka && Guessed) SetPhrase(ContentDatabase.RandomDialogueLine("babka_remembers"), 5f);
            else if (archetype == CustomerArchetype.Normal && !IsRelative && GameManager.Instance.Events.Calm)
                SetPhrase(ContentDatabase.RandomDialogueLine("calm"), 5f);
            else SetPhrase(ContentDatabase.RandomDialogueLine(spawnCategory, archetype.ToDbName()), 4f);

            outfit = color;
            lookSeed = Random.Range(0, int.MaxValue);
            Dress();
            if (archetype == CustomerArchetype.Baddie) puddlesLeft = GameManager.Instance.Premises.puddles;
        }

        private void Dress()
        {
            animator = GetComponent<CharacterAnimator>();
            var look = GetComponent<CharacterLook>();
            if (look != null)
            {
                if (Archetype == CustomerArchetype.Babka || Archetype == CustomerArchetype.Baddie) look.DressTop(outfit);
                else look.Dress(outfit, lookSeed);
            }
            if (animator != null && Archetype == CustomerArchetype.Babka) animator.Stoop = 26f;
        }

        private void DressAsGuest()
        {
            if (Guest == EventGuest.Grandpa)
            {
                GetComponent<CharacterLook>().TurnGrey();
                animator.Stoop = 16f;
            }
            animator.Holding = true;
            HeldItem.Give(this, Guest);
        }

        public void BecomeGuest(EventGuest guest)
        {
            Guest = guest;
            Patience = MaxPatience = MaxPatience + 15f; // чтобы успеть его заметить
            string kind = guest switch
            {
                EventGuest.SecretShopper => "secret",
                EventGuest.Blogger => "blogger",
                EventGuest.WeddingGuest => "wedding",
                _ => "grandpa"
            };
            SetPhrase(ContentDatabase.RandomDialogueLine("guest_" + kind), 6f);
            DressAsGuest();
            GameManager.Instance.Events.GuestArrived(this);
        }

        private void SetPhrase(string phrase, float seconds)
        {
            overridePhrase = GameManager.Instance.Events.Quiet ? "…" : phrase;
            overridePhraseTimer = seconds;
        }

        private void Update()
        {
            if (mirror)
            {
                Mirror();
                return;
            }
            if (overridePhraseTimer > 0f && !Outside)
            {
                overridePhraseTimer -= Time.deltaTime;
                if (overridePhraseTimer <= 0f && followUp.Length > 0)
                {
                    SetPhrase(followUp, 3f);
                    followUp = "";
                }
            }

            if (Fallen)
            {
                Lie();
                return;
            }
            if (slipRest > 0f) slipRest -= Time.deltaTime;

            switch (State)
            {
                case CustomerState.Queue: UpdateQueue(); break;
                case CustomerState.AtWindow: UpdateAtWindow(); break;
                case CustomerState.Fitting: UpdateFitting(); break;
                case CustomerState.Leaving: UpdateLeaving(); break;
            }

            MoveTowards(target);
        }

        private void UpdateQueue()
        {
            if (Outside) return; // окно занимают, только когда вошли
            var window = WindowStation.FindFreeWindow();
            if (window != null)
            {
                AssignedWindow = window;
                window.AssignCustomer(this);
                State = CustomerState.AtWindow;
                target = window.CustomerStandPoint.position;
                return;
            }

            target = QueuePlace(IndexAmongQueued());
        }

        /// <summary>Очередь стоит у стойки, а когда куплен второй зал — сидит в нём.</summary>
        private Vector3 QueuePlace(int index)
        {
            if (GameManager.Instance.PremisesBuilt < RoomLayout.HallLevel) return RoomLayout.QueueSlot(index);
            if (seat < 0) seat = FreeSeat();
            return RoomLayout.HallSeat(seat);
        }

        /// <summary>Место закрепляется за клиентом, пока его не позовут: иначе на каждый вызов пересаживался весь зал.</summary>
        private int FreeSeat()
        {
            for (int i = 0; i < RoomLayout.HallSeats; i++)
            {
                bool taken = false;
                foreach (var c in ActiveList)
                    if (c != this && c.State == CustomerState.Queue && c.seat == i) taken = true;
                if (!taken) return i;
            }
            return RoomLayout.HallSeats - 1;
        }

        private int IndexAmongQueued()
        {
            int i = 0;
            foreach (var c in ActiveList)
            {
                if (c == this) return i;
                if (c.State == CustomerState.Queue) i++;
            }
            return i;
        }

        private void UpdateAtWindow()
        {
            // MVP: во время перекура терпение всех клиентов у окна тает вдвое быстрее.
            if (!Arrived(0.6f)) return; // пока идёт к окну — не злится
            windowTimer += Time.deltaTime;
            if (!Female && BaddieInHall) return; // занят: не связывается с такими
            // То же, пока сотрудник сидит в туалете: табличка «закрыто» никого не успокаивает.
            float mult = Crew.AllAway ? 2f : 1f;
            mult *= GameManager.Instance.ShiftPatience * GameManager.Instance.Premises.patienceMultiplier;
            mult *= Crew.PatienceMultiplier * GameManager.Instance.Scanner.patienceMultiplier;
            Patience -= Time.deltaTime * mult;
            if (Patience <= 0f) LeaveAngry();
        }

        private void UpdateFitting()
        {
            if (!Arrived(0.2f)) return;
            fitTimer -= Time.deltaTime;
            if (fitTimer <= 0f) ResolveFitting();
        }

        private void UpdateLeaving()
        {
            if (!Arrived(0.15f)) return;
            if (goingHome)
            {
                Destroy(gameObject);
                return;
            }
            goingHome = Outside = true;
            target = RoomLayout.StreetEnd;
        }

        private bool Arrived(float distance) => passedDoor && Vector3.Distance(transform.position, target) < distance;

        private void MoveTowards(Vector3 targetPos)
        {
            if (Outside && !goingHome)
            {
                targetPos = RoomLayout.DoorFront;
                if (Vector3.Distance(transform.position, targetPos) < 0.3f)
                {
                    Outside = false;
                    Sfx.Play(Sound.Bell, 0.5f);
                }
            }
            else if (!passedDoor)
            {
                targetPos = RoomLayout.DoorWaypoint;
                if (Vector3.Distance(transform.position, targetPos) < 0.3f)
                {
                    passedDoor = true;
                    if (Archetype == CustomerArchetype.Baddie && State != CustomerState.Leaving) EnterAsBaddie();
                }
            }

            bool inside = passedDoor && !Outside;
            bool atSeat = inside && targetPos.z < 0f && Vector3.Distance(transform.position, targetPos) < 0.05f;
            if (animator != null) animator.Seated = atSeat;
            bool sitting = inside && RoomLayout.AtHallSeat(transform.position, targetPos); // садится спиной к скамейке
            if (inside) targetPos = RoomLayout.HallRoute(transform.position, targetPos);

            // Раньше клиент двигался без поворота модели — с капсулой это было незаметно,
            // но с реальным гуманоидом (см. SceneBuilder.CreateCustomerPrefab) он бы скользил
            // лицом в одну сторону при любом направлении движения.
            var direction = targetPos - transform.position;
            direction.y = 0f;
            // Дошёл — разворачивается к стойке, а не стоит боком в сторону движения. На скамейке — лицом к трибуне.
            var facing = sitting ? Vector3.back : direction.sqrMagnitude > 0.0004f ? direction.normalized : Vector3.left;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(facing), 480f * Time.deltaTime);

            var before = transform.position;
            transform.position = Vector3.MoveTowards(before, targetPos, moveSpeed * Time.deltaTime);
            if (!Outside && transform.position != before) TrySlip();
            if (puddlesLeft > 0 && inside) DripPuddles(Vector3.Distance(before, transform.position));
        }

        // ---------- Падение на луже ----------

        /// <summary>Падают все, кроме грязнульки: она в своей стихии.</summary>
        private void TrySlip()
        {
            if (slipRest > 0f || animator == null || Archetype == CustomerArchetype.Baddie || !Puddle.Under(transform.position)) return;
            fallTimer = CharacterAnimator.FallSeconds;
            slipRest = SlipRest;
            animator.Seated = false;
            animator.Fall();
            Sfx.Play(Sound.Slip);
            if (State != CustomerState.Leaving) Patience = Mathf.Max(3f, Patience - SlipPatience);
            followUp = "";
        }

        private void Lie()
        {
            float before = CharacterAnimator.FallSeconds - fallTimer;
            fallTimer -= Time.deltaTime;
            float now = CharacterAnimator.FallSeconds - fallTimer;
            const float splat = CharacterAnimator.SplatAt, dizzy = splat + 0.35f;
            if (before < splat && now >= splat) Sfx.Play(Sound.Splat);
            if (before >= dizzy || now < dizzy) return;
            Sfx.Play(Sound.Dizzy);
            DizzyStars.Show(animator.Head, CharacterAnimator.RiseAt + 0.3f - now);
            if (!mirror) SetPhrase(ContentDatabase.RandomDialogueLine("slip"), 3f);
        }

        // ---------- Грязнулька ----------

        /// <summary>Она в зале (вошла и ещё не уходит) — у парней терпение не тает.</summary>
        private static bool BaddieInHall
        {
            get
            {
                foreach (var c in ActiveList)
                    if (c.Archetype == CustomerArchetype.Baddie && c.passedDoor && c.State != CustomerState.Leaving) return true;
                return false;
            }
        }

        private void EnterAsBaddie()
        {
            GameManager.Instance.Announce("👖 Обнаружена грязнулька. Вызван клининг. Клининг попросил её номер.");
            // Первая — прямо на коврик: вход пачкается раньше всего.
            Puddle.Drop(RoomLayout.DoormatCenter, GameManager.Instance.PremisesBuilt < RoomLayout.RepairLevel ? 0.042f : 0.018f);
            puddlesLeft--;
            puddleDistance = 0f;
            var guys = new List<Customer>();
            foreach (var c in ActiveList)
            {
                // Бабушке есть что вспомнить. Той, что уже у окна, не до этого: она вспоминает заказ.
                if (c.Archetype == CustomerArchetype.Babka && c.State == CustomerState.Queue && c.passedDoor)
                    c.SetPhrase(ContentDatabase.RandomDialogueLine("baddie_babka"), 4f);
                if (!c.Female && c.State != CustomerState.Leaving && c.passedDoor) guys.Add(c);
            }
            if (guys.Count == 0) return;
            var guy = guys[Random.Range(0, guys.Count)];
            guy.SetPhrase(ContentDatabase.RandomDialogueLine("baddie_guy_says"), 3f);
            guy.followUp = ContentDatabase.RandomDialogueLine("baddie_guy_does");
        }

        private void DripPuddles(float moved)
        {
            puddleDistance += moved;
            // Ближе к двери всё закрыто ковриком, там лужа уже есть.
            if (puddleDistance < PuddleStep || transform.position.x > RoomLayout.RoomWidth - 2.4f) return;
            puddleDistance = 0f;
            puddlesLeft--;
            Puddle.Drop(transform.position);
        }

        /// <summary>Парни приходят в себя: каждый разом вспоминает, что стоял в очереди.</summary>
        private void LeaveAsBaddie()
        {
            if (BaddieInHall) return; // осталась ещё одна
            bool noticed = false;
            foreach (var c in ActiveList)
            {
                if (c.Female || c.State != CustomerState.AtWindow) continue;
                c.Patience = Mathf.Max(3f, c.Patience - 5f);
                noticed = true;
            }
            if (noticed) GameManager.Instance.Announce("💔 Она ушла. Парни вспомнили, что злятся.", "warn");
        }

        /// <summary>Чаевые за скорость получает тот, кто выдал.</summary>
        public void TipFor(IWorker employee)
        {
            if (Archetype != CustomerArchetype.Baddie || windowTimer > TipSeconds) return;
            employee.GrantSpeedBuff(20f);
            employee.Tell("⚡ Грязнулька оставила энергетик за скорость.", "good");
        }

        /// <summary>Попал под луч MONDEO: был клиент — стал товар.</summary>
        public void Vanish()
        {
            if (OrderBox != null) OrderBox.OrderedBy = null;
            AssignedWindow?.ClearCustomer(this);
            State = CustomerState.Leaving; // мини-игры закрываются сами, см. MinigameController.Update
            if (Archetype == CustomerArchetype.Baddie) LeaveAsBaddie();
            Destroy(gameObject);
        }

        public const int MaxWrongs = 2;

        /// <summary>Крокодил: сотрудник назвал товар.</summary>
        public void HearGuess(IWorker who, bool correct)
        {
            if (State != CustomerState.AtWindow || Guessed) return; // ушла или уже угадал напарник
            if (correct)
            {
                Guessed = true;
                who.Tell("🧓 Угадал! Бабушка довольна.", "good");
                return;
            }
            Wrongs++;
            ApplyPatiencePenalty(6f * who.Character.mistakeMultiplier);
            if (Wrongs < MaxWrongs) return;
            GameManager.Instance.AddRating(-0.1f);
            GameManager.Instance.Announce("🧓 Бабушка ушла вспоминать. −0.1 ★", "bad");
            LeaveWithoutOrder();
        }

        /// <summary>Глаз Бога: сотрудник выбрал профиль.</summary>
        public void HearProfile(IWorker who, bool correct)
        {
            if (State != CustomerState.AtWindow || !NeedsCode || CodeFixed) return;
            if (correct)
            {
                CodeFixed = true;
                who.Tell("👁 Пробит. Код восстановлен. Как в старые добрые.", "good");
                return;
            }
            ApplyPatiencePenalty(5f * who.Character.mistakeMultiplier);
            who.Tell("Не тот профиль. Очередь агрится.", "warn");
        }

        /// <summary>Неверный ответ подъедает терпение.</summary>
        private void ApplyPatiencePenalty(float amount)
        {
            Patience -= amount;
            SawMistake = true;
        }

        /// <summary>Клиент уходит, не получив заказ (например, бабушка не угадала товар дважды).</summary>
        public void LeaveWithoutOrder(string category = "babka_leave")
        {
            if (OrderBox != null) OrderBox.OrderedBy = null;
            AssignedWindow?.ClearCustomer(this);
            SetPhrase(ContentDatabase.RandomDialogueLine(category, Archetype.ToDbName()), 2.5f);
            Leave();
        }

        /// <summary>Вызывается WindowStation-ом после успешной выдачи заказа.</summary>
        public void CompleteOrderAndLeave()
        {
            AssignedWindow?.ClearCustomer(this);
            if (Guest != EventGuest.None) GameManager.Instance.Events.GuestLeft(this, served: true);

            if (Archetype == CustomerArchetype.Shopaholic)
            {
                EnterFitting();
                return;
            }

            if (IsRelative)
            {
                SetPhrase(ContentDatabase.RandomDialogueLine("relative_happy"), 3f);
                Leave();
                return;
            }

            // MVP: 28% шанс зайти в примерочную даже для обычных/бабушек после выдачи.
            if (Archetype != CustomerArchetype.Baddie && Guest == EventGuest.None && Random.value < 0.28f)
            {
                EnterFitting();
                return;
            }

            SetPhrase(ContentDatabase.RandomDialogueLine("happy"), 2f);
            Leave();
        }

        private void EnterFitting()
        {
            State = CustomerState.Fitting;
            fitTimer = Archetype == CustomerArchetype.Shopaholic ? 4.0f : 2.6f;
            target = RoomLayout.FittingStandPosition + new Vector3(Random.Range(-0.7f, 0.7f), 0f, 0f);

            if (Archetype == CustomerArchetype.Shopaholic)
            {
                SetPhrase(ContentDatabase.RandomDialogueLine("shopaholic_fitting", "shopaholic"), 3f);
                GameManager.Instance.Announce("👗 Она пошла ВСЁ перемерять. Улыбайся [R], пока не поздно!", "warn");
            }
            else
            {
                SetPhrase(ContentDatabase.RandomDialogueLine("fitting"), 3f);
            }
        }

        private void ResolveFitting()
        {
            bool playerSmiling = Crew.AnySmiling;

            if (Archetype == CustomerArchetype.Shopaholic)
            {
                int n = 4 + Random.Range(0, 3);
                for (int i = 0; i < n; i++)
                    ReturnSpawner.Instance.SpawnReturn();

                SetPhrase(ContentDatabase.RandomDialogueLine("shopaholic_return", "shopaholic"), 2.5f);
                if (playerSmiling)
                    GameManager.Instance.Announce(Loc.F("😁 Вскрыла {0} коробок. Но вы улыбались — рейтинг спасён!", n), "good");
                else
                {
                    GameManager.Instance.AddRating(-0.3f);
                    GameManager.Instance.Announce(Loc.F("📦×{0} Вскрыла всё, вернула всё. Вы не улыбались. −0.3 ★", n), "bad");
                }
            }
            else
            {
                ReturnSpawner.Instance.SpawnReturn();
                SetPhrase(ContentDatabase.RandomDialogueLine("fitting_return"), 2f);
                GameManager.Instance.Announce("📦 Возврат на стойке. Кто-то «просто глянул».", "warn");
            }

            Leave();
        }

        private void LeaveAngry()
        {
            SetPhrase(ContentDatabase.RandomDialogueLine("angry"), 2.5f);
            Sfx.Play(Sound.Angry);
            GameManager.Instance.RecordAngryCustomer();
            if (OrderBox != null) OrderBox.OrderedBy = null;

            if (GameManager.Instance.MatUpgrade && Random.value < 0.5f)
            {
                GameManager.Instance.AddRating(0.05f);
                GameManager.Instance.Announce("🗣 Вы ответили. [цензура]. Клиент проникся уважением. +0.05 ★", "good");
            }
            else
            {
                GameManager.Instance.AddRating(-0.2f);
                if (GameManager.Instance.MatUpgrade)
                    GameManager.Instance.Fine(40f, "Жалоба на лексику сотрудника");
                GameManager.Instance.Announce("😡 Клиент ушёл злой. Рейтинг падает.", "bad");
            }

            AssignedWindow?.ClearCustomer(this);
            if (Guest != EventGuest.None) GameManager.Instance.Events.GuestLeft(this, served: false);
            Leave();
            GameManager.Instance.Events.Signal(ShiftSignal.Angry);
        }

        private void Leave()
        {
            State = CustomerState.Leaving;
            if (Archetype == CustomerArchetype.Baddie) LeaveAsBaddie();
            passedDoor = false;
            target = RoomLayout.DoorFront;
        }

        /// <summary>Ещё договаривает последнюю реплику (в том числе по пути к двери).</summary>
        public bool IsTalking => overridePhraseTimer > 0f;

        /// <summary>Текст в пузыре над головой — читается GameUI.</summary>
        public string CurrentBubble()
        {
            if (overridePhraseTimer > 0f) return overridePhrase;

            if (State == CustomerState.AtWindow)
            {
                if (Archetype == CustomerArchetype.Babka && !Guessed) return babkaPhrase;
                if (NeedsCode && !CodeFixed) return noCodePhrase;
                if (OrderBox != null)
                {
                    if (OrderBox.AssignedCell != null) return Loc.F("Ячейка {0}", OrderBox.AssignedCell.Label);
                    if (OrderBox.State == BoxState.Carried) return "Уже несут!";
                }
            }

            return "…";
        }

        public bool BubbleIsAlert()
        {
            return (NeedsCode && !CodeFixed) || (Archetype == CustomerArchetype.Babka && !Guessed);
        }

        // ---------- Кооператив ----------

        private const byte NoWindow = 255;
        private const float CatchUp = 0.12f;     // чуть длиннее паузы между пакетами
        private const float TeleportFrom = 4f;

        [System.Flags]
        private enum Doing : byte { Outside = 1, Seated = 2, Fallen = 4 }

        private bool mirror; // копия клиента хоста, сама ничего не решает
        private Vector3 stepFrom, stepTo;
        private float yawFrom, yawTo, stepProgress = 1f;

        /// <summary>Кто это и что ему нужно: меняется редко.</summary>
        public void Store(BinaryWriter writer)
        {
            writer.Write((byte)Model);
            writer.Write((byte)outfit);
            writer.Write(lookSeed);
            writer.Write(Female);
            writer.Write((byte)Archetype);
            writer.Write((byte)Guest);
            writer.Write(IsRelative);
            writer.Write(NeedsCode);
            writer.Write(Item.name ?? "");
            writer.Write(noCodePhrase);
            writer.Write(babkaPhrase);
            writer.Write(MaxPatience);

            writer.Write((byte)State);
            writer.Write(AssignedWindow != null && AssignedWindow.CurrentCustomer == this ? (byte)AssignedWindow.Number : NoWindow);
            writer.Write(OrderBox != null && OrderBox.OrderedBy == this ? OrderBox.Id : 0); // ушёл ни с чем — коробку мог заказать уже другой
            writer.Write(Guessed);
            writer.Write(CodeFixed);
            writer.Write((byte)Wrongs);
            writer.Write(IsTalking ? overridePhrase : "");
        }

        /// <summary>Номер модели прочитан раньше: по нему клиента создали.</summary>
        public void Follow(int id, BinaryReader reader)
        {
            bool fresh = !mirror;
            mirror = true;
            Id = id;
            outfit = reader.ReadByte() % CustomerColors.Names.Length;
            ColorName = CustomerColors.Names[outfit];
            lookSeed = reader.ReadInt32();
            Female = reader.ReadBoolean();
            Archetype = (CustomerArchetype)reader.ReadByte();
            Guest = (EventGuest)reader.ReadByte();
            IsRelative = reader.ReadBoolean();
            NeedsCode = reader.ReadBoolean();
            Item = ContentDatabase.GetBabkaItem(reader.ReadString());
            noCodePhrase = reader.ReadString();
            babkaPhrase = reader.ReadString();
            MaxPatience = Mathf.Max(1f, reader.ReadSingle());
            if (fresh)
            {
                Patience = MaxPatience;
                Dress();
                if (Guest != EventGuest.None) DressAsGuest();
            }

            State = (CustomerState)reader.ReadByte();
            var window = WindowStation.ByNumber(reader.ReadByte());
            if (window != AssignedWindow)
            {
                if (AssignedWindow != null) AssignedWindow.ClearCustomer(this);
                AssignedWindow = window;
            }
            if (window != null) window.AssignCustomer(this);

            var order = Box.Find(reader.ReadInt32());
            if (order != OrderBox && OrderBox != null && OrderBox.OrderedBy == this) OrderBox.OrderedBy = null;
            OrderBox = order;
            if (order != null) order.OrderedBy = this;

            Guessed = reader.ReadBoolean();
            CodeFixed = reader.ReadBoolean();
            Wrongs = reader.ReadByte();
            overridePhrase = reader.ReadString();
            overridePhraseTimer = overridePhrase.Length > 0 ? 1f : 0f; // замолчит, когда скажет хост
        }

        /// <summary>Где он сейчас и сколько ещё терпит: меняется постоянно, поэтому коротко.</summary>
        public void StoreSteps(BinaryWriter writer)
        {
            var at = transform.position;
            writer.Write((short)Mathf.RoundToInt(at.x * 100f));
            writer.Write((short)Mathf.RoundToInt(at.y * 100f));
            writer.Write((short)Mathf.RoundToInt(at.z * 100f));
            writer.Write((byte)(Mathf.RoundToInt(transform.eulerAngles.y / 360f * 256f) & 255));
            writer.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(Patience / MaxPatience) * 255f));
            writer.Write((byte)((Outside ? Doing.Outside : 0) | (animator != null && animator.Seated ? Doing.Seated : 0) | (Fallen ? Doing.Fallen : 0)));
        }

        public void FollowSteps(BinaryReader reader)
        {
            stepTo = new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) / 100f;
            yawTo = reader.ReadByte() / 256f * 360f;
            Patience = reader.ReadByte() / 255f * MaxPatience;
            var doing = (Doing)reader.ReadByte();

            bool outside = (doing & Doing.Outside) != 0;
            if (Outside && !outside) Sfx.Play(Sound.Bell, 0.5f);
            Outside = outside;
            if (animator != null) animator.Seated = (doing & Doing.Seated) != 0;
            if ((doing & Doing.Fallen) != 0 && !Fallen && animator != null)
            {
                fallTimer = CharacterAnimator.FallSeconds;
                animator.Fall();
                Sfx.Play(Sound.Slip);
            }

            stepFrom = transform.position;
            yawFrom = transform.eulerAngles.y;
            stepProgress = (stepTo - stepFrom).sqrMagnitude < TeleportFrom * TeleportFrom ? 0f : 1f;
            if (stepProgress >= 1f) PlaceStep();
        }

        private void Mirror()
        {
            if (Fallen) Lie();
            if (stepProgress >= 1f) return;
            stepProgress = Mathf.Min(1f, stepProgress + Time.unscaledDeltaTime / CatchUp);
            PlaceStep();
        }

        private void PlaceStep()
        {
            transform.position = Vector3.Lerp(stepFrom, stepTo, stepProgress);
            transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(yawFrom, yawTo, stepProgress), 0f);
        }

        /// <summary>Убрать без последствий: у хоста его больше нет или началась новая смена.</summary>
        public void Dissolve()
        {
            if (AssignedWindow != null) AssignedWindow.ClearCustomer(this);
            if (OrderBox != null && OrderBox.OrderedBy == this) OrderBox.OrderedBy = null;
            Id = 0;
            Destroy(gameObject);
        }
    }
}
