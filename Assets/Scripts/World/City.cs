using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Улица и двор. Лампы и фоновый свет в сцене общие с залом, поэтому сам по себе город ночью остался бы светлым:
    /// его темнота — это притемнённые материалы. Копии свои, чтобы не испортить файлы и зал. Командует DayLight.
    /// </summary>
    public class City : MonoBehaviour
    {
        private const string Facade = "Prop_facade", Bulb = "Prop_bulb";
        private const float HeadlightsAt = 0.6f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly string[] ColorNames = { "_BaseColor", "baseColorFactor", "_Color" }; // URP, glTFast, старые шейдеры
        private static readonly Color BulbColor = new Color(1f, 0.86f, 0.62f);

        [SerializeField] private GameObject[] headlights;
        [SerializeField] private Transform van; // ездит отдельно от города, но темнеть должна с ним

        private readonly List<(Material material, int property, Color color)> paints = new List<(Material, int, Color)>();
        private readonly List<Material> facades = new List<Material>();
        private readonly List<Material> bulbs = new List<Material>();
        private Renderer[] vanSigns = { };
        private MaterialPropertyBlock vanSignColor;

        private const float Step = 0.004f;
        private bool painted;

        public float Daylight { get; private set; } = 1f;
        public float Windows { get; private set; }

        private void Start()
        {
            var copies = new Dictionary<Material, Material>();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true).Concat(van.GetComponentsInChildren<Renderer>(true)))
            {
                if (renderer.GetComponent<LocalizedSign>() != null) continue; // вывески светятся и меняются вместе с языком
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) continue;
                    if (!copies.TryGetValue(materials[i], out var copy)) copies[materials[i]] = copy = Copy(materials[i]);
                    materials[i] = copy;
                }
                renderer.sharedMaterials = materials;
            }
            // Надписи на бортах не светятся. Материал у них меняется с языком, поэтому красим поверх него.
            vanSigns = van.GetComponentsInChildren<LocalizedSign>(true).Select(sign => sign.GetComponent<Renderer>()).ToArray();
            vanSignColor = new MaterialPropertyBlock();
            Shade(Daylight, Windows);
        }

        private Material Copy(Material source)
        {
            var copy = new Material(source);
            if (source.name.StartsWith(Facade)) facades.Add(copy);
            else if (source.name.StartsWith(Bulb)) bulbs.Add(copy);
            foreach (string name in ColorNames)
            {
                if (!copy.HasProperty(name)) continue;
                int property = Shader.PropertyToID(name);
                paints.Add((copy, property, copy.GetColor(property)));
                break;
            }
            return copy;
        }

        /// <param name="daylight">1 — день, 0 — кромешная тьма.</param>
        /// <param name="windows">Сколько света в окнах и фонарях, 0…1.</param>
        public void Shade(float daylight, float windows)
        {
            // Меняется медленно, а красок много: мелкие шаги глазу не видны, каждый кадр их не гоняем.
            if (paints.Count > 0 && painted && Mathf.Abs(daylight - Daylight) < Step && Mathf.Abs(windows - Windows) < Step) return;
            painted = paints.Count > 0;
            Daylight = daylight;
            Windows = windows;
            foreach (var (material, property, color) in paints)
                material.SetColor(property, new Color(color.r * daylight, color.g * daylight, color.b * daylight, color.a));
            foreach (var sign in vanSigns)
            {
                vanSignColor.SetColor(BaseColor, new Color(daylight, daylight, daylight));
                sign.SetPropertyBlock(vanSignColor);
            }
            foreach (var facade in facades) facade.SetColor(EmissionColor, Color.white * windows);
            foreach (var bulb in bulbs) bulb.SetColor(EmissionColor, BulbColor * (windows * 2f));
            foreach (var light in headlights)
                if (light.activeSelf != windows > HeadlightsAt) light.SetActive(windows > HeadlightsAt);
        }
    }
}
