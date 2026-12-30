using Gazon.Core;
using Gazon.Interaction;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Курьер с претензией по хрупкому товару. MVP: 55% (у Марины 75%) — извинился, компенсация +100₽;
    /// 45% — штраф 150₽ и −0.1★. Если не подойти вовремя — сам уходит (см. CourierSpawner).
    /// </summary>
    public class Courier : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteraction player)
        {
            return "Вызвать курьера на стрелку";
        }

        public void Interact(PlayerInteraction player)
        {
            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Courier);
            else CourierSpawner.Instance.Settle(player);
        }
    }
}
