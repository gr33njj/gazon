using System;
using System.Collections.Generic;
using Gazon.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Главное меню: логотип из посылок, пункты слева, накладная справа, внизу едет лента.</summary>
    public class MainMenu : MonoBehaviour
    {
        private const float HopEvery = 1.7f, HopTime = 0.45f, IntroTime = 1.4f;

        private readonly List<(RectTransform tile, Vector2 home)> letters = new List<(RectTransform, Vector2)>();
        private float age;

        public static RectTransform Create(Transform parent, SaveData save, bool purple)
        {
            var root = UiKit.Stretch("Screen", parent);
            UiKit.Fill(root, new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.3f), blocksClicks: true);
            UiKit.SideShade(root, 900f);
            Conveyor.Create(root);
            var menu = root.gameObject.AddComponent<MainMenu>();
            menu.BuildLogo(root, purple ? "vilberis" : "gazon");
            var motto = UiKit.Rect("Motto", root, UiKit.TopLeft, 64f, -150f, 560f, 26f);
            UiKit.Label(motto, "Симулятор ПВЗ. Клиент всегда прав. К сожалению.", 17, UiKit.Muted);
            UiMotion.Enter(motto, Vector2.zero, 0.5f);
            BuildWaybill(root, save);
            return root;
        }

        private void BuildLogo(Transform root, string word)
        {
            float size = word.Length > 6 ? 62f : 84f, step = size + 7f;
            for (int i = 0; i < word.Length; i++)
            {
                var tile = UiKit.Rect("Letter", root, UiKit.TopLeft, 64f + i * step, -52f, size, size);
                UiKit.Fill(tile, UiKit.Accent, 14f);
                UiKit.Fill(UiKit.Rect("Tape", tile, UiKit.Top, 0f, 0f, size * 0.2f, size * 0.13f), new Color(1f, 1f, 1f, 0.28f));
                UiKit.Label(UiKit.Stretch("Text", tile), word[i].ToString(), Mathf.RoundToInt(size * 0.62f), Color.white,
                    TextAnchor.MiddleCenter, UiKit.Style.Title);
                tile.localEulerAngles = new Vector3(0f, 0f, i % 2 == 0 ? 2.5f : -2f);
                letters.Add((tile, tile.anchoredPosition));
                UiMotion.Enter(tile, new Vector2(0f, 190f), i * 0.08f, 0.5f, bounce: true);
            }
        }

        private void Update()
        {
            age += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (age < IntroTime) return;
            // Время от времени одна из букв подпрыгивает, как коробка на стыке ленты.
            float t = age - IntroTime;
            int turn = Mathf.FloorToInt(t / HopEvery);
            float hop = Mathf.Clamp01((t - turn * HopEvery) / HopTime);
            var (tile, home) = letters[turn * 3 % letters.Count];
            tile.anchoredPosition = home + new Vector2(0f, 14f * Mathf.Sin(hop * Mathf.PI));
        }

        /// <summary>Есть сохранение — накладная на сотрудника, нет — вакансия.</summary>
        private static void BuildWaybill(Transform root, SaveData save)
        {
            var paper = UiKit.Rect("Waybill", root, UiKit.TopRight, -56f, -52f, 340f, 316f);
            UiKit.Fill(paper, UiKit.Card, 18f);
            UiKit.Label(UiKit.Rect("Head", paper, UiKit.TopLeft, 24f, -20f, 292f, 28f), save != null ? "накладная" : "вакансия", 20,
                UiKit.Ink, TextAnchor.MiddleLeft, UiKit.Style.Title);
            UiKit.Fill(UiKit.Rect("Rule", paper, UiKit.TopLeft, 24f, -56f, 292f, 2f), UiKit.Accent);
            if (save != null)
            {
                var character = ContentDatabase.GetCharacter(save.character);
                Line(paper, 0, "Груз", EmojiText.Split(character.name, out _));
                Line(paper, 1, "Смена", save.day.ToString());
                Line(paper, 2, "На счету", Mathf.RoundToInt(save.money) + " ₽");
                Line(paper, 3, "Рейтинг", Loc.Rating(save.rating));
            }
            else
            {
                Line(paper, 0, "Опыт", "не нужен");
                Line(paper, 1, "Совесть", "мешает");
                Line(paper, 2, "Соцпакет", "пакет");
                Line(paper, 3, "Карьера", "до стойки и обратно");
            }
            UiKit.Barcode(paper, UiKit.BottomLeft, 24f, 22f, 150f, 40f, new Color(1f, 1f, 1f, 0.55f));
            UiMotion.Enter(paper, new Vector2(80f, 0f), 0.35f, 0.4f);

            var stamp = UiKit.Rect("Stamp", paper, UiKit.BottomRight, -14f, 34f, 150f, 50f);
            UiKit.Fill(stamp, UiKit.Bad, 9f);
            UiKit.Fill(UiKit.Stretch("Inside", stamp, 3f), new Color(UiKit.Card.r, UiKit.Card.g, UiKit.Card.b, 1f), 7f);
            UiKit.Label(UiKit.Stretch("Text", stamp, 5f), save != null ? "ПОКА НЕ УВОЛЕН" : "СРОЧНО", save != null ? 14 : 20, UiKit.Bad,
                TextAnchor.MiddleCenter, UiKit.Style.Bold);
            stamp.localEulerAngles = new Vector3(0f, 0f, 9f);
            UiMotion.Enter(stamp, Vector2.zero, 1f, 0.22f, scale: 2.2f);
        }

        private static void Line(Transform paper, int index, string caption, string value)
        {
            float y = -70f - index * 38f;
            UiKit.Label(UiKit.Rect("Caption", paper, UiKit.TopLeft, 24f, y, 100f, 30f), caption, 15, UiKit.Muted);
            UiKit.Label(UiKit.Rect("Value", paper, UiKit.TopLeft, 120f, y, 196f, 30f), value, 16, UiKit.Ink, TextAnchor.MiddleRight, UiKit.Style.Bold);
        }
    }
}
