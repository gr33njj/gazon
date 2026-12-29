using System.Collections.Generic;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Interaction;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    public enum BoxState
    {
        Dock,
        Carried,
        OnShelf,
        HandedOver,
        CounterReturn
    }

    /// <summary>
    /// Коробка. Жизненный цикл: Dock -> Carried -> OnShelf -> Carried -> HandedOver, либо
    /// CounterReturn -> Carried -> (обработана на столе возвратов). fragile/dented — см. DockSpawner.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))] // нужен коллайдер, чтобы Physics.Raycast из PlayerInteraction её видел
    public class Box : MonoBehaviour, IInteractable
    {
        private static readonly List<Box> AllBoxes = new List<Box>();

        [SerializeField] private BoxState state = BoxState.Dock;
        [SerializeField] private ShelfCell assignedCell;
        [SerializeField] private bool isFragile;
        [SerializeField] private bool isDented;
        [SerializeField] private bool isReturn;
        [SerializeField] private bool isHeavy;
        [SerializeField] private bool isLate; // срок — конец смены
        [SerializeField] private GameObject fragileSticker;
        [SerializeField] private GameObject heavySticker;
        [SerializeField] private Transform visual;
        [SerializeField] private Material[] skins; // разный картон и скотч, на игру не влияет
        [SerializeField] private Material[] rivalSkins; // то же для тех, кого уволили в VILBERIS

        private bool accepted;
        private Vector3 flightFrom;
        private Vector3 flightTo;
        private float flightTime = 1f;
        private float dockTimer;
        private bool dockFined;

        private const float DockFineInterval = 20f;
        private static float nextDockFine;

        public BoxState State => state;
        public ShelfCell AssignedCell => assignedCell;
        public Customer OrderedBy { get; set; }
        public bool IsFragile => isFragile;
        public bool IsDented => isDented;
        public bool IsReturn => isReturn;
        public bool IsHeavy => isHeavy;
        /// <summary>Данил уже вынул чехол и заклеил обратно.</summary>
        public bool IsEmptied { get; set; }
        /// <summary>Внутри посетитель, принятый лучом MONDEO.</summary>
        public bool IsPerson { get; private set; }

        private const float PersonWaitSeconds = 35f;
        private float personTimer;
        private Quaternion visualRotation;

        private void Awake()
        {
            // Чужих посылок на пункте не бывает: у каждого пункта свои.
            var own = GameManager.Instance != null && GameManager.Instance.Purple ? rivalSkins : skins;
            if (own == null || own.Length == 0 || visual == null) return;
            visual.GetComponentInChildren<Renderer>().sharedMaterial = own[Random.Range(0, own.Length)];
        }

        private void OnEnable() => AllBoxes.Add(this);
        private void OnDisable() => AllBoxes.Remove(this);

        public void SetCollider(bool on) => GetComponent<BoxCollider>().enabled = on;

        /// <summary>Перед сменой: приёмка, возвраты и коробка в руках пропадают; полки — по желанию.</summary>
        public static void ResetForShift(bool keepShelves)
        {
            nextDockFine = 0f;
            foreach (var box in AllBoxes.ToArray()) // копия: Destroy сразу убирает коробку из AllBoxes (OnDisable)
            {
                box.OrderedBy = null;
                if (!keepShelves || box.state != BoxState.OnShelf) Destroy(box.gameObject);
            }
        }

        private void Update()
        {
            UpdateFlight();
            UpdateCancelledOrder();
            UpdatePerson();

            // «Просрочена приёмка»: в MVP 35 сек и штраф за каждую коробку, из-за чего с 7–10-го дня смена шла в минус.
            // Теперь 60 сек (у Лёхи 75), не чаще штрафа в 20 сек, а пока полки забиты, время стоит.
            // Когда приехала поздняя поставка, срок у всех один — конец смены (см. GameManager.EndShift).
            if (state != BoxState.Dock || isLate) return;
            if (dockFined || ShelfCell.FindFreeCell() == null) return;
            dockTimer += Time.deltaTime;
            if (dockTimer > GameManager.Instance.Character.dockSeconds)
            {
                dockFined = true;
                if (Time.time < nextDockFine) return;
                nextDockFine = Time.time + DockFineInterval;
                GameManager.Instance.Fine(50f, "Просрочена приёмка");
            }
        }

        /// <summary>Вылет из газели по дуге — коробка приземляется в точку to.</summary>
        public void ThrowTo(Vector3 from, Vector3 to, float delay)
        {
            flightFrom = from;
            flightTo = to;
            flightTime = -delay;
            transform.position = from;
        }

        private void UpdateFlight()
        {
            if (flightTime >= 1f) return;
            if (state != BoxState.Dock) { flightTime = 1f; return; } // поймали на лету

            bool wasFlying = flightTime < 1f;
            flightTime += Time.deltaTime * 1.8f;
            float t = Mathf.Clamp01(flightTime);
            transform.position = Vector3.Lerp(flightFrom, flightTo, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.9f);
            transform.rotation = Quaternion.Euler(0f, 0f, (1f - t) * 360f);
            if (wasFlying && flightTime >= 1f) Sfx.Play(Sound.Place, isFragile ? 1f : 0.4f);
        }

        /// <summary>Клиент ушёл, пока его заказ несли к окну: возвращаем коробке ячейку,
        /// иначе её некуда деть и руки заняты до конца смены.</summary>
        private void UpdateCancelledOrder()
        {
            if (state != BoxState.Carried || isReturn || OrderedBy != null || assignedCell != null) return;
            var cell = ShelfCell.FindFreeCell();
            if (cell == null) return;
            cell.Reserve();
            assignedCell = cell;
            GameManager.Instance.Toast(Loc.F("📦 Клиент ушёл без заказа. Верни в ячейку {0}", cell.Label), "warn");
        }

        public void PutPersonInside()
        {
            IsPerson = true;
            if (visual != null) visualRotation = visual.localRotation;
        }

        /// <summary>Коробка изредка шевелится: внутри ищут розетку.</summary>
        private void UpdatePerson()
        {
            if (!IsPerson) return;
            personTimer += Time.deltaTime;
            if (visual == null) return;
            float shake = personTimer % 3f < 0.6f ? Mathf.Sin(personTimer * 40f) * 5f : 0f;
            visual.localRotation = visualRotation * Quaternion.Euler(0f, shake, shake * 0.5f);
        }

        /// <summary>Посетитель, который отсидел своё и ждёт родных.</summary>
        public static Box FindWaitingPerson()
        {
            foreach (var box in AllBoxes)
                if (box.IsPerson && box.state == BoxState.OnShelf && box.OrderedBy == null && box.personTimer > PersonWaitSeconds) return box;
            return null;
        }

        public static IEnumerable<Box> OnShelves()
        {
            foreach (var box in AllBoxes)
                if (box.state == BoxState.OnShelf) yield return box;
        }

        /// <summary>Есть ли уже коробка рядом с этой точкой (подбор места на приёмке и стойке).</summary>
        public static bool AnyNear(Vector3 point, float radius)
        {
            foreach (var box in AllBoxes)
            {
                if (box.state != BoxState.Dock && box.state != BoxState.CounterReturn) continue;
                var at = box.flightTime < 1f ? box.flightTo : box.transform.position;
                if ((at - point).sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        /// <summary>Для HUD: сколько коробок сейчас на приёмке (не разложено по полкам).</summary>
        public static int CountOnDock()
        {
            int n = 0;
            foreach (var box in AllBoxes)
                if (box.state == BoxState.Dock) n++;
            return n;
        }

        /// <summary>Приехала поздняя поставка: теперь всё, что лежит на приёмке, ждёт конца смены. Новые коробки от старых
        /// не отличить, и считать их порознь нельзя: разложил старую — а число на экране не изменилось.</summary>
        public static void MakeAllLate()
        {
            foreach (var box in AllBoxes)
                if (!box.accepted && !box.isReturn) box.isLate = true;
        }

        /// <summary>Сколько ещё разложить до конца смены.</summary>
        public static int CountLateLeft()
        {
            int n = 0;
            foreach (var box in AllBoxes)
                if (box.isLate && !box.accepted) n++;
            return n;
        }

        /// <summary>Сколько товара числится за складом: полки + приёмка + в руках (без возвратов).</summary>
        public static int CountInStock()
        {
            int n = 0;
            foreach (var box in AllBoxes)
                if (!box.isReturn && box.state != BoxState.HandedOver) n++;
            return n;
        }

        /// <summary>MVP: avail = G.boxes.filter(b => b.state==='shelf' && !b.orderedBy && !b.isReturn).</summary>
        public static Box FindAvailableOrderableBox()
        {
            var available = new List<Box>();
            foreach (var box in AllBoxes)
                if (box.state == BoxState.OnShelf && box.OrderedBy == null && !box.isReturn && !box.IsPerson)
                    available.Add(box);

            if (available.Count == 0) return null;
            return available[Random.Range(0, available.Count)];
        }

        public void PlaceOnDock()
        {
            state = BoxState.Dock;
            assignedCell = null;
            dockTimer = 0f;
            dockFined = false;
        }

        /// <summary>Уронили вместе с сотрудником.</summary>
        public void Dent()
        {
            if (isDented) return;
            isDented = true;
            Squash();
        }

        private void Squash()
        {
            if (visual != null) visual.localScale = Vector3.Scale(visual.localScale, new Vector3(1.06f, 0.78f, 0.96f));
        }

        /// <summary>Настраивает партию с докстанции — см. DockSpawner (30% хрупкое, 40% из них помятое).</summary>
        public void ConfigureDelivery(bool fragile, bool dented, bool heavy, bool late)
        {
            isHeavy = heavy;
            isLate = late;
            if (heavySticker != null) heavySticker.SetActive(heavy);
            isFragile = fragile;
            isDented = dented;
            if (fragileSticker != null) fragileSticker.SetActive(fragile && !heavy);
            if (dented) Squash();
        }

        /// <summary>Коробка появляется на столе возвратов (после примерочной) — не идёт на полку.</summary>
        public void PlaceAsCounterReturn()
        {
            isReturn = true;
            state = BoxState.CounterReturn;
        }

        public void PickUp(ShelfCell targetCell)
        {
            state = BoxState.Carried;
            assignedCell = targetCell;
        }

        /// <returns>true — коробка попала на полку впервые (за это платят), false — вернули отменённый заказ.</returns>
        public bool PlaceOnShelf(ShelfCell cell)
        {
            bool first = !accepted;
            accepted = true;
            state = BoxState.OnShelf;
            assignedCell = cell;
            var at = cell.transform.position;
            transform.position = new Vector3(at.x, RoomLayout.ShelfBoardY + RoomLayout.BoxSize.y / 2f, at.z);
            transform.rotation = Quaternion.identity;
            return first;
        }

        public void HandOver()
        {
            state = BoxState.HandedOver;
            if (OrderedBy != null) OrderedBy.OrderBox = null;
        }

        /// <summary>MVP: забрать с полки можно только если её ждёт клиент у окна, а бабушка —
        /// уже вспомнила, что заказывала (orderedBy.guessed).</summary>
        private bool CanTakeOrder => state == BoxState.OnShelf && OrderedBy != null
            && OrderedBy.State == CustomerState.AtWindow && OrderedBy.Guessed && !Cat.IsOn(this);

        public string GetPrompt(PlayerInteraction player)
        {
            if (player.CarriedBox != null) return string.Empty;

            switch (state)
            {
                case BoxState.Dock:
                    return isHeavy ? "Взять коробку (тяжёлая!)" : isFragile ? "Взять коробку (хрупкое!)" : "Взять коробку";
                case BoxState.OnShelf:
                    if (Cat.IsOn(this)) return Cat.Prompt;
                    if (!CanTakeOrder) return string.Empty;
                    return Loc.F(IsPerson ? "Взять посетителя ({0})" : "Взять заказ ({0})", assignedCell.Label);
                case BoxState.CounterReturn:
                    return "Взять возврат";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Можно ли прямо сейчас взять коробку в руки (проверяется и во время подъёма тяжёлой).</summary>
        public bool CanBeTaken => state == BoxState.CounterReturn || CanTakeOrder
            || (state == BoxState.Dock && ShelfCell.FindFreeCell() != null);

        public void Interact(PlayerInteraction player)
        {
            if (Cat.IsOn(this))
            {
                Cat.Pet(player.GetComponent<PlayerBuffs>());
                return;
            }
            if (!CanBeTaken)
            {
                if (state == BoxState.Dock)
                    GameManager.Instance.Toast("Стеллажи забиты! Освободи ячейки.", "warn");
                return;
            }
            if (isHeavy) MinigameController.Instance.StartLift(this, player);
            else Take(player);
        }

        /// <summary>Коробка уходит в руки. Для тяжёлой вызывается после удачного подъёма (MinigameController).</summary>
        public void Take(PlayerInteraction player)
        {
            if (!CanBeTaken) return;
            ShelfCell target = null;
            if (state == BoxState.Dock)
            {
                target = ShelfCell.FindFreeCell();
                target.Reserve();
            }
            else if (state == BoxState.OnShelf)
            {
                assignedCell.Release();
            }
            PickUp(target);
            player.PickUpBox(this);
        }
    }
}
