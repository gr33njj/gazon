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
    }
}
