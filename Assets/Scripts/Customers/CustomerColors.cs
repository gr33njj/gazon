using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>Цвета кофт: название для «Глаза Бога» и краска для модели — в одном порядке.</summary>
    public static class CustomerColors
    {
        public static readonly string[] Names =
        {
            "красной", "синей", "зелёной", "жёлтой", "розовой", "фиолетовой"
        };

        public static readonly Color[] Tints =
        {
            new Color(0.83f, 0.20f, 0.17f), new Color(0.16f, 0.42f, 0.86f), new Color(0.16f, 0.60f, 0.31f),
            new Color(0.93f, 0.73f, 0.11f), new Color(0.95f, 0.42f, 0.66f), new Color(0.49f, 0.28f, 0.76f)
        };
    }
}
