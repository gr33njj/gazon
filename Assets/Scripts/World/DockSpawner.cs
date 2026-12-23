using Gazon.Core;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Докстанция: раз в интервал (зависит от дня) выгружает партию коробок. 30% партии — хрупкое,
    /// 40% из хрупких — помятое (штраф при укладке, см. ShelfCell). Если в партии была хотя бы одна
    /// хрупкая коробка — вызывает курьера с претензией (см. CourierSpawner).
    /// </summary>
    public class DockSpawner : MonoBehaviour
    {
        [SerializeField] private Box boxPrefab;
        [SerializeField] private Vector2 dockSize = new Vector2(3.8f, 6.0f);
        [SerializeField] private CourierSpawner courierSpawner;
        [SerializeField] private DeliveryVan van;

        public static DockSpawner Instance { get; private set; }

        private float truckTimer;

        private void Awake()
        {
            Instance = this;
            ResetForShift();
        }

        public void ResetForShift()
        {
            truckTimer = 1f; // MVP: G.truckT стартует с 1.0, чтобы первая партия приехала быстро
            if (van != null) van.Hide();
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Play)
                return;

            truckTimer -= Time.deltaTime;
            if (truckTimer <= 0f)
            {
                Sfx.Play(Sound.Truck);
                if (van != null) van.Deliver(SpawnBatch); else SpawnBatch();
                truckTimer = GameManager.TruckIntervalForDay(GameManager.Instance.Day);
            }
        }

        private static Vector3 GatePosition =>
            new Vector3(-0.6f, 1.2f, (RoomLayout.DoorZ0 + RoomLayout.DoorZ1) / 2f);

        /// <summary>Случайное место на приёмке, где ещё нет коробки; если занято — ярусом выше.</summary>
        private Vector3 FindLandingSpot()
        {
            const float margin = 0.5f;
            var spot = Vector3.zero;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                float layer = attempt / 20;
                spot = transform.position + new Vector3(
                    Random.Range(margin, dockSize.x - margin),
                    0.02f + RoomLayout.BoxSize.y * (0.5f + layer),
                    Random.Range(margin, dockSize.y - margin));
                if (!Box.AnyNear(spot, 0.55f)) break;
            }
            return spot;
        }

        private void SpawnBatch()
        {
            // Больше, чем ячеек, не привозим: иначе с 3-го дня приёмка переполнялась навсегда
            // и штрафы за просрочку капали за коробки, которые физически некуда положить.
            int room = ShelfCell.Total - Box.CountInStock();
            if (room <= 0)
            {
                GameManager.Instance.Toast("🚚 Склад забит. Водитель посмотрел, вздохнул и уехал с коробками.", "warn");
                return;
            }
            int count = Mathf.Min(GameManager.BoxesPerTruckForDay(GameManager.Instance.Day), room);
            bool hadFragile = false;

            for (int i = 0; i < count; i++)
            {
                var box = Instantiate(boxPrefab, GatePosition, Quaternion.identity);
                box.PlaceOnDock();
                box.ThrowTo(GatePosition, FindLandingSpot(), i * 0.25f);

                bool fragile = Random.value < 0.3f;
                bool dented = fragile && Random.value < 0.4f;
                box.ConfigureDelivery(fragile, dented);
                if (fragile) hadFragile = true;
            }

            if (hadFragile && courierSpawner != null)
            {
                courierSpawner.SpawnCourier();
                GameManager.Instance.Toast("📦🔥 Кажется, «хрупкое» летело особенно красиво. Курьер с вопросом.", "warn");
            }
        }
    }
}
