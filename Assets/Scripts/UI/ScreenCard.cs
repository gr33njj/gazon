using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Карточка полноэкранного меню: элементы кладутся сверху вниз и появляются по очереди, высота считается сама.</summary>
    public class ScreenCard
    {
        private const float Padding = 34f, Bottom = 24f, Step = 0.035f;

        public RectTransform Root { get; }
        private readonly RectTransform card;
        private readonly float inner;
        private readonly bool animate;
        private float y = -28f, delay;

        /// <param name="animate">false — карточку перерисовали после нажатия, второй раз выезжать незачем.</param>
        public ScreenCard(Transform parent, float width, float dim = 0.45f, bool animate = true)
        {
            this.animate = animate;
            Root = UiKit.Stretch("Screen", parent);
            UiKit.Fill(Root, new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, dim), blocksClicks: true);
            card = UiKit.Rect("Card", Root, UiKit.Center, 0f, 0f, width, 0f);
            UiKit.Fill(card, UiKit.Card, 22f);
            // Полоска скотча: карточка — тоже посылка.
            UiKit.Fill(UiKit.Rect("Tape", card, UiKit.Top, 0f, 5f, 96f, 10f), UiKit.Accent, 3f);
            inner = width - Padding * 2f;
            if (animate) UiMotion.Enter(card, new Vector2(0f, -26f), duration: 0.22f);
        }

        /// <summary>Пустое место под своё содержимое.</summary>
        public RectTransform Slot(float height, float gap = 8f) => Next("Slot", height, gap);

        private RectTransform Next(string name, float height, float gap)
        {
            var rect = UiKit.Rect(name, card, UiKit.TopLeft, Padding, y, inner, height);
            Advance(height + gap);
            if (animate) UiMotion.Enter(rect, new Vector2(0f, -12f), delay += Step);
            return rect;
        }

        private void Advance(float height)
        {
            y -= height;
            card.sizeDelta = new Vector2(card.sizeDelta.x, Bottom - y);
        }

        public ScreenCard Title(string text, int size = 32)
        {
            UiKit.Label(Next("Title", size * 1.3f, 8f), text, size, UiKit.Ink, TextAnchor.MiddleLeft, UiKit.Style.Title);
            return this;
        }

        public ScreenCard Icon(string emoji, float size)
        {
            if (string.IsNullOrEmpty(emoji)) return this;
            UiKit.Icon(UiKit.Rect("Emoji", Next("Icon", size, 6f), UiKit.Left, 0f, 0f, size, size), emoji);
            return this;
        }

        public ScreenCard Text(string text, float height, int size = 17, Color? color = null, UiKit.Style style = UiKit.Style.Body)
        {
            if (string.IsNullOrEmpty(text)) return this;
            UiKit.Label(Next("Text", height, 8f), text, size, color ?? UiKit.Muted, TextAnchor.UpperLeft, style);
            return this;
        }

        /// <summary>Строка «подпись … значение».</summary>
        public ScreenCard Row(string caption, string value, Color? valueColor = null)
        {
            string text = EmojiText.Split(caption, out string icon);
            var row = Next("Row", 32f, 2f);
            UiKit.Fill(UiKit.Rect("Rule", row, UiKit.Bottom, 0f, 0f, inner, 1f), new Color(1f, 1f, 1f, 0.07f));
            UiKit.Icon(UiKit.Rect("Icon", row, UiKit.Left, 0f, 0f, 22f, 22f), icon);
            UiKit.Label(UiKit.Rect("Caption", row, UiKit.Left, 34f, 0f, inner * 0.6f, 30f), text, 17, UiKit.Muted);
            UiKit.Label(UiKit.Rect("Value", row, new Vector2(1f, 0.5f), 0f, 0f, inner * 0.38f, 30f), value, 19,
                valueColor ?? UiKit.Ink, TextAnchor.MiddleRight, UiKit.Style.Bold);
            return this;
        }

        public ScreenCard Space(float height)
        {
            Advance(height);
            return this;
        }

        /// <param name="voters">Кто из напарников уже выбрал этот вариант: бирка в углу.</param>
        public ScreenCard Button(string text, Action onClick, bool primary = true, float height = 48f,
            TextAnchor align = TextAnchor.MiddleCenter, bool enabled = true, string voters = null)
        {
            var rect = Next("Button", height, 8f);
            UiKit.Button(rect, text, primary ? 19 : 16, primary ? UiKit.Accent : UiKit.Soft,
                primary ? Color.white : UiKit.Ink, onClick, enabled: enabled, align: align);
            if (voters != null)
            {
                var tag = new KeyLine("Voters", rect, UiKit.TopRight, 6f, 7f, 22f, 13, UiKit.Night, 9f);
                UiKit.Fill(tag.Root, UiKit.Good, 8f);
                tag.Set(voters);
            }
            return this;
        }
    }
}
