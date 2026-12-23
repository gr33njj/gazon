using Gazon.Core;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Вывеска с двумя картинками. Материалы проставляет SceneBuilder.</summary>
    public class LocalizedSign : MonoBehaviour
    {
        [SerializeField] private Material russian;
        [SerializeField] private Material english;

        private void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        private void OnDisable() => Loc.Changed -= Apply;

        private void Apply() => GetComponent<Renderer>().sharedMaterial = Loc.English ? english : russian;
    }
}
