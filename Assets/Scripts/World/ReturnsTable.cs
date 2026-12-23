using Gazon.Core;
using Gazon.Interaction;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Оранжевый стол возвратов. MVP: удержание E 1.3 сек, +15₽ × разряд.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ReturnsTable : MonoBehaviour, IHoldInteractable
    {
        public float HoldDuration => GameManager.Instance.Scanner.returnSeconds;

        public string GetPrompt(PlayerInteraction player)
        {
            var box = player.CarriedBox;
            if (box == null || !box.IsReturn) return string.Empty;
            return "Обработать возврат (держи E)";
        }

        public void Interact(PlayerInteraction player)
        {
            var box = player.CarriedBox;
            if (box == null || !box.IsReturn) return;

            player.DropCarriedBox(destroyBox: true);
            PayForReturn();
        }

        public static void PayForReturn()
        {
            float pay = GameManager.Instance.EarnPay(15f);
            GameManager.Instance.RecordReturnProcessed();
            GameManager.Instance.Toast(Loc.F("↩️ Возврат обработан. +{0} ₽", pay));
            string sound = GameManager.Instance.Scanner.sound;
            if (!string.IsNullOrEmpty(sound) && Random.value < 0.35f) GameManager.Instance.Toast(sound);
        }
    }
}
