using System.Linq;
using Gazon.Customers;
using Gazon.Player;
using Gazon.World;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Приводит зал в порядок перед сменой. Без этого вчерашние клиенты, возвраты и коробка в руках
    /// переезжали в следующий день (и даже в новую игру после увольнения).
    /// </summary>
    public static class ShiftReset
    {
        /// <param name="keepShelves">true — следующий день: товар на полках ночует. false — новая игра.</param>
        public static void Run(bool keepShelves)
        {
            CancelModals();

            if (PlayerInteraction.Instance != null) PlayerInteraction.Instance.DropCarriedBox(destroyBox: true);
            foreach (var colleague in Colleague.All) colleague.DropCarriedBox(destroyBox: true);
            // Копия списка: Destroy сразу вызывает OnDisable, и клиент убирает себя из Active прямо во время обхода.
            foreach (var customer in Customer.Active.ToArray()) customer.Dissolve();
            foreach (var window in WindowStation.All) window.ClearCustomer(window.CurrentCustomer);
            Box.ResetForShift(keepShelves);
            ShelfCell.ResetForShift(keepShelves);
            Puddle.ClearAll();
            if (MopBucket.InHands) MopBucket.Instance.PutBack(byItself: false);
            GameManager.Instance.Events.ResetForShift();
            if (MondeoScanner.Instance != null) MondeoScanner.Instance.ResetForShift();

            if (CourierSpawner.Instance != null) CourierSpawner.Instance.ResolveCourier();
            if (DockSpawner.Instance != null) DockSpawner.Instance.ResetForShift();
            if (CustomerSpawner.Instance != null) CustomerSpawner.Instance.ResetForShift();
            if (ToiletController.Instance != null) ToiletController.Instance.ResetForShift();
            if (PlayerBuffs.Instance != null) PlayerBuffs.Instance.ResetForNewGame();
            if (PlayerController.Instance != null) PlayerController.Instance.ReturnToSpawn();
        }

        /// <summary>Закрывает телефон, мини-игры и перекур — в конце смены, при увольнении, перед стартом.</summary>
        public static void CancelModals()
        {
            if (MinigameController.Instance != null) MinigameController.Instance.CancelAll();
            if (SmokeBreakController.Instance != null) SmokeBreakController.Instance.Cancel();
            if (ToiletController.Instance != null) ToiletController.Instance.Cancel();
            InputLock.ResetAll();
        }
    }
}
