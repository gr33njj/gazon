using Gazon.Core;
using Gazon.Net;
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

        /// <summary>За сколько секунд до конца смены приезжает последняя газель.</summary>
        public const float LateDeliverySeconds = 40f;
        private const int MaxLateBoxes = 6; // столько ячеек обычные партии оставляют свободными
        private const float HeavyChance = 0.12f; // со второго дня

        private float truckTimer;
        private bool lateDelivered;

        /// <summary>Сколько коробок привезла поздняя газель: больше стольких за смену не штрафуют.</summary>
        public int LateCount { get; private set; }
        private bool personDelivered; // чёрная пятница: одна из коробок дышит

        private void Awake()
        {
            Instance = this;
            ResetForShift();
        }

        public void ResetForShift()
        {
            lateDelivered = personDelivered = false;
            LateCount = 0;
            truckTimer = 1f; // первая партия — почти сразу
            if (van != null) van.Hide();
        }

        private void Update()
        {
            if (!GameManager.RunsWorld) return;

            float left = GameManager.Instance.ShiftTimeRemaining;
            if (!lateDelivered && left <= LateDeliverySeconds)
            {
                lateDelivered = true;
                SendVan(SpawnLateBatch);
            }
            if (left < LateDeliverySeconds + 15f) return; // перед поздней поставкой обычных уже нет

            truckTimer -= Time.deltaTime;
            if (truckTimer <= 0f)
            {
                SendVan(SpawnBatch);
                truckTimer = GameManager.TruckIntervalForDay(GameManager.Instance.Day);
            }
        }

        private void SendVan(System.Action unload)
        {
            Coop.SendVan();
            ShowVan(unload);
        }

        /// <param name="unload">null — у гостя: коробки придут от хоста.</param>
        public void ShowVan(System.Action unload)
        {
            Sfx.Play(Sound.Truck);
            if (van != null) van.Deliver(unload);
            else unload?.Invoke();
        }

        public static Vector3 GatePosition =>
            new Vector3(-0.6f, 1.2f, (RoomLayout.DoorZ0 + RoomLayout.DoorZ1) / 2f);

        /// <summary>Случайное место на приёмке, где ещё нет коробки; если занято — ярусом выше.</summary>
        public Vector3 FindLandingSpot()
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
            int room = ShelfCell.Total - Box.CountInStock() - MaxLateBoxes;
            if (room <= 0)
            {
                GameManager.Instance.Announce("🚚 Склад забит. Водитель посмотрел, вздохнул и уехал с коробками.", "warn");
                return;
            }
            var events = GameManager.Instance.Events;
            int count = Mathf.Min(Mathf.RoundToInt(GameManager.BoxesPerTruckForDay(GameManager.Instance.Day) * events.Current.boxesMultiplier * Coop.Load), room);
            if (!Unload(count, late: false)) return;
            if (events.Driverless) GameManager.Instance.Announce("👻 Коробки выгрузились сами. Хрупкое тоже. Виноватых нет.");
            else if (courierSpawner != null)
            {
                courierSpawner.SpawnCourier();
                GameManager.Instance.Announce("📦🔥 Кажется, «хрупкое» летело особенно красиво. Курьер с вопросом.", "warn");
            }
        }

        private void SpawnLateBatch()
        {
            int count = Mathf.Min(Mathf.Min(4 + (GameManager.Instance.Day - 1) / 2, MaxLateBoxes), ShelfCell.Total - Box.CountInStock());
            if (count <= 0) return;
            Unload(count, late: true);
            Box.MakeAllLate();
            LateCount = count;
            GameManager.Instance.Announce(Phrase.F("🚚 Поздняя поставка, {0} шт.! Разложи всю приёмку до конца смены, иначе −{1:0} ₽ за коробку.", count, GameManager.LateBoxFine), "warn");
        }

        /// <returns>true — в партии было хрупкое.</returns>
        private bool Unload(int count, bool late)
        {
            bool hadFragile = false;

            for (int i = 0; i < count; i++)
            {
                var box = Instantiate(boxPrefab, GatePosition, Quaternion.identity);
                box.PlaceOnDock();
                box.ThrowTo(GatePosition, FindLandingSpot(), i * 0.25f);

                bool fragile = Random.value < 0.3f;
                bool dented = fragile && Random.value < 0.4f;
                bool heavy = GameManager.Instance.Day > 1 && Random.value < HeavyChance * (GameManager.Instance.Events.WantsHeavy ? 2f : 1f);
                if (!personDelivered && GameManager.Instance.Events.Current.key == "friday")
                {
                    personDelivered = true;
                    fragile = dented = heavy = false;
                    box.PutPersonInside();
                    GameManager.Instance.Announce("🖤 Одна коробка дышит. Поставьте на полку, за ней придут.", "warn");
                }
                box.ConfigureDelivery(fragile, dented, heavy, late);
                if (fragile) hadFragile = true;
            }

            return hadFragile;
        }
    }
}
