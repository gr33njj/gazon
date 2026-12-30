using Gazon.Core;
using Gazon.Interaction;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Оранжевый стол возвратов. MVP: удержание E 1.3 сек, +15₽ × разряд.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ReturnsTable : MonoBehaviour, IHoldInteractable
    {
        public float HoldDuration => GameManager.Instance.ReturnSeconds;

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

            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Return);
            else Process(player);
        }

        public static void Process(IWorker who)
        {
            if (who.CarriedBox == null || !who.CarriedBox.IsReturn) return;
            who.DropCarriedBox(destroyBox: true);
            PayForReturn(who);
        }

        public static void PayForReturn(IWorker who)
        {
            float pay = GameManager.Instance.EarnPay(15f);
            GameManager.Instance.RecordReturnProcessed();
            who.Tell(Phrase.F("↩️ Возврат обработан. +{0} ₽", pay));
            string sound = GameManager.Instance.Scanner.sound;
            if (!string.IsNullOrEmpty(sound) && Random.value < 0.35f) who.Tell(sound);
        }
    }
}
