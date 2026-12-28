using System.Collections.Generic;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Кот из камеры 07:45. Ложится на заказ, который ждут у окна: пока лежит, коробку не взять. Погладили — подумает и уйдёт
    /// спать на ничью коробку, а потом снова найдёт, где мешать. Луч ловит не его, а ячейку: подсказку отдаёт Box.
    /// </summary>
    public class Cat : MonoBehaviour
    {
        private const float HopSeconds = 0.6f, ThinkSeconds = 2.5f, NapSeconds = 20f, PetDopamine = 45f;

        private static Cat instance;

        private Box box;
        private Vector3 from, to;
        private float hop = 1f;
        private float timer;
        private bool petted;  // уже погладили, думает
        private bool napping; // спит на ничьей коробке

        public static bool InRoom => instance != null;
        public static bool IsOn(Box box) => instance != null && instance.box == box && box != null;
        public static string Prompt => instance.petted ? "Кот решает, уходить ли" : "Погладить кота";

        public static void Arrive()
        {
            var target = FindBox(ordered: true) ?? FindBox(ordered: false);
            if (target == null || CustomerSpawner.Instance.CatPrefab == null) return;
            instance = Instantiate(CustomerSpawner.Instance.CatPrefab).GetComponent<Cat>();
            instance.transform.position = FloorBy(target.transform.position);
            instance.HopTo(target);
        }

        public static void Remove()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        public static void Pet(PlayerBuffs who)
        {
            if (instance.petted) return;
            instance.petted = true;
            instance.timer = ThinkSeconds;
            if (who != null) who.GrantDopamine(PetDopamine);
            GameManager.Instance.Toast("🐈 Мурчит. Дофамин на 45 секунд. Уйдёт, когда закончит думать.", "good");
        }

        private static Box FindBox(bool ordered)
        {
            var found = new List<Box>();
            foreach (var box in Box.OnShelves())
                if (!IsOn(box) && !box.IsPerson && ordered == (box.OrderedBy != null && box.OrderedBy.State == CustomerState.AtWindow)) found.Add(box);
            return found.Count == 0 ? null : found[Random.Range(0, found.Count)];
        }

        /// <summary>Проход перед стеллажом.</summary>
        private static Vector3 FloorBy(Vector3 shelf) => new Vector3(shelf.x, 0f, shelf.z - 0.9f);

        /// <summary>null — спать на полу: ничьих коробок не осталось.</summary>
        private void HopTo(Box target)
        {
            box = target;
            from = transform.position;
            to = target != null ? target.transform.position + Vector3.up * (RoomLayout.BoxSize.y / 2f) : from.y > 0f ? FloorBy(from) : from;
            hop = 0f;
            timer = NapSeconds;
            petted = false;
            transform.rotation = Quaternion.Euler(0f, Random.value < 0.5f ? 90f : -90f, 0f);
        }

        private void Update()
        {
            if (hop < 1f)
            {
                hop += Time.deltaTime / HopSeconds;
                float t = Mathf.Clamp01(hop);
                transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.3f);
                return;
            }

            timer -= Time.deltaTime;
            bool gone = box != null ? box.State != BoxState.OnShelf : !napping; // коробку из-под него забрали
            if (petted || gone)
            {
                if (timer > 0f && !gone) return;
                HopTo(FindBox(ordered: false));
                napping = true;
                return;
            }
            if (!napping || timer > 0f) return; // не погладили — лежит до победного

            var next = FindBox(ordered: true);
            if (next == null) return; // мешать некому
            HopTo(next);
            napping = false;
        }
    }
}
