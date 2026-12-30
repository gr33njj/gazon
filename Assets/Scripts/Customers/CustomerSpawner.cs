using Gazon.Core;
using Gazon.Net;
using Gazon.World;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>
    /// Спавнит клиентов у входа, если есть незаказанная коробка на полке (окно свободно не обязательно —
    /// клиенты теперь встают в очередь, см. Customer.CustomerState.Queue). Архетип — взвешенный ролл
    /// по весам из ContentDatabase (customer_archetypes), 1:1 с MVP (roll&lt;0.10 бабушка, &lt;0.19 шопоголичка).
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        public static CustomerSpawner Instance { get; private set; }

        [SerializeField] private Customer[] malePrefabs;
        [SerializeField] private Customer[] femalePrefabs;
        [SerializeField] private Customer babkaPrefab;
        [SerializeField] private Customer baddiePrefab;
        [SerializeField] private GameObject catPrefab;
        [SerializeField] private int maxActiveCustomers = 8;

        private const int BaddieFromDay = 3;
        private const int MorePerPlayer = 3; // народу в зале на каждого напарника
        private float spawnTimer;

        /// <summary>Обычный непрозрачный материал из сцены — образец для RuntimeProps.</summary>
        public Material PlainMaterial => babkaPrefab.GetComponent<CharacterLook>().PlainMaterial;

        /// <summary>Кот из камеры 07:45 (см. ShiftEvents).</summary>
        public GameObject CatPrefab => catPrefab;

        private void Awake()
        {
            Instance = this;
            ResetForShift();
        }

        public void ResetForShift() => spawnTimer = 4f; // и ещё секунд пять он идёт по улице

        private void Update()
        {
            if (!GameManager.RunsWorld) return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                TrySpawn();
                spawnTimer = GameManager.CustomerSpawnIntervalForDay(GameManager.Instance.Day)
                    * GameManager.Instance.Events.SpawnIntervalMultiplier / Coop.Load;
            }
        }

        private void TrySpawn()
        {
            if (Customer.ActiveCount >= maxActiveCustomers + MorePerPlayer * (Coop.PlayerCount - 1)) return;

            // За человеком из ячейки приходят в первую очередь, но дают ему посидеть.
            var person = Box.FindWaitingPerson();
            var box = person != null ? person : Box.FindAvailableOrderableBox();
            if (box == null) return;

            var guest = EventGuest.None;
            var archetype = CustomerArchetype.Normal;
            if (person == null && !GameManager.Instance.Events.TryPlan(out guest, out archetype)) archetype = RollArchetype();
            int color = Random.Range(0, CustomerColors.Names.Length);
            bool needsCode = person == null && guest == EventGuest.None && archetype == CustomerArchetype.Normal && Random.value < 0.22f;
            var item = archetype == CustomerArchetype.Babka ? ContentDatabase.RandomBabkaItem() : default;
            float basePatience = ArchetypeBasePatience(archetype) - Mathf.Min(GameManager.Instance.Day * 1.5f, 10f);

            bool female = archetype != CustomerArchetype.Normal || (guest != EventGuest.Grandpa && Random.value < 0.5f);
            var customer = Create(ModelOf(guest == EventGuest.Grandpa ? GrandpaPrefab() : PickPrefab(archetype, female)));

            int queueIndex = 0;
            foreach (var c in Customer.Active)
                if (c != customer && c.State == CustomerState.Queue) queueIndex++;

            customer.Initialize(box, archetype, basePatience, color, needsCode, item, queueIndex, female);
            if (guest != EventGuest.None) customer.BecomeGuest(guest);
        }

        // Номер модели, одинаковый на всех компьютерах: мужчины с нуля, женщины с сотни.
        private const int FirstFemale = 100, BabkaModel = 200, BaddieModel = 201;

        private int ModelOf(Customer prefab)
        {
            if (prefab == babkaPrefab) return BabkaModel;
            if (prefab == baddiePrefab) return BaddieModel;
            int male = System.Array.IndexOf(malePrefabs, prefab);
            return male >= 0 ? male : FirstFemale + System.Array.IndexOf(femalePrefabs, prefab);
        }

        public Customer Create(int model)
        {
            var prefab = model == BabkaModel ? babkaPrefab : model == BaddieModel ? baddiePrefab
                : model >= FirstFemale ? femalePrefabs[(model - FirstFemale) % femalePrefabs.Length] : malePrefabs[model % malePrefabs.Length];
            var customer = Instantiate(prefab, RoomLayout.StreetEnd, Quaternion.Euler(0f, -90f, 0f));
            customer.Model = model;
            return customer;
        }

        private int lastMale = -1, lastFemale = -1;

        /// <summary>Двух одинаковых подряд не бывает: в очереди должны стоять разные люди.</summary>
        private Customer PickPrefab(CustomerArchetype archetype, bool female)
        {
            if (archetype == CustomerArchetype.Babka) return babkaPrefab;
            if (archetype == CustomerArchetype.Baddie) return baddiePrefab;
            return female ? Pick(femalePrefabs, ref lastFemale) : Pick(malePrefabs, ref lastMale);
        }

        /// <summary>Дачник: единственный, кому к лицу и седина, и гвоздики.</summary>
        private Customer GrandpaPrefab()
        {
            foreach (var prefab in malePrefabs)
                if (prefab.name.EndsWith("dachnik")) return prefab;
            return Pick(malePrefabs, ref lastMale);
        }

        private static Customer Pick(Customer[] prefabs, ref int last)
        {
            int next = Random.Range(0, last < 0 ? prefabs.Length : prefabs.Length - 1);
            if (last >= 0 && next >= last) next++;
            last = next;
            return prefabs[next];
        }

        private static CustomerArchetype RollArchetype()
        {
            float roll = Random.value;
            float babkaWeight = ArchetypeWeight("babka");
            float shopaholicWeight = ArchetypeWeight("shopaholic");

            if (roll < babkaWeight) return CustomerArchetype.Babka;
            if (roll < babkaWeight + shopaholicWeight) return CustomerArchetype.Shopaholic;
            // Грязнулька: с 3-го дня, под конец смены втрое чаще — она только проснулась.
            var gm = GameManager.Instance;
            if (gm.Day < BaddieFromDay) return CustomerArchetype.Normal;
            bool evening = gm.ShiftTimeRemaining < GameManager.ShiftDurationForDay(gm.Day) / 2f;
            float baddieWeight = ArchetypeWeight("baddie") * (evening ? 1.5f : 0.5f);
            if (roll < babkaWeight + shopaholicWeight + baddieWeight) return CustomerArchetype.Baddie;
            return CustomerArchetype.Normal;
        }

        private static float ArchetypeWeight(string name)
        {
            foreach (var a in ContentDatabase.CustomerArchetypes)
                if (a.name == name) return a.spawnWeight;
            return 0f;
        }

        private static float ArchetypeBasePatience(CustomerArchetype archetype)
        {
            string name = archetype.ToDbName();
            foreach (var a in ContentDatabase.CustomerArchetypes)
                if (a.name == name) return a.basePatience;
            return 34f;
        }
    }
}
