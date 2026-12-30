using Gazon.World;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>Вспышка луча MONDEO: своя или напарника.</summary>
    public class ScannerBeam
    {
        private const float Seconds = 0.3f;

        private Transform beam;
        private Material material;
        private Vector3 target;
        private float left;

        public void Fire(Vector3 at)
        {
            target = at;
            left = Seconds;
        }

        /// <summary>Каждый кадр: тот, кто светит, может идти.</summary>
        public void Draw(Vector3 from)
        {
            if (left <= 0f)
            {
                if (beam != null && beam.gameObject.activeSelf) beam.gameObject.SetActive(false);
                return;
            }
            left -= Time.deltaTime;
            if (beam == null)
            {
                var go = RuntimeProps.Create(PrimitiveType.Cube, "MondeoBeam", Color.white);
                beam = go.transform;
                var renderer = go.GetComponent<Renderer>();
                renderer.sharedMaterial = material = RuntimeProps.NewMaterial(Color.white);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            beam.gameObject.SetActive(true);
            beam.position = (from + target) / 2f;
            beam.rotation = Quaternion.LookRotation(target - from);
            float width = 0.02f + 0.03f * left / Seconds;
            beam.localScale = new Vector3(width, width, Vector3.Distance(from, target));
            material.color = Color.HSVToRGB(Mathf.Max(0f, left) * 6f % 1f, 0.9f, 1f); // та самая RGB-подсветка
        }

        public void Remove()
        {
            if (beam != null) Object.Destroy(beam.gameObject);
        }
    }
}
