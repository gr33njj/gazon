using System.Collections.Generic;
using Gazon.Core;
using Gazon.Interaction;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Слякоть с клёша грязнульки. Вытереть — удерживать E; не вытер вовремя — штраф за пол.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Puddle : MonoBehaviour, IHoldInteractable
    {
        private const float SecondsToFine = 40f;
        private const float FineInterval = 20f;
        private const int Max = 8;
        private static readonly Color Slush = new Color(0.36f, 0.31f, 0.27f);

        private static readonly List<Puddle> All = new List<Puddle>();
        private static float nextFine;

        private float age;
        private bool fined;

        public static int Count => All.Count;
        /// <summary>Шваброй — пара движений, ногой — размазывать до вечера.</summary>
        public float HoldDuration => MopBucket.InHands ? 0.5f : 1.6f;

        private const float SlipRadius = 0.42f;

        /// <summary>Стоит ли кто-то здесь в луже.</summary>
        public static bool Under(Vector3 at)
        {
            foreach (var puddle in All)
            {
                var to = puddle.transform.position - at;
                to.y = 0f;
                if (to.sqrMagnitude < SlipRadius * SlipRadius) return true;
            }
            return false;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <param name="height">Над полом: на коврике выше, иначе лужу под ним не видно.</param>
        public static void Drop(Vector3 at, float height = 0f)
        {
            if (All.Count >= Max) return;
            var go = new GameObject("Puddle");
            go.transform.position = new Vector3(at.x, height, at.z);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; // луч видит, ходить не мешает
            box.center = new Vector3(0f, 0.05f, 0f);
            box.size = new Vector3(0.95f, 0.1f, 0.8f);
            Blob(go.transform, 0f, 0f, 0.62f, 0.5f);
            Blob(go.transform, 0.26f, 0.12f, 0.4f, 0.34f);
            Blob(go.transform, -0.24f, -0.14f, 0.36f, 0.3f);
            go.AddComponent<Puddle>();
        }

        private static void Blob(Transform parent, float x, float z, float width, float depth)
        {
            var blob = RuntimeProps.Create(PrimitiveType.Cylinder, "Blob", Slush);
            blob.transform.SetParent(parent, false);
            blob.transform.localPosition = new Vector3(x, 0.006f, z);
            blob.transform.localScale = new Vector3(width, 0.004f, depth);
        }

        public static void ClearAll()
        {
            nextFine = 0f;
            foreach (var puddle in All.ToArray()) Destroy(puddle.gameObject);
        }

        private void Update()
        {
            // Пока трут, лужа тает на глазах.
            var player = PlayerInteraction.Instance;
            transform.localScale = Vector3.one * (player != null && player.IsHolding && ReferenceEquals(player.Target, this) ? 1f - 0.8f * player.HoldProgress01 : 1f);
            if (fined) return;
            age += Time.deltaTime;
            if (age < SecondsToFine) return;
            fined = true;
            if (Time.time < nextFine) return;
            nextFine = Time.time + FineInterval;
            GameManager.Instance.Fine(20f, "Грязь в зале. Клиентка оценена на 5,0, пол на 1,2");
        }

        public string GetPrompt(PlayerInteraction player) =>
            player.CarriedBox != null ? string.Empty : MopBucket.InHands ? "Вытереть лужу (держи)" : "Вытереть лужу ногой (держи долго)";

        public void Interact(PlayerInteraction player)
        {
            float pay = GameManager.Instance.EarnPay(8f);
            GameManager.Instance.Toast(Loc.F("🧻 Пол снова похож на пол. +{0} ₽", pay));
            Destroy(gameObject);
        }
    }
}
