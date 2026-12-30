using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>
    /// Раскраска человека. Модель — один меш, деталь одежды — клетка палитры 16×1 (Tools/art/make_people.py),
    /// поэтому у каждого свои цвета, а рисуется он за один вызов. Ссылки и палитру проставляет SceneBuilder.
    /// </summary>
    public class CharacterLook : MonoBehaviour
    {
        /// <summary>Порядок = SLOTS в Tools/art/make_people.py.</summary>
        public enum Slot
        {
            Skin, Lips, Hair, Brow, Eye, White, Top, Top2, Top3, Pants, Pants2, Shoe, Shoe2, Metal, Extra, Extra2
        }

        [SerializeField] private Renderer body;
        [SerializeField] private Material material;
        [SerializeField] private Color[] palette;

        private static readonly Color[] Skins =
        {
            new Color(0.85f, 0.67f, 0.56f), new Color(0.80f, 0.59f, 0.46f), new Color(0.72f, 0.51f, 0.38f), new Color(0.62f, 0.42f, 0.30f)
        };
        private static readonly Color[] Hairs =
        {
            new Color(0.17f, 0.11f, 0.08f), new Color(0.35f, 0.22f, 0.13f), new Color(0.79f, 0.62f, 0.35f), new Color(0.60f, 0.25f, 0.12f),
            new Color(0.62f, 0.62f, 0.65f)
        };
        private static readonly Color[] Trousers =
        {
            new Color(0.20f, 0.28f, 0.42f), new Color(0.17f, 0.18f, 0.22f), new Color(0.44f, 0.38f, 0.29f), new Color(0.36f, 0.39f, 0.42f)
        };

        private Color[] colors;
        private Material ownMaterial;
        private Texture2D ownTexture;

        public Material PlainMaterial => material;

        private void Awake()
        {
            colors = (Color[])palette.Clone();
            Paint();
        }

        /// <summary>Обычный посетитель: кофта названного цвета, остальное — как повезло с генами и получкой.</summary>
        /// <param name="seed">Одинаковый у хоста и гостей: человек один и тот же.</param>
        public void Dress(int outfit, int seed)
        {
            var luck = new System.Random(seed);
            this[Slot.Top] = CustomerColors.Tints[outfit];
            var skin = Skins[luck.Next(Skins.Length)];
            this[Slot.Skin] = skin;
            this[Slot.Lips] = new Color(skin.r * 0.82f, skin.g * 0.66f, skin.b * 0.64f);
            var hair = Hairs[luck.Next(Hairs.Length)];
            this[Slot.Hair] = hair;
            this[Slot.Brow] = hair * 0.7f;
            this[Slot.Pants] = Trousers[luck.Next(Trousers.Length)];
            Paint();
            transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.03f, (float)luck.NextDouble());
        }

        /// <summary>Бабушка и грязнулька узнаются по своей одежде: меняем только кофту (у бабушки ещё и платок).</summary>
        public void DressTop(int outfit)
        {
            this[Slot.Top] = CustomerColors.Tints[outfit];
            Paint();
        }

        /// <summary>Дед из базы 2019 года: седой, что бы там ни выпало.</summary>
        public void TurnGrey()
        {
            this[Slot.Hair] = new Color(0.82f, 0.82f, 0.84f);
            this[Slot.Brow] = new Color(0.66f, 0.66f, 0.68f);
            Paint();
        }

        private Color this[Slot slot]
        {
            set
            {
                value.a = 1f;
                colors[(int)slot] = value;
            }
        }

        private void Paint()
        {
            if (ownTexture == null)
            {
                ownTexture = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                ownMaterial = new Material(material) { mainTexture = ownTexture };
                body.sharedMaterial = ownMaterial;
            }
            ownTexture.SetPixels(colors);
            ownTexture.Apply();
        }

        private void OnDestroy()
        {
            // Созданное кодом сборщик мусора Unity не забирает, а посетителей за смену сотни.
            if (ownTexture != null) Destroy(ownTexture);
            if (ownMaterial != null) Destroy(ownMaterial);
        }
    }
}
