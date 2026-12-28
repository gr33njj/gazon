using UnityEngine;

namespace Gazon.World
{
    /// <summary>Урна Саши на полке (событие 14-го дня).</summary>
    public static class Urn
    {
        public static GameObject Create(Vector3 cell)
        {
            var urn = new GameObject("Urn");
            urn.transform.position = new Vector3(cell.x, Core.RoomLayout.ShelfBoardY, cell.z);
            var body = new Color(0.27f, 0.2f, 0.3f);
            var gold = new Color(0.85f, 0.66f, 0.28f);
            Part(urn.transform, PrimitiveType.Cylinder, 0.02f, new Vector3(0.18f, 0.02f, 0.18f), gold);
            Part(urn.transform, PrimitiveType.Sphere, 0.19f, new Vector3(0.28f, 0.32f, 0.28f), body);
            Part(urn.transform, PrimitiveType.Cylinder, 0.22f, new Vector3(0.285f, 0.012f, 0.285f), gold);
            Part(urn.transform, PrimitiveType.Cylinder, 0.35f, new Vector3(0.17f, 0.018f, 0.17f), gold);
            Part(urn.transform, PrimitiveType.Sphere, 0.385f, new Vector3(0.12f, 0.08f, 0.12f), body);
            Part(urn.transform, PrimitiveType.Sphere, 0.43f, new Vector3(0.04f, 0.04f, 0.04f), gold);
            return urn;
        }

        private static void Part(Transform urn, PrimitiveType type, float height, Vector3 size, Color color)
        {
            var part = RuntimeProps.Create(type, "Part", color);
            part.transform.SetParent(urn, false);
            part.transform.localPosition = new Vector3(0f, height, 0f);
            part.transform.localScale = size;
        }
    }
}
