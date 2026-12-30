using Gazon.Core;
using Gazon.Customers;
using Gazon.Net;
using Gazon.World;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>
    /// Луч MONDEO RGB3000 [ЛКМ]: коробку с приёмки кладёт в ячейку, возврат оформляет на месте. Луч широкий,
    /// и если на линии стоит человек, товаром становится человек. Цвет прицела предупреждает заранее.
    /// Компонент добавляет себе PlayerInteraction, работает он только со сканером, у которого есть луч.
    /// </summary>
    public class MondeoScanner : MonoBehaviour
    {
        public enum AimKind { None, Goods, Human }

        public static MondeoScanner Instance { get; private set; }

        private const float Range = 6f;
        private const float Cooldown = 10f;
        private const float HumanRadius = 0.45f; // луч широкий
        private const float HumanHeight = 1.85f;
        private const float FlashSeconds = 0.3f;
        private const int HumansPerShift = 3;

        private Camera view;
        private Transform beam;
        private Material beamMaterial;
        private float flash;
        private float cooldown;
        private int humansScanned;

        private Box aimedBox;
        private Customer aimedCustomer;
        private bool aimedCourier;
        private Vector3 aimPoint;

        public AimKind Aim { get; private set; }
        public bool Locked => humansScanned >= HumansPerShift;
        public float CooldownLeft => cooldown;
        /// <summary>Есть ли у игрока такой сканер вообще.</summary>
        public bool Owned => GameManager.Instance != null && GameManager.Instance.Scanner.beam;

        public void Init(Camera playerCamera)
        {
            Instance = this;
            view = playerCamera;
        }

        public void ResetForShift()
        {
            cooldown = 0f;
            humansScanned = 0;
            Aim = AimKind.None;
        }

        private void Update()
        {
            UpdateBeam();
            if (cooldown > 0f) cooldown -= Time.deltaTime;

            Aim = AimKind.None;
            if (!Owned || Locked || GameManager.Instance.State != GameState.Play || InputLock.AnyOpen) return;

            FindTarget();
            if (Aim != AimKind.None && cooldown <= 0f && Input.GetMouseButtonDown(0)) Fire();
        }

        private void FindTarget()
        {
            aimedBox = null;
            aimedCustomer = null;
            aimedCourier = false;
            var ray = new Ray(view.transform.position, view.transform.forward);

            // Стена останавливает луч; стойка низкая, поверх неё он проходит.
            float reach = Range;
            if (Physics.Raycast(ray, out var wall, Range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                reach = wall.distance;

            if (Physics.Raycast(ray, out var hit, Range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                var box = hit.collider.GetComponentInParent<Box>();
                if (box != null && (box.State == BoxState.Dock || box.State == BoxState.CounterReturn))
                {
                    aimedBox = box;
                    aimPoint = hit.point;
                    Aim = AimKind.Goods;
                    reach = Range; // за коробкой тоже достаёт: в этом и беда
                }
            }

            float nearest = float.MaxValue;
            foreach (var customer in Customer.Active)
                if (!customer.Outside && customer.State != CustomerState.Leaving && Crosses(ray, customer.transform.position, reach, ref nearest))
                    aimedCustomer = customer;
            var courier = CourierSpawner.Instance != null ? CourierSpawner.Instance.Current : null;
            if (courier != null && Crosses(ray, courier.position, reach, ref nearest))
            {
                aimedCustomer = null;
                aimedCourier = true;
            }
            if (aimedCustomer != null || aimedCourier) Aim = AimKind.Human;
        }

        /// <summary>У людей нет коллайдеров (они ходят сквозь очередь), поэтому попадание считаем по столбику.</summary>
        private bool Crosses(Ray ray, Vector3 feet, float reach, ref float nearest)
        {
            var flat = new Vector3(ray.direction.x, 0f, ray.direction.z);
            float length = flat.magnitude;
            if (length < 0.05f) return false;
            var to = feet - ray.origin;
            to.y = 0f;
            float along = Vector3.Dot(to, flat / length) / length; // расстояние вдоль самого луча
            if (along < 0.2f || along > reach || along >= nearest) return false;
            var point = ray.origin + ray.direction * along;
            float height = point.y - feet.y;
            var aside = point - feet;
            aside.y = 0f;
            if (height < 0f || height > HumanHeight || aside.magnitude > HumanRadius) return false;
            nearest = along;
            aimPoint = point;
            return true;
        }

        private void Fire()
        {
            if (Aim == AimKind.Goods && aimedBox.State == BoxState.Dock)
            {
                if (aimedBox.IsHeavy)
                {
                    GameManager.Instance.Toast("16 кг луч не тянет. Руками.", "warn");
                    return;
                }
                if (ShelfCell.FindFreeCell() == null)
                {
                    GameManager.Instance.Toast("Все ячейки заняты. Лучу некуда складывать.", "warn");
                    return;
                }
            }

            cooldown = Cooldown;
            flash = FlashSeconds;
            Sfx.Play(Sound.Beam);
            if (Aim == AimKind.Goods)
            {
                if (Coop.IsGuest) Errand.Ask(Errand.Verb.ScanBox, aimedBox.Id);
                else ScanBox(aimedBox, PlayerInteraction.Instance);
                return;
            }
            bool human = aimedCourier || aimedCustomer.Archetype != CustomerArchetype.Babka;
            if (human) humansScanned++;
            if (Coop.IsGuest) Errand.Ask(Errand.Verb.ScanHuman, aimedCourier ? 0 : aimedCustomer.Id, humansScanned);
            else ScanHuman(aimedCourier ? null : aimedCustomer, PlayerInteraction.Instance, humansScanned);
        }

        public static void ScanBox(Box box, IWorker who)
        {
            if (box == null || box.IsHeavy || (box.State != BoxState.Dock && box.State != BoxState.CounterReturn)) return;
            if (box.State == BoxState.CounterReturn)
            {
                Destroy(box.gameObject);
                ReturnsTable.PayForReturn(who);
                return;
            }
            var cell = ShelfCell.FindFreeCell();
            if (cell != null) cell.Accept(box);
        }

        /// <param name="customer">null — под луч попал курьер.</param>
        /// <param name="count">Какой по счёту человек за смену у этого сотрудника.</param>
        public static void ScanHuman(Customer customer, IWorker who, int count)
        {
            var gm = GameManager.Instance;
            bool courier = customer == null;
            if (courier && CourierSpawner.Instance.Current == null) return; // уже ушёл
            if (!courier && (customer.Outside || customer.State == CustomerState.Leaving)) return;
            if (!courier && customer.Archetype == CustomerArchetype.Babka)
            {
                who.Tell("🧓 MONDEO: «Товар снят с производства в 1941 году». Бабушка погрозила сканеру пальцем.", "warn");
                return;
            }

            string kind = courier ? "КУРЬЕР" : customer.Archetype == CustomerArchetype.Baddie ? "ГРЯЗНУЛЬКА"
                : customer.Female ? "ЖЕНЩИНА" : "МУЖЧИНА";
            int age = kind == "ГРЯЗНУЛЬКА" ? Random.Range(19, 30) : Random.Range(19, 68);
            var feet = courier ? CourierSpawner.Instance.Current.position : customer.transform.position;
            LeaveSlippers(feet);
            if (courier) CourierSpawner.Instance.ResolveCourier();
            else customer.Vanish();

            var cell = ShelfCell.FindFreeCell();
            if (cell != null)
            {
                var box = ReturnSpawner.Instance.CreateBox(cell.transform.position);
                box.PutPersonInside();
                cell.Accept(box);
                gm.Announce(Loc.F("📦 Товар принят: {0}, {1} г., б/у, без упаковки. Ячейка {2}", kind, age, cell.Label), "warn");
            }
            else
            {
                gm.Announce(Loc.F("📦 Товар принят: {0}, {1} г., б/у. Ячеек нет, отправлен в сортировочный центр", kind, age), "warn");
            }

            gm.AddRating(-0.3f);
            if (count <= 1) gm.Fine(500f, "Приёмка клиента без накладной");
            else gm.Fine(1000f, "Оптовая приёмка людей требует лицензии");
        }

        /// <summary>Всё, что осталось от покупателя.</summary>
        private static void LeaveSlippers(Vector3 feet)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var slipper = RuntimeProps.Create(PrimitiveType.Cube, "Slipper", new Color(0.55f, 0.2f, 0.25f));
                slipper.transform.position = new Vector3(feet.x, 0.03f, feet.z + i * 0.1f);
                slipper.transform.rotation = Quaternion.Euler(0f, i * 12f, 0f);
                slipper.transform.localScale = new Vector3(0.26f, 0.05f, 0.1f);
                Destroy(slipper, 12f);
            }
        }

        private void UpdateBeam()
        {
            if (flash <= 0f)
            {
                if (beam != null && beam.gameObject.activeSelf) beam.gameObject.SetActive(false);
                return;
            }
            flash -= Time.deltaTime;
            if (beam == null)
            {
                var go = RuntimeProps.Create(PrimitiveType.Cube, "MondeoBeam", Color.white);
                beam = go.transform;
                var beamRenderer = go.GetComponent<Renderer>();
                beamRenderer.sharedMaterial = beamMaterial = RuntimeProps.NewMaterial(Color.white);
                beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            beam.gameObject.SetActive(true);
            var from = view.transform.position + view.transform.right * 0.25f - view.transform.up * 0.2f; // от пояса, но не сквозь стойку
            beam.position = (from + aimPoint) / 2f;
            beam.rotation = Quaternion.LookRotation(aimPoint - from);
            float width = 0.02f + 0.03f * flash / FlashSeconds;
            beam.localScale = new Vector3(width, width, Vector3.Distance(from, aimPoint));
            beamMaterial.color = Color.HSVToRGB(flash * 6f % 1f, 0.9f, 1f); // та самая RGB-подсветка
        }
    }
}
