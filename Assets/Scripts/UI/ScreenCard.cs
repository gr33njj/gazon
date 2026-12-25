using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Карточка полноэкранного меню: элементы кладутся сверху вниз, курсор Y ведёт она сама.</summary>
    public class ScreenCard
    {
        private const float Padding = 36f;

        public RectTransform Root { get; }
        private readonly RectTransform card;
        private readonly float inner;
        private float y = -26f;

        public ScreenCard(Transform parent, float width, float height, float dim = 0.55f)
        {
            Root = UiKit.Stretch("Screen", parent);
            UiKit.Fill(Root, new Color(0.05f, 0.06f, 0.1f, dim), blocksClicks: true);
            card = UiKit.Rect("Card", Root, UiKit.Center, 0f, 0f, width, height);
            UiKit.Fill(card, UiKit.Card, 24f);
            inner = width - Padding * 2f;
        }

        private RectTransform Next(string name, float height, float gap)
        {
            var rect = UiKit.Rect(name, card, UiKit.TopLeft, Padding, y, inner, height);
            y -= height + gap;
            return rect;
        }

        public ScreenCard Title(string text, int size = 46)
        {
            UiKit.Label(Next("Title", size * 1.2f, 4f), text, size, UiKit.Accent, TextAnchor.MiddleLeft, UiKit.Style.Title);
            return this;
        }

        public ScreenCard Icon(string emoji, float size)
        {
            UiKit.Icon(UiKit.Rect("Emoji", card, UiKit.TopLeft, Padding, y, size, size), emoji);
            y -= size + 4f;
            return this;
        }

        public ScreenCard Text(string text, float height, int size = 18, Color? color = null, UiKit.Style style = UiKit.Style.Body)
        {
            UiKit.Label(Next("Text", height, 8f), text, size, color ?? UiKit.Muted, TextAnchor.UpperLeft, style);
            return this;
        }

        /// <summary>Строка «подпись … значение».</summary>
        public ScreenCard Row(string caption, string value, Color? valueColor = null)
        {
            string text = EmojiText.Split(caption, out string icon);
            var row = Next("Row", 30f, 4f);
            UiKit.Icon(UiKit.Rect("Icon", row, UiKit.Left, 0f, 0f, 24f, 24f), icon);
            UiKit.Label(UiKit.Rect("Caption", row, UiKit.Left, 34f, 0f, inner * 0.6f, 30f), text, 18, UiKit.Ink);
            UiKit.Label(UiKit.Rect("Value", row, new Vector2(1f, 0.5f), 0f, 0f, inner * 0.38f, 30f), value, 20,
                valueColor ?? UiKit.Ink, TextAnchor.MiddleRight, UiKit.Style.Bold);
            return this;
        }

        public ScreenCard Space(float height)
        {
            y -= height;
            return this;
        }

        public ScreenCard Button(string text, Action onClick, bool primary = true, float height = 50f,
            TextAnchor align = TextAnchor.MiddleCenter, bool enabled = true)
        {
            UiKit.Button(Next("Button", height, 10f), text, primary ? 20 : 17, primary ? UiKit.Accent : UiKit.Soft,
                primary ? Color.white : UiKit.Ink, onClick, enabled: enabled, align: align);
            return this;
        }

        /// <summary>«Подпись  −  7  +». Значение перечитывается после каждого нажатия.</summary>
        public ScreenCard Stepper(string caption, Func<int> get, Action<int> set)
        {
            var row = Next("Stepper", 36f, 6f);
            UiKit.Label(UiKit.Rect("Caption", row, UiKit.Left, 0f, 0f, inner * 0.6f, 36f), caption, 18, UiKit.Ink);
            var right = new Vector2(1f, 0.5f);
            Text value = UiKit.Label(UiKit.Rect("Value", row, right, -46f, 0f, 44f, 36f), get().ToString(), 20,
                UiKit.Ink, TextAnchor.MiddleCenter, UiKit.Style.Bold);
            void Change(int delta)
            {
                set(get() + delta);
                value.text = get().ToString();
            }
            UiKit.Button(UiKit.Rect("Minus", row, right, -94f, 0f, 40f, 36f), "−", 22, UiKit.Soft, UiKit.Ink, () => Change(-1));
            UiKit.Button(UiKit.Rect("Plus", row, right, 0f, 0f, 40f, 36f), "+", 22, UiKit.Soft, UiKit.Ink, () => Change(1));
            return this;
        }
    }
}
