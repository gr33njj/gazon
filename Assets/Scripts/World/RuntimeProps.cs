using System.Collections.Generic;
using Gazon.Customers;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Мелочи, которые появляются по ходу игры (лужи, тапки, луч). Материал копируем с одежды клиента: у примитивов
    /// он в редакторе свой, а в собранной игре на URP пропадает, и предмет становится розовым.
    /// </summary>
    public static class RuntimeProps
    {
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();

        public static GameObject Create(PrimitiveType type, string name, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (collider != null) collider.enabled = false; // мешать ходить и ловить луч мелочам незачем
            go.GetComponent<Renderer>().sharedMaterial = Shared(color);
            return go;
        }

        /// <summary>Новый материал: его цвет можно менять, не задев остальных.</summary>
        public static Material NewMaterial(Color color) =>
            new Material(CustomerSpawner.Instance.PlainMaterial) { mainTexture = null, color = color };

        private static Material Shared(Color color)
        {
            if (!Materials.TryGetValue(color, out var material) || material == null)
                Materials[color] = material = NewMaterial(color);
            return material;
        }
    }
}
