using Gazon.World;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>Звёздочки над головой упавшего.</summary>
    public class DizzyStars : MonoBehaviour
    {
        private const int Count = 5;
        private const float Radius = 0.24f;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.2f);

        private Transform head;
        private float left;

        public static void Show(Transform head, float seconds)
        {
            var root = new GameObject("DizzyStars");
            root.transform.SetParent(head.root, false); // клиент пропал — пропали и звёзды
            var stars = root.AddComponent<DizzyStars>();
            stars.head = head;
            stars.left = seconds;
            for (int i = 0; i < Count; i++)
            {
                float angle = i * 2f * Mathf.PI / Count;
                var star = RuntimeProps.Create(PrimitiveType.Cube, "Star", Gold);
                star.transform.SetParent(root.transform, false);
                star.transform.localPosition = new Vector3(Mathf.Cos(angle) * Radius, 0f, Mathf.Sin(angle) * Radius);
                star.transform.localRotation = Quaternion.Euler(45f, angle * Mathf.Rad2Deg, 45f);
                star.transform.localScale = Vector3.one * 0.055f;
            }
            stars.Follow();
        }

        private void LateUpdate()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Destroy(gameObject);
            else Follow();
        }

        private void Follow()
        {
            transform.position = head.position + Vector3.up * 0.36f;
            transform.rotation = Quaternion.Euler(0f, Time.time * 260f, 0f);
        }
    }
}
