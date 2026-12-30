using System;
using System.Collections.Generic;
using Gazon.Core;
using UnityEngine;

namespace Gazon.UI
{
    /// <summary>Вкладка телефона haha.ru: откликаешься на вакансию и сразу получаешь отказ. Тексты — таблицы vacancies и rejections.</summary>
    public class JobSearch
    {
        private const int Shown = 6;
        private const float RowHeight = 58f, RowStep = 63f;

        private readonly List<int> list = new List<int>(); // какие вакансии сейчас на экране
        private readonly HashSet<int> answered = new HashSet<int>();
        private int applications, lastRejection = -1;
        private string answer = "";

        /// <summary>Телефон достали заново — в ленте другие вакансии.</summary>
        public void Refresh()
        {
            answer = "";
            answered.Clear();
            list.Clear();
            for (int i = 0; i < ContentDatabase.Vacancies.Count; i++) list.Insert(UnityEngine.Random.Range(0, list.Count + 1), i);
            if (list.Count > Shown) list.RemoveRange(Shown, list.Count - Shown);
        }

        private void Apply(int vacancy)
        {
            applications++;
            answer = answered.Add(vacancy) ? ContentDatabase.Vacancies[vacancy].rejection : NextRejection();
        }

        /// <summary>Случайный отказ, но не тот же самый подряд.</summary>
        private string NextRejection()
        {
            int count = ContentDatabase.Rejections.Count;
            if (count == 0) return "";
            lastRejection = lastRejection < 0 || count == 1 ? UnityEngine.Random.Range(0, count)
                : (lastRejection + UnityEngine.Random.Range(1, count)) % count;
            return ContentDatabase.Rejections[lastRejection].text;
        }

        /// <param name="applied">Отклик ушёл, отказ уже пришёл: перерисовать и попытать счастья с дофамином.</param>
        public void Build(RectTransform display, Color rowColor, Action applied)
        {
            var site = UiKit.Rect("Site", display, UiKit.Top, 0f, -57f, 310f, 24f);
            UiKit.Label(UiKit.Rect("Name", site, UiKit.Left, 0f, 0f, 90f, 24f), "haha.ru", 17, UiKit.Pink, style: UiKit.Style.Title);
            UiKit.Label(UiKit.Rect("Motto", site, UiKit.TopRight, 0f, 0f, 220f, 24f), "Вакансии рядом с вами. Работы рядом нет", 10, UiKit.Muted,
                TextAnchor.MiddleRight);
            float y = -86f;
            foreach (int index in list)
            {
                var vacancy = ContentDatabase.Vacancies[index];
                var row = UiKit.Rect("Vacancy", display, UiKit.Top, 0f, y, 310f, RowHeight);
                UiKit.Fill(row, rowColor, 12f);
                EmojiText.Split(vacancy.emoji, out string icon);
                UiKit.Icon(UiKit.Rect("Icon", row, UiKit.Left, 9f, 0f, 28f, 28f), icon);
                Line(row, "Title", -4f, vacancy.title, 13, UiKit.Ink, UiKit.Style.Bold);
                Line(row, "Company", -21f, vacancy.company, 11, UiKit.Muted, UiKit.Style.Body);
                Line(row, "Salary", -37f, vacancy.salary, 11, UiKit.Good, UiKit.Style.Body);
                UiKit.Button(UiKit.Rect("Apply", row, UiKit.TopRight, -7f, -12f, 98f, 34f), "Откликнуться", 11, UiKit.Accent, Color.white, () =>
                {
                    Apply(index);
                    applied();
                });
                y -= RowStep;
            }
            var reply = UiKit.Rect("Reply", display, UiKit.Top, 0f, y, 310f, 62f);
            UiKit.Fill(reply, UiKit.Soft, 12f);
            UiKit.Label(UiKit.Rect("Text", reply, UiKit.Top, 0f, -4f, 290f, 38f),
                answer != "" ? answer : "Ваше резюме видят все. Всем всё равно.", 13, answer != "" ? UiKit.Ink : UiKit.Muted);
            if (answer != "") UiKit.Label(UiKit.Rect("Status", reply, UiKit.BottomLeft, 10f, 3f, 150f, 16f), "Отклик просмотрен: отказ", 10, UiKit.Pink);
            UiKit.Label(UiKit.Rect("Count", reply, UiKit.BottomRight, -10f, 3f, 170f, 16f), Loc.F("Откликов: {0}   Приглашений: 0", applications), 10,
                UiKit.Muted, TextAnchor.MiddleRight);
        }

        private static void Line(RectTransform row, string name, float y, string text, int size, Color color, UiKit.Style style) =>
            UiKit.Label(UiKit.Rect(name, row, UiKit.TopLeft, 45f, y, 158f, 17f), text, size, color, style: style);
    }
}
