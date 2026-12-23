using Gazon.World;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>Тело вращения по профилю: из него сделаны клёш, пуховик и банка — отдельных моделей в паке нет.</summary>
    public static class LatheMesh
    {
        private const int Segments = 20;

        /// <param name="from">Точки начала и конца оси в мире; профиль — (доля пути 0..1, радиус в метрах).</param>
        /// <param name="wide">Растяжение вбок: грудная клетка шире, чем глубже.</param>
        public static Transform Attach(string name, Transform bone, Vector3 from, Vector3 to, Color color, float wide,
            params (float t, float r)[] profile)
        {
            var axis = to - from;
            var root = bone.root;
            // У вертикальных частей «вбок» — это вправо от персонажа, у рукавов стороны равны.
            var side = Vector3.Cross(axis.normalized, Mathf.Abs(Vector3.Dot(axis.normalized, Vector3.up)) > 0.5f
                ? root.forward : Vector3.up).normalized;
            var depth = Vector3.Cross(axis.normalized, side).normalized;

            var vertices = new Vector3[profile.Length * (Segments + 1)];
            var triangles = new int[(profile.Length - 1) * Segments * 12];
            int k = 0;
            for (int p = 0; p < profile.Length; p++)
                for (int s = 0; s <= Segments; s++)
                {
                    float angle = s * 2f * Mathf.PI / Segments;
                    vertices[p * (Segments + 1) + s] = axis * profile[p].t
                        + side * (Mathf.Cos(angle) * profile[p].r * wide) + depth * (Mathf.Sin(angle) * profile[p].r);
                }
            // Обе стороны: у штанины снизу видно изнанку.
            for (int p = 0; p < profile.Length - 1; p++)
                for (int s = 0; s < Segments; s++)
                {
                    int a = p * (Segments + 1) + s, b = a + 1, c = a + Segments + 1, d = c + 1;
                    foreach (int i in new[] { a, c, b, b, c, d, a, b, c, b, d, c }) triangles[k++] = i;
                }

            // Нормали считаем сами: у двусторонней сетки RecalculateNormals дал бы ноль.
            var normals = new Vector3[vertices.Length];
            for (int p = 0; p < profile.Length; p++)
                for (int s = 0; s <= Segments; s++)
                {
                    var center = axis * profile[p].t;
                    int i = p * (Segments + 1) + s;
                    var outward = vertices[i] - center;
                    normals[i] = outward.sqrMagnitude > 0f ? outward.normalized : axis.normalized;
                }

            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();

            var go = RuntimeProps.Create(PrimitiveType.Quad, name, color);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.transform.position = from;
            go.transform.rotation = Quaternion.identity;
            go.transform.SetParent(bone, true);
            return go.transform;
        }
    }
}
