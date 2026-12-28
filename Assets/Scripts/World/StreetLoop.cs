using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Машина или прохожий: идёт вдоль улицы и в дымке начинает сначала. До ПВЗ им дела нет.
    /// </summary>
    public class StreetLoop : MonoBehaviour
    {
        [SerializeField] private float speed = 1.3f; // минус — в другую сторону
        [SerializeField] private float from = -68f, to = 80f;

        private void Update()
        {
            var position = transform.position;
            position.z += speed * Time.deltaTime;
            if (position.z > to) position.z -= to - from;
            else if (position.z < from) position.z += to - from;
            transform.position = position;
        }
    }
}
