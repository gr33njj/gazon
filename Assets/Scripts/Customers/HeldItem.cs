using Gazon.World;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>Вещь в правой руке посетителя: по ней его и узнают. Следует за кистью, но не крутится вместе с ней.</summary>
    public class HeldItem : MonoBehaviour
    {
        private const float Palm = 0.09f; // от запястья до середины ладони

        private Transform owner, hand;

        private static HeldItem Attach(Transform owner)
        {
            var item = new GameObject("HeldItem");
            item.transform.SetParent(owner, false);
            var held = item.AddComponent<HeldItem>();
            held.owner = owner;
            foreach (var bone in owner.GetComponentsInChildren<Transform>())
                if (bone.name == "hand_r") held.hand = bone;
            return held;
        }

        /// <summary>Телефон в руке напарника.</summary>
        public static GameObject GivePhone(Transform owner)
        {
            var held = Attach(owner);
            held.Part(PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.09f, 0.17f, 0.014f), new Color(0.08f, 0.08f, 0.1f), 25f);
            held.Part(PrimitiveType.Cube, new Vector3(0f, 0.052f, -0.009f), new Vector3(0.08f, 0.15f, 0.004f), new Color(0.55f, 0.75f, 1f), 25f);
            return held.gameObject;
        }

        public static void Give(Customer customer, EventGuest guest)
        {
            var held = Attach(customer.transform);

            switch (guest)
            {
                case EventGuest.SecretShopper:
                    held.Part(PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.2f, 0.27f, 0.025f), new Color(0.98f, 0.78f, 0.12f), 25f);
                    // жёлтая обложка — к сотруднику: её видно из-за стойки
                    held.Part(PrimitiveType.Cube, new Vector3(0f, 0.06f, -0.016f), new Vector3(0.17f, 0.24f, 0.02f), new Color(0.96f, 0.94f, 0.86f), 25f);
                    break;
                case EventGuest.Blogger:
                    held.Part(PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.025f, 0.16f, 0.025f), new Color(0.2f, 0.2f, 0.24f), 0f);
                    held.Part(PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(0.1f, 0.2f, 0.02f), new Color(0.1f, 0.1f, 0.12f), 0f);
                    held.Part(PrimitiveType.Sphere, new Vector3(0.025f, 0.41f, 0.012f), new Vector3(0.03f, 0.03f, 0.012f), new Color(0.85f, 0.2f, 0.2f), 0f);
                    break;
                case EventGuest.WeddingGuest: // букет
                    held.Part(PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(0.05f, 0.12f, 0.05f), new Color(0.95f, 0.93f, 0.88f), 0f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * 0.4f;
                        held.Part(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.055f, 0.21f, Mathf.Sin(a) * 0.055f), Vector3.one * 0.085f,
                            i % 2 == 0 ? new Color(0.96f, 0.6f, 0.7f) : new Color(0.98f, 0.95f, 0.9f), 0f);
                    }
                    held.Part(PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), Vector3.one * 0.09f, new Color(0.9f, 0.35f, 0.5f), 0f);
                    break;
                case EventGuest.Grandpa: // две гвоздики: себе
                    for (int i = -1; i <= 1; i += 2)
                    {
                        held.Part(PrimitiveType.Cylinder, new Vector3(i * 0.03f, 0.14f, 0f), new Vector3(0.012f, 0.19f, 0.012f), new Color(0.23f, 0.5f, 0.28f), 0f);
                        held.Part(PrimitiveType.Sphere, new Vector3(i * 0.03f, 0.34f, 0f), new Vector3(0.08f, 0.06f, 0.08f), new Color(0.8f, 0.12f, 0.16f), 0f);
                    }
                    break;
            }
        }

        private void Part(PrimitiveType type, Vector3 at, Vector3 size, Color color, float tilt)
        {
            var part = RuntimeProps.Create(type, "Part", color);
            part.transform.SetParent(transform, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            part.transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (hand == null) return;
            transform.position = hand.position + (owner.forward + Vector3.up * 0.2f) * Palm;
            transform.rotation = owner.rotation;
        }
    }
}
