using Gazon.Core;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Спавнит коробки-возвраты на стойке у случайного окна (после примерочной — см. Customer).</summary>
    public class ReturnSpawner : MonoBehaviour
    {
        public static ReturnSpawner Instance { get; private set; }

        [SerializeField] private Box boxPrefab;

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>Коробка без хозяина: её состояние задаёт вызывающий.</summary>
        public Box CreateBox(Vector3 at) => Instantiate(boxPrefab, at, Quaternion.identity);

        public void SpawnReturn()
        {
            var box = Instantiate(boxPrefab, FindSpot(), Quaternion.identity);
            box.PlaceAsCounterReturn();
        }

        /// <summary>Свободное место на столешнице сбоку от окна (само окно ±0.6 м не занимаем),
        /// когда ряд заполнен — следующим ярусом.</summary>
        private static Vector3 FindSpot()
        {
            const float step = 0.46f;
            var spot = Vector3.zero;
            for (int layer = 0; layer < 6; layer++)
                for (int i = 0; i < 6; i++)
                {
                    spot = new Vector3(
                        RoomLayout.CounterX + RoomLayout.CounterW / 2f,
                        RoomLayout.CounterTopY + RoomLayout.BoxSize.y * (0.5f + layer),
                        RoomLayout.WindowZ[i / 3] + 0.9f + step * (i % 3));
                    if (!Box.AnyNear(spot, 0.2f)) return spot;
                }
            return spot;
        }
    }
}
