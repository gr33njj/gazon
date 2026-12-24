using System.Collections.Generic;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>Внешность: кофта нужного цвета + случайная причёска. Ссылки проставляет SceneBuilder.</summary>
    public class CharacterLook : MonoBehaviour
    {
        [SerializeField] private Renderer body;
        [SerializeField] private Material[] outfits;      // порядок = CustomerColors.Names
        [SerializeField] private GameObject[] hairs;
        [SerializeField] private Material[] hairMaterials;
        [SerializeField] private Material greyHair;

        public Material PlainMaterial => outfits[0];

        public void Dress(int outfit, bool elderly = false)
        {
            if (body != null && outfit < outfits.Length) body.sharedMaterial = outfits[outfit];

            int hair = Random.Range(0, hairs.Length);
            var material = elderly ? greyHair : hairMaterials[Random.Range(0, hairMaterials.Length)];
            for (int i = 0; i < hairs.Length; i++)
            {
                hairs[i].SetActive(i == hair);
                foreach (var r in hairs[i].GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = material;
            }

            transform.localScale = Vector3.one * (elderly ? 0.9f : Random.Range(0.95f, 1.03f));
            var animator = GetComponent<CharacterAnimator>();
            if (animator != null) animator.Stoop = elderly ? 26f : 0f;
        }

        private static readonly Color Denim = new Color(0.44f, 0.56f, 0.71f), Puffer = new Color(0.13f, 0.13f, 0.16f),
            Can = new Color(0.2f, 0.85f, 0.35f);
        private static Material baddieOutfit;

        /// <summary>
        /// Грязнулька: стрелки и светлые джинсы — текстурой (Tools/art/paint_clothes.py), клёш и короткий пуховик —
        /// мешами поверх костей. Вызывать сразу после появления, пока модель в T-позе: меши строятся по ней.
        /// </summary>
        public void DressBaddie()
        {
            if (baddieOutfit == null)
            {
                var texture = Resources.Load<Texture2D>("Characters/F_baddie");
                if (texture == null) Debug.LogError("Нет Resources/Characters/F_baddie.png — запусти Tools/art/paint_clothes.py");
                baddieOutfit = new Material(outfits[0]) { mainTexture = texture };
            }
            body.sharedMaterial = baddieOutfit;

            var bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(t.name)) bones[t.name] = t;

            foreach (var side in new[] { "_l", "_r" })
            {
                if (!bones.TryGetValue("calf" + side, out var calf) || !bones.TryGetValue("foot" + side, out var foot)) continue;
                LatheMesh.Attach("Flare", calf, calf.position, foot.position - Vector3.up * 0.05f, Denim, 1.15f,
                    (0.08f, 0.03f), (0.3f, 0.066f), (0.5f, 0.074f), (0.75f, 0.105f), (1f, 0.155f));
                if (!bones.TryGetValue("upperarm" + side, out var arm) || !bones.TryGetValue("lowerarm" + side, out var forearm)
                    || !bones.TryGetValue("hand" + side, out var hand)) continue;
                LatheMesh.Attach("Sleeve", arm, arm.position, forearm.position, Puffer, 1f,
                    (0f, 0.075f), (0.2f, 0.092f), (0.4f, 0.074f), (0.62f, 0.09f), (0.82f, 0.072f), (1f, 0.084f));
                LatheMesh.Attach("Sleeve", forearm, forearm.position, hand.position, Puffer, 1f,
                    (0f, 0.084f), (0.25f, 0.066f), (0.5f, 0.08f), (0.75f, 0.06f), (0.95f, 0.066f));
            }
            if (bones.TryGetValue("spine_02", out var spine) && bones.TryGetValue("neck_01", out var neck))
                LatheMesh.Attach("Puffer", spine, spine.position - Vector3.up * 0.02f, neck.position + Vector3.up * 0.03f, Puffer, 1.12f,
                    (0f, 0.15f), (0.12f, 0.178f), (0.24f, 0.162f), (0.38f, 0.186f), (0.52f, 0.17f), (0.68f, 0.172f),
                    (0.82f, 0.13f), (0.93f, 0.088f), (1f, 0.07f));
            if (bones.TryGetValue("hand_r", out var palm) && bones.TryGetValue("lowerarm_r", out var elbow))
            {
                var along = (palm.position - elbow.position).normalized;
                var at = palm.position + along * 0.09f - Vector3.up * 0.05f;
                LatheMesh.Attach("EnergyDrink", palm, at - transform.forward * 0.07f, at + transform.forward * 0.07f, Can, 1f,
                    (0f, 0f), (0f, 0.024f), (0.08f, 0.03f), (0.92f, 0.03f), (1f, 0.024f), (1f, 0f));
            }
        }
    }
}
