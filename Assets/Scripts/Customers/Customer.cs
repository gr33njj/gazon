using System.Collections.Generic;
using Gazon.Core;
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

            animator = GetComponent<CharacterAnimator>();
            var look = GetComponent<CharacterLook>();
            if (look != null)
            {
                if (archetype == CustomerArchetype.Babka || archetype == CustomerArchetype.Baddie) look.DressTop(color);
                else look.Dress(color);
            }
            if (animator != null && archetype == CustomerArchetype.Babka) animator.Stoop = 26f;
            if (archetype == CustomerArchetype.Baddie) puddlesLeft = GameManager.Instance.Premises.puddles;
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
            if (guest == EventGuest.Grandpa)
            {
                GetComponent<CharacterLook>().TurnGrey();
                animator.Stoop = 16f;
            }
            animator.Holding = true;
            HeldItem.Give(this, guest);
            GameManager.Instance.Events.GuestArrived(this);
        }

        private void SetPhrase(string phrase, float seconds)
        {
            overridePhrase = GameManager.Instance.Events.Quiet ? "…" : phrase;
            overridePhraseTimer = seconds;
        }

        private void Update()
        {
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
            SetPhrase(ContentDatabase.RandomDialogueLine("slip"), 3f);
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
            GameManager.Instance.Toast("👖 Обнаружена грязнулька. Вызван клининг. Клининг попросил её номер.");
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
            if (noticed) GameManager.Instance.Toast("💔 Она ушла. Парни вспомнили, что злятся.", "warn");
        }

        /// <summary>Чаевые за скорость получает тот, кто выдал.</summary>
        public void TipFor(PlayerBuffs employee)
        {
            if (Archetype != CustomerArchetype.Baddie || windowTimer > TipSeconds || employee == null) return;
            employee.GrantSpeedBuff(20f);
            GameManager.Instance.Toast("⚡ Грязнулька оставила энергетик за скорость.", "good");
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

        /// <summary>Для мини-игр (крокодил/глаз бога) — неверный ответ подъедает терпение.</summary>
        public void ApplyPatiencePenalty(float amount)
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
                GameManager.Instance.Toast("👗 Она пошла ВСЁ перемерять. Улыбайся [R], пока не поздно!", "warn");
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
                    GameManager.Instance.Toast(Loc.F("😁 Вскрыла {0} коробок. Но вы улыбались — рейтинг спасён!", n), "good");
                else
                {
                    GameManager.Instance.AddRating(-0.3f);
                    GameManager.Instance.Toast(Loc.F("📦×{0} Вскрыла всё, вернула всё. Вы не улыбались. −0.3 ★", n), "bad");
                }
            }
            else
            {
                ReturnSpawner.Instance.SpawnReturn();
                SetPhrase(ContentDatabase.RandomDialogueLine("fitting_return"), 2f);
                GameManager.Instance.Toast("📦 Возврат на стойке. Кто-то «просто глянул».", "warn");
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
                GameManager.Instance.Toast("🗣 Вы ответили. [цензура]. Клиент проникся уважением. +0.05 ★", "good");
            }
            else
            {
                GameManager.Instance.AddRating(-0.2f);
                if (GameManager.Instance.MatUpgrade)
                    GameManager.Instance.Fine(40f, "Жалоба на лексику сотрудника");
                GameManager.Instance.Toast("😡 Клиент ушёл злой. Рейтинг падает.", "bad");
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
    }
}
