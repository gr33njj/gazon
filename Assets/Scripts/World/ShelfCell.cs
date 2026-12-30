using System.Collections.Generic;
using Gazon.Core;
using Gazon.Interaction;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Одна ячейка стеллажа (в MVP — 3 стеллажа x 8 ячеек = 24 штуки, метки вида "А3").</summary>
    // BoxCollider (не abstract Collider — иначе Unity не сможет добавить его автоматически) нужен,
    // чтобы Physics.Raycast из PlayerInteraction видел эту ячейку.
    [RequireComponent(typeof(BoxCollider))]
    public class ShelfCell : MonoBehaviour, IInteractable
    {
        private static readonly List<ShelfCell> AllCells = new List<ShelfCell>();

        [SerializeField] private string label = "A1";
        [SerializeField] private Box currentBox;
        private bool reserved;

        public static int Total => AllCells.Count - (urnCell != null ? 1 : 0);

        private static ShelfCell urnCell; // здесь стоит Саша (событие 14-го дня)
        private static GameObject urn;

        public string Label => Loc.Cell(label);
        /// <summary>Для сообщений: у напарника может быть другой язык.</summary>
        public Phrase Name => Phrase.Cell(label);
        /// <summary>Название без перевода: по нему ячейку находят на другом компьютере.</summary>
        public string Key => label;

        public static ShelfCell Find(string key)
        {
            foreach (var cell in AllCells)
                if (cell.label == key) return cell;
            return null;
        }

        /// <summary>Гость: на полке коробка или к ней её ещё несут.</summary>
        public void Follow(Box box, bool onShelf)
        {
            currentBox = onShelf ? box : null;
            reserved = !onShelf;
        }

        public static string UrnKey => urnCell != null ? urnCell.label : "";

        /// <summary>Гость: Саша стоит там же, где у хоста.</summary>
        public static void FollowUrn(string key)
        {
            if (key == UrnKey) return;
            RemoveUrn();
            var cell = Find(key);
            if (cell != null) PutUrn(cell);
        }

        private static void PutUrn(ShelfCell cell)
        {
            urnCell = cell;
            cell.reserved = true;
            urn = Urn.Create(cell.transform.position);
        }
        public Box CurrentBox => currentBox;

        private void OnEnable() => AllCells.Add(this);
        private void OnDisable() => AllCells.Remove(this);

        private const float StorageChance = 0.08f;
        private bool InStorage => transform.position.z < 0f;

        // Списки общие: коробки на приёмке спрашивают о месте каждый кадр.
        private static readonly List<ShelfCell> hall = new List<ShelfCell>(), storage = new List<ShelfCell>();

        /// <summary>MVP: freeCell() — случайная свободная и незарезервированная ячейка. На склад за стеной
        /// идёт редкая коробка, пока в зале есть место: до него дальше, и при делёжке поровну заработок падал.</summary>
        public static ShelfCell FindFreeCell()
        {
            hall.Clear();
            storage.Clear();
            foreach (var cell in AllCells)
                if (cell.currentBox == null && !cell.reserved)
                    (cell.InStorage ? storage : hall).Add(cell);

            bool far = storage.Count > 0 && (hall.Count == 0 || Random.value < StorageChance);
            var free = far ? storage : hall;
            return free.Count == 0 ? null : free[Random.Range(0, free.Count)];
        }

        /// <summary>Урна занимает ячейку навсегда. Свободной нет — подождёт, вызывающий спросит ещё раз.</summary>
        public static bool PlaceUrn()
        {
            if (urnCell != null) return true;
            foreach (var cell in AllCells)
            {
                if (cell.InStorage || cell.currentBox != null || cell.reserved) continue;
                PutUrn(cell);
                return true;
            }
            return false;
        }

        private static void RemoveUrn()
        {
            if (urn != null) Destroy(urn);
            urn = null;
            urnCell = null;
        }

        public void Reserve()
        {
            reserved = true;
        }

        public void Release()
        {
            reserved = false;
            currentBox = null;
        }

        /// <summary>Положить коробку сразу в ячейку, без рук (луч MONDEO).</summary>
        public void Accept(Box box)
        {
            currentBox = box;
            reserved = false;
            if (box.PlaceOnShelf(this)) PayForShelving(box);
        }

        private static void PayForShelving(Box box)
        {
            if (box.IsPerson) return;
            GameManager.Instance.EarnPay(10f);
            GameManager.Instance.Events.Signal(ShiftSignal.Shelved);
            // MVP: помятая (fragile+dented) коробка при укладке — штраф 20₽ "спасибо курьеру".
            if (box.IsDented && !GameManager.Instance.TryForgiveDent())
                GameManager.Instance.Fine(20f, "Помятая коробка (спасибо курьеру)");
        }

        public static void ResetForShift(bool keepShelves)
        {
            if (!keepShelves) RemoveUrn();
            foreach (var cell in AllCells)
            {
                cell.reserved = cell == urnCell;
                if (!keepShelves) cell.currentBox = null;
            }
        }

        public string GetPrompt(PlayerInteraction player)
        {
            var box = player.CarriedBox;
            if (this == urnCell) return box == null ? "Поздороваться с Сашей" : string.Empty;
            // Коллайдер ячейки целиком закрывает коробку, луч игрока до неё не доходит —
            // поэтому с пустыми руками ячейка отвечает за свою коробку.
            if (box == null) return currentBox != null ? currentBox.GetPrompt(player) : string.Empty;
            if (box.AssignedCell == this) return Loc.F("Положить в ячейку {0}", Label);
            return string.Empty;
        }

        public void Interact(PlayerInteraction player)
        {
            var box = player.CarriedBox;
            if (this == urnCell)
            {
                GameManager.Instance.Toast("⚱ Саша промолчал. На смене он был такой же.");
                return;
            }
            if (box == null)
            {
                if (currentBox != null) currentBox.Interact(player);
                return;
            }
            if (box.AssignedCell != this) return;

            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Shelve);
            else Shelve(player);
        }

        /// <summary>Положить то, что в руках, туда, куда оно едет.</summary>
        public static void Shelve(IWorker who)
        {
            var box = who.CarriedBox;
            if (box == null || box.AssignedCell == null) return;
            who.DropCarriedBox();
            box.AssignedCell.Accept(box); // вернул на место отменённый заказ — второй раз за приёмку не платят
        }
    }
}
