using System.Text.RegularExpressions;
using Gazon.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>
    /// Строка, в которой «[E]» нарисовано клавишей, а «[ЛКМ]» — мышкой. Ширина подстраивается под текст, поэтому подложка — сама строка.
    /// </summary>
    public class KeyLine
    {
        private const float Gap = 7f;
        private static readonly Regex Key = new Regex(@"\[([^\]]{1,7})\]");

        public RectTransform Root { get; }
        private readonly int size;
        private readonly float padding;
        private readonly Color color;
        private string shown;

        public KeyLine(string name, Transform parent, Vector2 anchor, float x, float y, float height, int size, Color color, float padding = 0f)
        {
            Root = UiKit.Rect(name, parent, anchor, x, y, 0f, height);
            this.size = size;
            this.color = color;
            this.padding = padding;
        }

        public static bool HasKeys(string text) => Key.IsMatch(text);

        public void Set(string source)
        {
            string text = Loc.T(source);
            if (text == shown) return;
            shown = text;
            for (int i = Root.childCount - 1; i >= 0; i--)
            {
                var old = Root.GetChild(i).gameObject;
                old.SetActive(false); // Destroy сработает только в конце кадра
                Object.Destroy(old);
            }

            float x = padding;
            int from = 0;
            foreach (Match key in Key.Matches(text))
            {
                Piece(text.Substring(from, key.Index - from), ref x);
                x += Cap(Root, UiKit.Left, x, key.Groups[1].Value, size + 8f) + Gap;
                from = key.Index + key.Length;
            }
            Piece(text.Substring(from), ref x);
            Root.sizeDelta = new Vector2(x - Gap + padding, Root.sizeDelta.y);
        }

        private void Piece(string text, ref float x)
        {
            text = text.Trim();
            if (text.Length == 0) return;
            if (",.:;)".IndexOf(text[0]) >= 0) x -= Gap - 1f; // знак препинания прижимаем к клавише
            var rect = UiKit.Rect("Text", Root, UiKit.Left, x, 0f, 0f, Root.sizeDelta.y);
            var label = UiKit.Label(rect, text, size, color, TextAnchor.MiddleLeft, UiKit.Style.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            float width = Mathf.Ceil(label.preferredWidth);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            x += width + Gap;
        }

        /// <summary>Клавиша: светлая крышка на тёмном основании. Возвращает ширину.</summary>
        public static float Cap(Transform parent, Vector2 anchor, float x, string key, float height)
        {
            if (key == Loc.T("ЛКМ")) return Mouse(parent, anchor, x, height);
            float width = key.Length == 1 ? height : height * 0.6f + key.Length * height * 0.36f;
            var root = UiKit.Rect("Key", parent, anchor, x, 0f, width, height);
            UiKit.Fill(root, new Color32(116, 125, 150, 255), height * 0.26f);
            var top = UiKit.Stretch("Cap", root);
            top.offsetMin = new Vector2(0f, height * 0.14f);
            UiKit.Fill(top, new Color32(240, 243, 250, 255), height * 0.26f);
            UiKit.Label(UiKit.Stretch("Name", top), key, Mathf.RoundToInt(height * (key.Length == 1 ? 0.62f : 0.5f)), UiKit.Night,
                TextAnchor.MiddleCenter, UiKit.Style.Bold);
            return width;
        }

        private static float Mouse(Transform parent, Vector2 anchor, float x, float height)
        {
            float width = height * 0.72f;
            var root = UiKit.Rect("Mouse", parent, anchor, x, 0f, width, height);
            UiKit.Fill(root, new Color32(240, 243, 250, 255), width * 0.45f);
            var button = UiKit.Rect("Left", root, UiKit.TopLeft, 2f, -2f, width / 2f - 3f, height * 0.42f);
            UiKit.Fill(button, UiKit.Pink, width * 0.25f);
            UiKit.Fill(UiKit.Rect("Split", root, UiKit.Top, 0f, 0f, 2f, height * 0.46f), UiKit.Glass);
            return width;
        }
    }
}
