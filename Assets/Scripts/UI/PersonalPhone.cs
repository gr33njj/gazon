using System.Collections.Generic;
using Gazon.Core;
using UnityEngine;

namespace Gazon.UI
{
    /// <summary>
    /// Личный телефон в туалете: у каждого персонажа свои приложения (таблица personal_feed). Листается на [F], мышь свободна —
    /// сидя по-прежнему можно оглядываться. Записи не повторяются, пока не показаны все.
    /// </summary>
    public class PersonalPhone
    {
        private readonly List<PersonalFeedData> left = new List<PersonalFeedData>();
        private PersonalFeedData current;
        private string owner;

        public void Next()
        {
            string character = GameManager.Instance.Character.key;
            if (character != owner)
            {
                owner = character;
                left.Clear();
            }
            if (left.Count == 0) left.AddRange(ContentDatabase.PersonalFeed(character));
            if (left.Count == 0) return;
            string shown = current.text;
            int index = Random.Range(0, left.Count);
            if (left[index].text == shown) index = (index + 1) % left.Count; // колода кончилась и началась с той же записи
            current = left[index];
            left.RemoveAt(index);
        }

        public void Build(RectTransform display)
        {
            UiKit.Label(UiKit.Rect("App", display, UiKit.Top, 0f, -16f, 310f, 34f), current.app, 17, UiKit.Ink, TextAnchor.MiddleCenter,
                UiKit.Style.Title);
            var card = UiKit.Rect("Post", display, UiKit.Top, 0f, -62f, 310f, 380f);
            UiKit.Fill(card, new Color32(34, 38, 54, 255), 16f);
            EmojiText.Split(current.emoji, out string icon);
            UiKit.Icon(UiKit.Rect("Emoji", card, UiKit.Center, 0f, 80f, 110f, 110f), icon);
            UiKit.Label(UiKit.Rect("Text", card, UiKit.Center, 0f, -80f, 274f, 150f), current.text, 21, Color.white, TextAnchor.MiddleCenter,
                UiKit.Style.Bold);
            var next = UiKit.Rect("Next", display, UiKit.Top, 0f, -454f, 310f, 48f);
            UiKit.Fill(next, UiKit.Pink, 12f);
            UiKit.Label(UiKit.Stretch("Text", next), "Дальше [F]", 19, Color.white, TextAnchor.MiddleCenter, UiKit.Style.Bold);
        }
    }
}
