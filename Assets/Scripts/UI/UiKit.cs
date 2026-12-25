using System;
using Gazon.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Кирпичики интерфейса: весь Canvas собирается кодом, без префабов (как и сцена — см. SceneBuilder).</summary>
    public static class UiKit
    {
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f), Top = new Vector2(0.5f, 1f),
            TopRight = new Vector2(1f, 1f), Center = new Vector2(0.5f, 0.5f), BottomLeft = Vector2.zero,
            Bottom = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f), Left = new Vector2(0f, 0.5f);

        public static readonly Color Ink = new Color32(28, 32, 44, 255), Muted = new Color32(108, 115, 132, 255),
            Glass = new Color32(20, 24, 36, 205), Card = Color.white, Soft = new Color32(236, 239, 246, 255),
            Pink = new Color32(255, 59, 141, 255), Bad = new Color32(226, 54, 54, 255),
            Warn = new Color32(245, 158, 20, 255), Good = new Color32(30, 165, 90, 255);

        /// <summary>Фирменный цвет: синий gazon или фиолетовый VILBERIS.</summary>
        public static Color Accent => GameManager.Instance != null && GameManager.Instance.Purple
            ? new Color32(140, 40, 190, 255) : new Color32(0, 91, 255, 255);

        private static Font title, body, bold;
        private static Font TitleFont => title != null ? title : title = Resources.Load<Font>("Fonts/RussoOne-Regular");
        private static Font BodyFont => body != null ? body : body = Resources.Load<Font>("Fonts/FiraSans-Medium");
        private static Font BoldFont => bold != null ? bold : bold = Resources.Load<Font>("Fonts/FiraSans-Bold");

        public enum Style { Body, Bold, Title }

        public static RectTransform CreateCanvas()
        {
            var go = new GameObject("Canvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }
            return (RectTransform)go.transform;
        }

        /// <summary>Прямоугольник, прижатый к точке anchor родителя (она же — пивот). Y вверх, как в Unity.</summary>
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public static RectTransform Stretch(string name, Transform parent, float margin = 0f)
        {
            var rect = Rect(name, parent, Center, 0f, 0f, 0f, 0f);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
            return rect;
        }

        /// <summary>Фон. radius = 0 — прямые углы.</summary>
        public static Image Fill(RectTransform rect, Color color, float radius = 0f, bool blocksClicks = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = blocksClicks;
            if (radius > 0f)
            {
                image.sprite = RoundedSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = SpriteRadius / radius;
            }
            return image;
        }

        public static Text Label(RectTransform rect, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, Style style = Style.Body)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = style == Style.Title ? TitleFont : style == Style.Bold ? BoldFont : BodyFont;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = Loc.T(text).Replace(" ₽", "\u00A0₽"); // рубль не отрывается от числа
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        public static RawImage Icon(RectTransform rect, string icon)
        {
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            SetIcon(image, icon);
            return image;
        }

        public static void SetIcon(RawImage image, string icon)
        {
            image.texture = EmojiText.Load(icon);
            image.enabled = image.texture != null;
        }

        /// <summary>Кнопка с подписью; эмодзи в начале подписи становится иконкой слева.</summary>
        public static Button Button(RectTransform rect, string caption, int size, Color color, Color textColor,
            Action onClick, bool enabled = true, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var image = Fill(rect, enabled ? color : Soft, 12f, blocksClicks: true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = enabled;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None; // пробел/Enter не должны повторно жать последнюю кнопку
            button.navigation = navigation;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                Sfx.Play(Sound.Click);
                onClick();
            });

            string text = EmojiText.Split(caption, out string icon);
            var labelRect = Stretch("Label", rect);
            float padding = rect.sizeDelta.x < 100f ? 4f : 14f; // на узких вкладках телефона слова рвались
            labelRect.offsetMin = new Vector2(icon != null ? 46f : padding, 0f);
            labelRect.offsetMax = new Vector2(-padding, 0f);
            Label(labelRect, text, size, enabled ? textColor : Muted, align, Style.Bold);
            if (icon != null) Icon(Rect("Icon", rect, Left, 14f, 0f, 26f, 26f), icon);
            return button;
        }

        // ---------- Скруглённый 9-slice, нарисованный кодом ----------

        private const int SpriteRadius = 24;
        private static Sprite rounded;

        private static Sprite RoundedSprite
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = SpriteRadius * 2 + 4;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(SpriteRadius - x - 0.5f, x + 0.5f - (size - SpriteRadius), 0f);
                        float dy = Mathf.Max(SpriteRadius - y - 0.5f, y + 0.5f - (size - SpriteRadius), 0f);
                        float alpha = Mathf.Clamp01(SpriteRadius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                texture.Apply();
                rounded = Sprite.Create(texture, new Rect(0f, 0f, size, size), Center, 100f, 0,
                    SpriteMeshType.FullRect, Vector4.one * SpriteRadius);
                return rounded;
            }
        }
    }
}
