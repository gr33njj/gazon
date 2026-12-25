using Gazon.World;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>Вещь в правой руке посетителя: по ней его и узнают. Следует за кистью, но не крутится вместе с ней.</summary>
    public class HeldItem : MonoBehaviour
    {
        private Transform owner, hand;
        private float lift;

        public static void Give(Customer customer, EventGuest guest)
        {
            var item = new GameObject("HeldItem");
            item.transform.SetParent(customer.transform, false);
            var held = item.AddComponent<HeldItem>();
            held.owner = customer.transform;
            foreach (var bone in customer.GetComponentsInChildren<Transform>())
                if (bone.name == "hand_r") held.hand = bone;

            held.lift = guest == EventGuest.SecretShopper ? 0.22f : 0.1f;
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
            transform.position = hand.position + owner.forward * 0.12f + Vector3.up * lift;
            transform.rotation = owner.rotation;
        }
    }
}
