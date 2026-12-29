using Gazon.Core;
using Gazon.Customers;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Раздвижные двери клиентов: разъезжаются, когда к ним подходит клиент (с любой стороны) или игрок.
    /// Только картинка и звук — прохода не перекрывают. Игрока на улицу по-прежнему не пускает невидимая стена.
    /// </summary>
    public class SlidingDoor : MonoBehaviour
    {
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;
        [SerializeField] private float slide = 1.26f;

        private const float SensorRange = 2.6f;
        private const float MetersPerSecond = 2.4f;
        private const float HoldSeconds = 0.8f; // чтобы не хлопали между двумя клиентами

        private Vector3 leftClosed, rightClosed;
        private float opened; // 0…slide
        private float hold;
        private bool opening;

        private void Awake()
        {
            leftClosed = left.localPosition;
            rightClosed = right.localPosition;
        }

        private void Update()
        {
            hold = SomeoneNear() ? HoldSeconds : hold - Time.deltaTime;
            bool open = hold > 0f;
            if (open != opening)
            {
                opening = open;
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Play)
                    Sfx.Play(open ? Sound.DoorOpen : Sound.DoorClose, 0.5f);
            }
            opened = Mathf.MoveTowards(opened, open ? slide : 0f, MetersPerSecond * Time.deltaTime);
            left.localPosition = leftClosed + Vector3.left * opened;
            right.localPosition = rightClosed + Vector3.right * opened;
        }

        private bool SomeoneNear()
        {
            foreach (var customer in Customer.Active)
                if (Near(customer.transform.position)) return true;
            foreach (var colleague in Colleague.All)
                if (Near(colleague.transform.position)) return true;
            return PlayerController.Instance != null && Near(PlayerController.Instance.transform.position);
        }

        private bool Near(Vector3 at)
        {
            var to = at - transform.position;
            to.y = 0f;
            return to.sqrMagnitude < SensorRange * SensorRange;
        }
    }
}
