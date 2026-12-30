using System.Collections.Generic;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Interaction;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Окно выдачи (в MVP их 2). Без коробки в руках — можно поиграть в крокодила/пробить в
    /// «Глазе Бога». С коробкой заказа — либо сначала «Глаз Бога» (если код не восстановлен),
    /// либо попытка выдачи (30% шанс QTE, см. MinigameController).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WindowStation : MonoBehaviour, IInteractable
    {
        private static readonly List<WindowStation> AllWindows = new List<WindowStation>();

        [SerializeField] private Transform customerStandPoint;

        public static List<WindowStation> All => AllWindows;

        public Customer CurrentCustomer { get; private set; }
        public Transform CustomerStandPoint => customerStandPoint != null ? customerStandPoint : transform;
        public bool IsFree => CurrentCustomer == null;

        private void OnEnable() => AllWindows.Add(this);
        private void OnDisable() => AllWindows.Remove(this);

        /// <summary>Номер окна по его месту: порядок в списке на разных компьютерах может отличаться.</summary>
        public int Number
        {
            get
            {
                int nearest = 0;
                for (int i = 1; i < RoomLayout.WindowZ.Length; i++)
                    if (Mathf.Abs(transform.position.z - RoomLayout.WindowZ[i]) < Mathf.Abs(transform.position.z - RoomLayout.WindowZ[nearest])) nearest = i;
                return nearest;
            }
        }

        public static WindowStation ByNumber(int number)
        {
            foreach (var window in AllWindows)
                if (window.Number == number) return window;
            return null;
        }

        public static WindowStation FindFreeWindow()
        {
            foreach (var window in AllWindows)
                if (window.IsFree)
                    return window;
            return null;
        }

        public void AssignCustomer(Customer customer)
        {
            CurrentCustomer = customer;
        }

        public void ClearCustomer(Customer customer)
        {
            if (CurrentCustomer == customer) CurrentCustomer = null;
        }

        public string GetPrompt(PlayerInteraction player)
        {
            if (CurrentCustomer == null) return string.Empty;
            var box = player.CarriedBox;

            if (box == null)
            {
                if (CurrentCustomer.Archetype == CustomerArchetype.Babka && !CurrentCustomer.Guessed)
                    return "Играть в «крокодила» с бабушкой";
                if (CurrentCustomer.NeedsCode && !CurrentCustomer.CodeFixed)
                    return "Пробить в «Глазе Бога»";
                return string.Empty;
            }

            if (CurrentCustomer.OrderBox != box) return string.Empty;

            if (CurrentCustomer.NeedsCode && !CurrentCustomer.CodeFixed)
                return "Пробить в «Глазе Бога»";

            return "Выдать заказ";
        }

        public void Interact(PlayerInteraction player)
        {
            if (CurrentCustomer == null) return;
            var box = player.CarriedBox;
            var events = GameManager.Instance.Events;
            events.Signal(ShiftSignal.Spoke);

            if (box == null)
            {
                if (CurrentCustomer.Archetype == CustomerArchetype.Babka && !CurrentCustomer.Guessed)
                {
                    MinigameController.Instance.StartBabka(CurrentCustomer);
                    return;
                }
                if (CurrentCustomer.NeedsCode && !CurrentCustomer.CodeFixed)
                {
                    MinigameController.Instance.StartEye(CurrentCustomer);
                    return;
                }
                return;
            }

            if (CurrentCustomer.OrderBox != box) return;

            if (CurrentCustomer.NeedsCode && !CurrentCustomer.CodeFixed)
            {
                MinigameController.Instance.StartEye(CurrentCustomer);
                return;
            }

            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Serve, Number);
            else Serve(player);
        }

        /// <summary>Сотрудник стоит у окна с нужной коробкой.</summary>
        public void Serve(IWorker who)
        {
            if (!CanServe(who)) return;
            // MVP: attemptHandOver — 30% шанс QTE перед выдачей.
            // При блогере — всегда: он за этим и пришёл. Со сломанным сканером — первые три.
            if (GameManager.Instance.Events.TakeManualHandOver() || CurrentCustomer.Guest == EventGuest.Blogger || Random.value < 0.3f)
                who.StartQte(this);
            else
                CompleteHandOver(who);
        }

        private bool CanServe(IWorker who) => CurrentCustomer != null && who.CarriedBox != null && CurrentCustomer.OrderBox == who.CarriedBox
            && (!CurrentCustomer.NeedsCode || CurrentCustomer.CodeFixed);

        /// <summary>Сотрудник нажал клавишу вовремя (или нет).</summary>
        public void FinishQte(IWorker who, bool ok)
        {
            if (!CanServe(who)) return;
            if (ok) who.Tell("🎯 Идеальная выдача!", "good");
            else
            {
                CurrentCustomer.SawMistake = true;
                GameManager.Instance.Fine(30f * who.Character.mistakeMultiplier, "Помятая коробка при выдаче");
            }
            CompleteHandOver(who);
        }

        private void CompleteHandOver(IWorker who)
        {
            var customer = CurrentCustomer;
            var box = who.CarriedBox;
            bool noticedEmpty = box.IsEmptied && Random.value < 0.15f;
            box.HandOver();
            customer.TipFor(who);
            who.DropCarriedBox(destroyBox: true);
            float pay = GameManager.Instance.EarnPay(50f);
            GameManager.Instance.RecordServed();
            who.Tell(Phrase.F("✅ Выдано! +{0} ₽", pay));
            customer.CompleteOrderAndLeave();
            if (box.IsPerson)
            {
                GameManager.Instance.Earn(200f);
                GameManager.Instance.Announce(Phrase.F("🎁 Посетитель выдан родным. Благодарность +{0} ₽", 200), "good");
            }
            if (!noticedEmpty) return;
            ReturnSpawner.Instance.SpawnReturn();
            GameManager.Instance.Announce("📦 Клиент открыл коробку, а там пусто. Возврат. «Шо, уже не подарок?»", "warn");
        }
    }
}
