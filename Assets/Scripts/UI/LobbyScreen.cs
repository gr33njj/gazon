using System;
using Gazon.Core;
using Gazon.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Мультиплеер до начала смены: создать или подключиться, потом кто за кого играет.</summary>
    public static class LobbyScreen
    {
        private const float Width = 620f;

        public static RectTransform Choose(Transform parent, Action create, Action join, Action back) =>
            new ScreenCard(parent, Width)
                .Title("мультиплеер")
                .Text("До четырёх человек, деньги и рейтинг общие, увольняют тоже всех. Один создаёт смену, остальные подключаются по адресу.", 48f)
                .Text("Пока это проба: видно друг друга, общие часы и деньги. Коробки и клиенты есть только у того, кто создал смену.", 48f, color: UiKit.Warn)
                .Button("Создать смену", create)
                .Button("Подключиться", join, primary: false)
                .Button("← Назад", back, primary: false, height: 42f)
                .Root;

        public static RectTransform EnterAddress(Transform parent, Action<string> connect, Action back)
        {
            var card = new ScreenCard(parent, Width)
                .Title("подключиться")
                .Text("Адрес показан на экране у того, кто создал смену. Оба компьютера должны быть в одной сети.", 48f);
            var field = AddressField.Create(card.Slot(54f, 12f), connect);
            card.Button("Подключиться", field.Submit)
                .Button("← Назад", back, primary: false, height: 42f);
            return card.Root;
        }

        public static RectTransform Waiting(Transform parent, Action cancel) =>
            new ScreenCard(parent, Width)
                .Title("стучимся…")
                .Text("Ищем смену по этому адресу. Обычно отвечают сразу.", 28f)
                .Button("Отмена", cancel, primary: false, height: 42f)
                .Root;

        public static RectTransform Lobby(Transform parent, bool animate, Action<bool> start, Action leave)
        {
            var card = new ScreenCard(parent, Width, animate: animate).Title("кто сегодня на смене?");
            if (Coop.IsHost)
            {
                var addresses = Coop.MyAddresses();
                int shown = Mathf.Min(addresses.Count, 3); // у кого стоят VPN, адресов бывает много
                card.Text(Loc.F("Адрес для напарников: {0}", string.Join("  ·  ", addresses.GetRange(0, shown))), 28f, 18, UiKit.Ink, UiKit.Style.Bold)
                    .Text("Windows может спросить про доступ к сети — разреши, иначе до тебя не достучатся.", 28f, 15);
            }
            else card.Text("Ты в деле. Смену начнёт тот, кто её создал.", 28f);

            for (int i = 0; i < ContentDatabase.Characters.Count; i++)
            {
                int character = i;
                bool mine = Coop.IsMine(i), taken = Coop.IsTaken(i);
                string caption = Loc.F(mine ? "[{0}] {1} — это ты" : taken ? "[{0}] {1} — напарник" : "[{0}] {1} — свободно", i + 1, Coop.NameOf(i));
                card.Button(caption, () => Coop.Pick(character), primary: mine, height: 44f, align: TextAnchor.MiddleLeft, enabled: mine || !taken);
            }
            card.Space(10f);
            if (Coop.IsHost)
            {
                var save = SaveSystem.Load();
                if (save != null) card.Button(Loc.F("Продолжить: день {0}, {1} ₽", save.day, Mathf.RoundToInt(save.money)), () => start(false));
                card.Button(save != null ? "Начать заново" : "Начать смену", () => start(true), primary: save == null, height: save == null ? 48f : 42f);
            }
            card.Button("Выйти", leave, primary: false, height: 42f);
            return card.Root;
        }

        /// <summary>Гость между сменами: решает тот, кто создал смену, а мы смотрим ему в затылок.</summary>
        public static RectTransform WaitForHost(Transform parent, GameState state, Action leave) =>
            new ScreenCard(parent, Width)
                .Title(state == GameState.Fired ? "уволены" : "ждём")
                .Text(Reason(state), 52f)
                .Button("Уйти со смены", leave, primary: false, height: 42f)
                .Root;

        private static string Reason(GameState state) => state switch
        {
            GameState.Event => "Напарник читает уведомление от приложения. По лицу видно: не премия.",
            GameState.NightInventory => "Смена окончена. Напарник смотрит камеры и старается не смотреть на тебя.",
            GameState.DaySummary => "Напарник считает деньги. Общие. Шевелит губами.",
            GameState.Home => "Вечер. Напарник решает, как отдохнуть за двоих.",
            GameState.Garage => "Напарник зашёл в гараж к Саньку. Ты ничего не видел.",
            GameState.Fired => "Уволили всех сразу: рейтинг тоже был общий. Напарник ищет новую вывеску.",
            _ => "Напарник дошёл до конца. Титры у него, пакеты у тебя."
        };
    }

    /// <summary>Строка для адреса: цифры, точки и Ctrl+V. Обычное поле ввода Unity не нужно, букв здесь не бывает.</summary>
    public class AddressField : MonoBehaviour
    {
        private const string LastKey = "gazon.coop.address";
        private const int MaxLength = 21; // 255.255.255.255:65535

        private Text label;
        private string typed;
        private Action<string> connect;
        private bool cursorShown;

        public static AddressField Create(RectTransform root, Action<string> connect)
        {
            UiKit.Fill(root, UiKit.Soft, 12f);
            var field = root.gameObject.AddComponent<AddressField>();
            field.connect = connect;
            field.typed = PlayerPrefs.GetString(LastKey, "");
            field.label = UiKit.Label(UiKit.Stretch("Text", root, 14f), "", 24, UiKit.Ink, TextAnchor.MiddleLeft, UiKit.Style.Bold);
            field.Draw();
            return field;
        }

        public void Submit()
        {
            PlayerPrefs.SetString(LastKey, typed);
            connect(typed);
        }

        private void Update()
        {
            string before = typed;
            bool control = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (control && Input.GetKeyDown(KeyCode.V)) Type(GUIUtility.systemCopyBuffer);
            else Type(Input.inputString);
            bool blink = Time.unscaledTime % 1f < 0.5f;
            if (typed != before || blink != cursorShown)
            {
                cursorShown = blink;
                Draw();
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Submit(); // последним: экран после этого исчезнет
        }

        private void Type(string text)
        {
            foreach (char c in text ?? "")
            {
                if (c == '\b') typed = typed.Substring(0, Mathf.Max(0, typed.Length - 1));
                else if (typed.Length >= MaxLength) continue;
                else if (c >= '0' && c <= '9' || c == ':') typed += c;
                else if (c == '.' || c == ',' || c == 'ю') typed += '.'; // русская раскладка
            }
        }

        private void Draw() => label.text = typed + (cursorShown ? "|" : "");
    }
}
