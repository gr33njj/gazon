using UnityEngine;

namespace Gazon.World
{
    /// <summary>Дверь туалета: открыта внутрь, закрывается, пока игрок сидит. На внутренней стороне — постер.
    /// Объект стоит на петле, 0° — закрыто. Коллайдера нет: игрока держит сам визит.</summary>
    public class ToiletDoor : MonoBehaviour
    {
        private const float OpenAngle = 90f;
        private const float DegreesPerSecond = 240f;

        private float angle = OpenAngle;

        private void Update()
        {
            bool closed = ToiletController.Instance != null && ToiletController.Instance.IsActive;
            angle = Mathf.MoveTowards(angle, closed ? 0f : OpenAngle, DegreesPerSecond * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
