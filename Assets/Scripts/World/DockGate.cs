using Gazon.Core;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Подъёмные ворота приёмки: открываются под газель, закрываются, когда она разгрузилась.
    /// Полотно уходит вверх за перемычку. Только картинка и звук, наружу игрока не пускает невидимая стена.</summary>
    public class DockGate : MonoBehaviour
    {
        [SerializeField] private DeliveryVan van;
        [SerializeField] private float lift = 2.38f;

        private const float SecondsToOpen = 1.3f;

        private Vector3 closed;
        private float raised; // 0…1
        private bool opening;

        private void Awake() => closed = transform.localPosition;

        private void Update()
        {
            bool open = van != null && van.NeedsGate;
            if (open != opening)
            {
                opening = open;
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Play)
                    Sfx.Play(open ? Sound.GateOpen : Sound.GateClose, 0.7f);
            }
            raised = Mathf.MoveTowards(raised, open ? 1f : 0f, Time.deltaTime / SecondsToOpen);
            transform.localPosition = closed + Vector3.up * (lift * Mathf.SmoothStep(0f, 1f, raised));
        }
    }
}
