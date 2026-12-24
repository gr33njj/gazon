using System.Collections.Generic;
using Gazon.Core;
using Gazon.Interaction;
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

        public static int Total => AllCells.Count;

        public string Label => Loc.Cell(label);
        public Box CurrentBox => currentBox;

        private void OnEnable() => AllCells.Add(this);
        private void OnDisable() => AllCells.Remove(this);

        private const float StorageChance = 0.08f;
        private bool InStorage => transform.position.z < 0f;

        /// <summary>MVP: freeCell() — случайная свободная и незарезервированная ячейка. На склад за стеной
        /// идёт редкая коробка, пока в зале есть место: до него дальше, и при делёжке поровну заработок падал.</summary>
        public static ShelfCell FindFreeCell()
        {
            List<ShelfCell> hall = new List<ShelfCell>(), storage = new List<ShelfCell>();
            foreach (var cell in AllCells)
                if (cell.currentBox == null && !cell.reserved)
                    (cell.InStorage ? storage : hall).Add(cell);

            bool far = storage.Count > 0 && (hall.Count == 0 || Random.value < StorageChance);
            var free = far ? storage : hall;
            return free.Count == 0 ? null : free[Random.Range(0, free.Count)];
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
            // MVP: помятая (fragile+dented) коробка при укладке — штраф 20₽ "спасибо курьеру".
            if (box.IsDented && !GameManager.Instance.TryForgiveDent())
                GameManager.Instance.Fine(20f, "Помятая коробка (спасибо курьеру)");
        }

        public static void ResetForShift(bool keepShelves)
        {
            foreach (var cell in AllCells)
            {
                cell.reserved = false;
                if (!keepShelves) cell.currentBox = null;
            }
        }

        public string GetPrompt(PlayerInteraction player)
        {
            var box = player.CarriedBox;
            // Коллайдер ячейки целиком закрывает коробку, луч игрока до неё не доходит —
            // поэтому с пустыми руками ячейка отвечает за свою коробку.
            if (box == null) return currentBox != null ? currentBox.GetPrompt(player) : string.Empty;
            if (box.AssignedCell == this) return Loc.F("Положить в ячейку {0}", Label);
            return string.Empty;
        }

        public void Interact(PlayerInteraction player)
        {
            var box = player.CarriedBox;
            if (box == null)
            {
                if (currentBox != null) currentBox.Interact(player);
                return;
            }
            if (box.AssignedCell != this) return;

            player.DropCarriedBox();
            Accept(box); // вернул на место отменённый заказ — второй раз за приёмку не платят
        }
    }
}
