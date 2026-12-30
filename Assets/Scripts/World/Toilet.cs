using Gazon.Core;
using Gazon.Interaction;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Сам унитаз. Логика потребности — в ToiletController.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Toilet : MonoBehaviour, IInteractable
    {
        /// <summary>Унитаз один на всю смену.</summary>
        private static Colleague Sitter => Colleague.All.Find(mate => mate.IsSitting);

        public string GetPrompt(PlayerInteraction player)
        {
            var controller = ToiletController.Instance;
            if (controller == null || controller.IsActive) return string.Empty;
            var sitter = Sitter;
            if (sitter != null) return Loc.F("Занято. {0} думает", sitter.Name);
            if (player.CarriedBox != null) return "С коробкой в туалет нельзя";
            return controller.CanStart ? "Закрыть ПВЗ и сесть подумать" : "Пока не хочется";
        }

        public void Interact(PlayerInteraction player)
        {
            if (player.CarriedBox == null && Sitter == null) ToiletController.Instance?.StartVisit();
        }
    }
}
