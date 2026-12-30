using Gazon.Core;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Спавнит курьера у входа при партии с хрупким товаром (см. DockSpawner). Если игрок не
    /// подходит достаточно долго — курьер сам уходит, стрелка отменяется без последствий.
    /// (В MVP это окно было завязано на косметическую анимацию газели ~3.6 сек — здесь она не
    /// портирована, поэтому таймаут сделан щедрее, чтобы у игрока был реальный шанс успеть.)
    /// </summary>
    public class CourierSpawner : MonoBehaviour
    {
        public static CourierSpawner Instance { get; private set; }

        [SerializeField] private Courier courierPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float patienceSeconds = 25f;

        private Courier current;
        private float timer;

        public Transform Current => current != null ? current.transform : null;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (current == null) return;
            if (!GameManager.RunsWorld) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                GameManager.Instance.Announce("🚚 Курьер уехал. Стрелка отменяется.", "warn");
                Despawn();
            }
        }

        public void SpawnCourier()
        {
            if (current != null) return; // уже кто-то ждёт разборок
            current = Instantiate(courierPrefab, spawnPoint.position, spawnPoint.rotation);
            timer = patienceSeconds;
        }

        /// <summary>Гость: курьер стоит, пока он стоит у хоста.</summary>
        public void Follow(bool here)
        {
            if (here) SpawnCourier();
            else Despawn();
        }

        /// <summary>Стрелка. Повезёт или нет, зависит от того, кто вышел.</summary>
        public void Settle(IWorker who)
        {
            if (current == null) return; // с ним уже поговорили
            if (Random.value < who.Character.courierChance)
            {
                GameManager.Instance.Earn(100f);
                GameManager.Instance.Announce("🤝 «Извини, брат, спешил». Компенсация +100 ₽", "good");
            }
            else
            {
                GameManager.Instance.Fine(150f, "У курьера кенты в Яндекс.Доставке. Стрелка не задалась");
                GameManager.Instance.AddRating(-0.1f);
            }
            ResolveCourier();
        }

        public void ResolveCourier()
        {
            Despawn();
        }

        private void Despawn()
        {
            if (current != null) Destroy(current.gameObject);
            current = null;
        }
    }
}
