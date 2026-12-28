using System;
using System.Collections.Generic;
using Gazon.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Пункты главного меню и паузы: выбранный подсвечен и сдвинут, ниже — пояснение к нему. Мышь или стрелки и Enter.</summary>
    public class MenuList : MonoBehaviour
    {
        private const float Width = 440f, Height = 50f, Step = 54f, Indent = 24f;

        private class Item
        {
            public RectTransform label, strip;
            public Image stripImage;
            public Text text;
            public string hint;
            public Action action;
            public float glow;
        }

        private readonly List<Item> items = new List<Item>();
        private Text hint;
        private int selected;

        public static MenuList Create(Transform parent, float x, float y, int count)
        {
            var root = UiKit.Rect("Menu", parent, UiKit.TopLeft, x, y, Width, count * Step + 60f);
            var list = root.gameObject.AddComponent<MenuList>();
            list.hint = UiKit.Label(UiKit.Rect("About", root, UiKit.TopLeft, 0f, -count * Step - 10f, Width, 48f), "", 16, UiKit.Muted,
                TextAnchor.UpperLeft);
            return list;
        }

        /// <param name="badge">Приписка справа от названия, например «скоро».</param>
        public MenuList Add(string caption, string about, Action action, string badge = null)
        {
            int index = items.Count;
            var root = UiKit.Rect("Item", transform, UiKit.TopLeft, 0f, -index * Step, Width, Height);
            var area = UiKit.Fill(root, Color.clear, blocksClicks: true);
            var strip = UiKit.Rect("Strip", root, UiKit.Left, 0f, 0f, 5f, Height - 8f);
            var item = new Item { strip = strip, stripImage = UiKit.Fill(strip, UiKit.Accent, 8f), hint = about, action = action };
            item.label = UiKit.Rect("Label", root, UiKit.Left, Indent, 0f, Width - Indent, Height);
            item.text = UiKit.Label(item.label, caption, 21, UiKit.Ink, TextAnchor.MiddleLeft, UiKit.Style.Title);
            if (badge != null)
            {
                var tag = new KeyLine("Badge", item.label, UiKit.Left, item.text.preferredWidth + 14f, 0f, 24f, 13, UiKit.Night, 9f);
                UiKit.Fill(tag.Root, UiKit.Warn, 7f);
                tag.Set(badge);
            }

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = area;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() =>
            {
                Select(index);
                Activate();
            });
            root.gameObject.AddComponent<MenuHover>().Entered = () => Select(index);
            items.Add(item);
            UiMotion.Enter(root, new Vector2(-60f, 0f), 0.15f + index * 0.06f, 0.32f);
            if (index == 0) Select(0);
            return this;
        }

        public void Activate()
        {
            Sfx.Play(Sound.Click);
            items[selected].action();
        }

        public void HandleKeys()
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Select((selected + 1) % items.Count);
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Select((selected + items.Count - 1) % items.Count);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) Activate();
        }

        private void Select(int index)
        {
            selected = index;
            hint.text = Loc.T(items[index].hint);
        }

        private void Update()
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                item.glow = Mathf.MoveTowards(item.glow, i == selected ? 1f : 0f, Time.unscaledDeltaTime * 7f);
                float t = item.glow * item.glow * (3f - 2f * item.glow);
                item.strip.sizeDelta = new Vector2(Mathf.Lerp(5f, Width, t), item.strip.sizeDelta.y);
                item.stripImage.color = Color.Lerp(new Color(1f, 1f, 1f, 0.16f), UiKit.Accent, t);
                item.label.anchoredPosition = new Vector2(Indent + 10f * t, 0f);
                item.text.color = Color.Lerp(new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.78f), Color.white, t);
            }
        }
    }

    public class MenuHover : MonoBehaviour, IPointerEnterHandler
    {
        public Action Entered;
        public void OnPointerEnter(PointerEventData data) => Entered();
    }
}
