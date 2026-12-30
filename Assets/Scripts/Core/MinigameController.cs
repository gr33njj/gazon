using System.Collections.Generic;
using System.Linq;
using Gazon.Customers;
using Gazon.Net;
using Gazon.Player;
using Gazon.World;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Три мини-игры у окна выдачи: крокодил с бабушкой, «Глаз Бога» (без кода), QTE при выдаче.
    /// Одновременно активна максимум одна из каждого вида (как в MVP — глобальные babkaGame/eyeGame/qte).
    /// Состояние читается GameUI для рендера панелей и роутинга клавиш 1-3 / f-g-h-j-k-l.
    /// </summary>
    public class MinigameController : MonoBehaviour
    {
        public static MinigameController Instance { get; private set; }

        // --- Крокодил ---
        public Customer BabkaTarget { get; private set; }
        public List<BabkaItemData> BabkaOptions { get; private set; }
        public int BabkaCorrectIndex { get; private set; }
        public string BabkaFeedback { get; private set; } = "";

        // --- Глаз Бога ---
        public Customer EyeTarget { get; private set; }
        public List<(string name, bool correct)> EyeOptions { get; private set; }

        // --- QTE ---
        public Customer QteTarget { get; private set; }
        public Box QteBox { get; private set; }
        public WindowStation QteWindow { get; private set; }
        public string QteKey { get; private set; }
        public float QteElapsed { get; private set; }
        /// <summary>Зависит от сканера.</summary>
        public static float QteDuration => GameManager.Instance.Scanner.qteSeconds;

        // --- Тяжёлая коробка ---
        public Box LiftBox { get; private set; }
        public int LiftPresses { get; private set; }
        public float LiftElapsed { get; private set; }
        /// <summary>Зависит от персонажа.</summary>
        public static int LiftPressesNeeded => GameManager.Instance.Character.liftPresses;
        public const float LiftDuration = 3f;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            // Автозакрытие, если клиент ушёл из окна, пока была открыта панель (см. MVP: c.state!=='window'), или его уже выручил напарник.
            if (InputLock.BabkaOpen && (BabkaTarget == null || BabkaTarget.State != CustomerState.AtWindow || BabkaTarget.Guessed)) CloseBabka();
            if (InputLock.EyeOpen && (EyeTarget == null || EyeTarget.State != CustomerState.AtWindow || EyeTarget.CodeFixed)) CloseEye();

            if (InputLock.LiftOpen) UpdateLift();

            if (InputLock.QteOpen)
            {
                if (QteTarget == null || QteTarget.State != CustomerState.AtWindow)
                {
                    CancelQte();
                    return;
                }
                QteElapsed += Time.deltaTime;
                if (QteElapsed >= QteDuration) ResolveQte(false);
            }
        }

        // ---------- Крокодил ----------

        public void StartBabka(Customer customer)
        {
            if (BabkaTarget != null) return;
            BabkaTarget = customer;
            BabkaFeedback = "";

            var wrong = ContentDatabase.RandomBabkaItems(2, customer.Item);
            var options = new List<BabkaItemData> { customer.Item };
            options.AddRange(wrong);
            Shuffle(options);
            BabkaOptions = options;
            BabkaCorrectIndex = options.FindIndex(o => o.name == customer.Item.name);

            InputLock.BabkaOpen = true;
        }

        public void AnswerBabka(int index)
        {
            if (BabkaTarget == null) return;
            if (BabkaTarget.State != CustomerState.AtWindow) { CloseBabka(); return; }

            var customer = BabkaTarget;
            bool correct = index == BabkaCorrectIndex;
            if (Coop.IsGuest)
            {
                Errand.Ask(Errand.Verb.Babka, customer.Id, correct ? 1 : 0);
                if (!correct) customer.Wrongs++; // не ждать ответа хоста, чтобы показать «осталась одна»
            }
            else customer.HearGuess(PlayerInteraction.Instance, correct);

            if (correct || customer.Wrongs >= Customer.MaxWrongs) CloseBabka();
            else BabkaFeedback = "«Не-е-ет, не то…» (осталась 1 попытка)";
        }

        public void CloseBabka()
        {
            BabkaTarget = null;
            BabkaOptions = null;
            InputLock.BabkaOpen = false;
        }

        // ---------- Глаз Бога ----------

        public void StartEye(Customer customer)
        {
            if (EyeTarget != null) return;
            EyeTarget = customer;

            var others = CustomerColors.Names.Where(c => c != customer.ColorName)
                .OrderBy(_ => Random.value).Take(GameManager.Instance.Character.eyeOptions - 1).ToList();
            var opts = new List<(string, bool)> { (customer.ColorName, true) };
            foreach (var o in others) opts.Add((o, false));
            Shuffle(opts);
            EyeOptions = opts;

            InputLock.EyeOpen = true;
        }

        public void AnswerEye(int index)
        {
            if (EyeTarget == null) return;
            if (EyeTarget.State != CustomerState.AtWindow) { CloseEye(); return; }
            if (index < 0 || index >= EyeOptions.Count) return; // у Данила вариантов всего два

            bool correct = EyeOptions[index].correct;
            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Eye, EyeTarget.Id, correct ? 1 : 0);
            else EyeTarget.HearProfile(PlayerInteraction.Instance, correct);
            if (correct) CloseEye();
        }

        public void CloseEye()
        {
            EyeTarget = null;
            EyeOptions = null;
            InputLock.EyeOpen = false;
        }

        // ---------- QTE ----------

        private static readonly string[] QteKeys = { "f", "g", "h", "j", "k", "l" };

        public void StartQte(WindowStation window, Customer customer, Box box)
        {
            QteWindow = window;
            QteTarget = customer;
            QteBox = box;
            QteElapsed = 0f;
            QteKey = QteKeys[Random.Range(0, QteKeys.Length)];
            Sfx.Play(Sound.QteStart);
            InputLock.QteOpen = true;
        }

        public void ResolveQte(bool ok)
        {
            var window = QteWindow;
            var customer = QteTarget;
            CancelQte();

            if (customer == null || customer.State != CustomerState.AtWindow)
            {
                GameManager.Instance.Toast("Клиент уже ушёл. Коробка осталась.", "warn");
                return;
            }

            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Qte, window.Number, ok ? 1 : 0);
            else window.FinishQte(PlayerInteraction.Instance, ok);
        }

        private void CancelQte()
        {
            QteWindow = null;
            QteTarget = null;
            QteBox = null;
            InputLock.QteOpen = false;
        }

        // ---------- Тяжёлая коробка ----------

        public void StartLift(Box box)
        {
            LiftBox = box;
            LiftPresses = 0;
            LiftElapsed = 0f;
            Sfx.Play(Sound.QteStart);
            InputLock.LiftOpen = true;
        }

        public void PressLift()
        {
            if (LiftBox == null) return;
            LiftPresses++;
            Sfx.Play(Sound.Step);
            if (LiftPresses < LiftPressesNeeded) return;

            var box = LiftBox;
            CancelLift();
            GameManager.Instance.Events.Signal(ShiftSignal.Lifted);
            box.Take(PlayerInteraction.Instance);
        }

        private void UpdateLift()
        {
            if (LiftBox == null || !LiftBox.CanBeTaken) // пока пыжился, клиент ушёл или коробку унёс напарник
            {
                CancelLift();
                return;
            }
            LiftElapsed += Time.deltaTime;
            if (LiftElapsed < LiftDuration) return;
            CancelLift();
            GameManager.Instance.Events.Signal(ShiftSignal.LiftFailed);
            GameManager.Instance.Toast("🏋 Не поднял. Спина передаёт привет.", "warn");
        }

        private void CancelLift()
        {
            LiftBox = null;
            InputLock.LiftOpen = false;
        }

        public void CancelAll()
        {
            CancelLift();
            CloseBabka();
            CloseEye();
            CancelQte();
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
