using System;
using Gazon.Core;
using Gazon.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Настройки и управление — один экран для главного меню и паузы.</summary>
    public static class SettingsScreen
    {
        private static readonly string[] Keys =
        {
            "[W] [A] [S] [D] ходить", "[Shift] бег", "[Пробел] прыжок", "[E] действие", "[Q] телефон", "[R] улыбка", "[X] спиздить заказ",
            "[1] – [4] ответы", "[Esc] пауза", "[ЛКМ] луч MONDEO, если повезло"
        };

        public static RectTransform Create(Transform parent, Action back, Action redraw, bool animate)
        {
            var root = UiKit.Stretch("Settings", parent);
            UiKit.Fill(root, new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.72f), blocksClicks: true);
            var card = UiKit.Rect("Card", root, UiKit.Center, 0f, 0f, 940f, 540f);
            UiKit.Fill(card, UiKit.Card, 22f);
            UiKit.Fill(UiKit.Rect("Tape", card, UiKit.Top, 0f, 5f, 96f, 10f), UiKit.Accent, 3f);
            if (animate) UiMotion.Enter(card, new Vector2(0f, -26f), duration: 0.22f);
            UiKit.Label(UiKit.Rect("Title", card, UiKit.TopLeft, 36f, -26f, 460f, 42f), "настройки", 30, UiKit.Ink, TextAnchor.MiddleLeft,
                UiKit.Style.Title);

            Level(card, -84f, "Чувствительность мыши", 1, 20, () => GameSettings.Sensitivity, v =>
            {
                GameSettings.Sensitivity = v;
                if (PlayerController.Instance != null) PlayerController.Instance.ReloadSettings();
            });
            Level(card, -157f, "Громкость", 0, 10, () => GameSettings.Volume, v => GameSettings.Volume = v);
            Level(card, -230f, "Музыка в меню", 0, 10, () => GameSettings.Music, v => GameSettings.Music = v);
            Choice(card, -303f, "Графика", "Быстро", "Красиво", GameSettings.Graphics == 2, second =>
            {
                GameSettings.Graphics = second ? 2 : 1;
                redraw();
            });
            Choice(card, -376f, "Язык / Language", "Русский", "English", Loc.English, second =>
            {
                if (Loc.English != second) Loc.English = second; // интерфейс соберётся заново сам
            });
            UiKit.Button(UiKit.Rect("Back", card, UiKit.BottomLeft, 36f, 32f, 412f, 48f), "← Назад", 18, UiKit.Accent, Color.white, back);

            UiKit.Fill(UiKit.Rect("Rule", card, UiKit.Top, 18f, -36f, 1f, 468f), new Color(1f, 1f, 1f, 0.1f));
            UiKit.Label(UiKit.Rect("Keys", card, UiKit.TopLeft, 520f, -26f, 380f, 42f), "управление", 20, UiKit.Muted, TextAnchor.MiddleLeft,
                UiKit.Style.Title);
            for (int i = 0; i < Keys.Length; i++)
                new KeyLine("Key", card, UiKit.TopLeft, 520f, -84f - i * 41f, 34f, 17, UiKit.Ink).Set(Keys[i]);
            return root;
        }

        /// <summary>«−  ▬▬▬▬──  +»: полоска показывает, сколько ещё осталось.</summary>
        private static void Level(Transform card, float y, string caption, int min, int max, Func<int> get, Action<int> set)
        {
            UiKit.Label(UiKit.Rect("Caption", card, UiKit.TopLeft, 36f, y, 300f, 26f), caption, 16, UiKit.Muted);
            var value = UiKit.Label(UiKit.Rect("Value", card, UiKit.TopLeft, 348f, y, 100f, 26f), "", 17, UiKit.Ink, TextAnchor.MiddleRight,
                UiKit.Style.Bold);
            var bar = Hud.Bar(card, UiKit.TopLeft, 90f, y - 43f, 304f, 10f, UiKit.Accent, out var fill);
            bar.GetComponent<Image>().color = UiKit.Soft;
            void Change(int delta)
            {
                if (delta != 0) set(get() + delta);
                value.text = get().ToString();
                Hud.SetBar(fill, (get() - min) / (float)(max - min));
            }
            Change(0);
            UiKit.Button(UiKit.Rect("Minus", card, UiKit.TopLeft, 36f, y - 30f, 42f, 36f), "−", 20, UiKit.Soft, UiKit.Ink, () => Change(-1));
            UiKit.Button(UiKit.Rect("Plus", card, UiKit.TopLeft, 406f, y - 30f, 42f, 36f), "+", 20, UiKit.Soft, UiKit.Ink, () => Change(1));
        }

        private static void Choice(Transform card, float y, string caption, string first, string second, bool isSecond, Action<bool> choose)
        {
            UiKit.Label(UiKit.Rect("Caption", card, UiKit.TopLeft, 36f, y, 412f, 26f), caption, 16, UiKit.Muted);
            void Option(float x, string text, bool active, bool value) =>
                UiKit.Button(UiKit.Rect("Option", card, UiKit.TopLeft, x, y - 30f, 202f, 38f), text, 16, active ? UiKit.Accent : UiKit.Soft,
                    active ? Color.white : UiKit.Muted, () => choose(value));
            Option(36f, first, !isSecond, false);
            Option(246f, second, isSecond, true);
        }
    }
}
