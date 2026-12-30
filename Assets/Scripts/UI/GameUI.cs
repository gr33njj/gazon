using System;
using System.Collections.Generic;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Net;
using Gazon.Player;
using Gazon.World;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>
    /// Точка сборки интерфейса на Canvas (uGUI): экраны меню/паузы/итогов, телефон, мини-игры, тосты.
    /// HUD смены — в Hud.cs, кирпичики — в UiKit.cs. Здесь же роутинг клавиш верхнего уровня
    /// (Q/R/X/Esc/1-4/Enter/f-g-h-j-k-l), 1:1 с единым keydown-обработчиком MVP.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        private static readonly KeyCode[] QteKeyCodes =
            { KeyCode.F, KeyCode.G, KeyCode.H, KeyCode.J, KeyCode.K, KeyCode.L };
        private static readonly Predicate<KeyCode> KeyDown = Input.GetKeyDown;
        private static readonly KeyCode[] NumberKeys =
            { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5 };

        private const float ToastSeconds = 3.8f;

        private RectTransform canvas;
        private Hud hud;
        private RectTransform toastRoot;
        private RectTransform screen;       // меню, пауза, итоги и т.п.
        private enum Overlay { None, Characters, Settings, Coop }
        private Overlay overlay;            // что открыто поверх меню или паузы
        private MenuList menu;              // пункты главного меню или паузы
        private RectTransform phone;
        private RectTransform minigame;     // крокодил или «Глаз Бога»
        private RectTransform qte, qteFill;
        private Text qteLetter;
        private RectTransform smoke, smokeFill;
        private RectTransform lift, liftFill, liftTime;
        private RectTransform toilet, toiletFill;

        private Action primaryAction;       // Enter/пробел на текущем экране
        private object shownMinigame;
        private string shownFeedback = "";
        private readonly List<(RectTransform root, float expire)> toasts = new List<(RectTransform, float)>();

        private string currentPrompt = "";
        private string firedReason = "";
        private enum PhoneTab { Reels, Jobs, Food, Shop, Scanner, Premises }
        private PhoneTab phoneTab;
        private MemeData currentReel;
        private readonly JobSearch jobs = new JobSearch();
        private readonly PersonalPhone personal = new PersonalPhone();
        private bool seated; // на унитазе: телефон в руке личный

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            BuildCanvas();
            GameSettings.ApplyVolume();
            MenuMusic.Create();

            gm.OnToast.AddListener(AddToast);
            gm.OnFired.AddListener(reason => firedReason = reason);
            gm.OnStateChanged.AddListener(_ => ShowScreen());
            gm.OnMoneyChanged.AddListener(_ => { if (InputLock.PhoneOpen && phoneTab != PhoneTab.Reels) BuildPhone(); });
            if (PlayerInteraction.Instance != null)
                PlayerInteraction.Instance.OnPromptChanged.AddListener(p => currentPrompt = p);

            ShowScreen();
        }

        private void OnEnable()
        {
            Loc.Changed += RebuildForLanguage;
            Coop.Changed += RefreshLobby;
            Council.Changed += RedrawDecision;
        }

        private void OnDisable()
        {
            Loc.Changed -= RebuildForLanguage;
            Coop.Changed -= RefreshLobby;
            Council.Changed -= RedrawDecision;
        }

        private void BuildCanvas()
        {
            canvas = UiKit.CreateCanvas();
            hud = new Hud(canvas);
            BuildQte();
            BuildSmoke();
            BuildLift();
            BuildToilet();
            toastRoot = UiKit.Stretch("Toasts", canvas);
        }

        /// <summary>Подписи расставляются при создании, поэтому проще собрать интерфейс заново.</summary>
        private void RebuildForLanguage()
        {
            if (canvas == null) return;
            Destroy(canvas.gameObject);
            screen = phone = minigame = null;
            shownMinigame = null;
            toasts.Clear();
            bool settings = overlay == Overlay.Settings; // язык меняют именно оттуда
            BuildCanvas();
            ShowScreen();
            if (settings) ShowSettings(false);
        }

        // ==================== ВВОД ====================

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || canvas == null) return;

            HandleKeys(gm);
            Refresh(gm);
        }

        private void HandleKeys(GameManager gm)
        {
            var mc = MinigameController.Instance;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (overlay == Overlay.Coop && Coop.Active) gm.GoToMenu();
                else if (overlay != Overlay.None) ShowScreen();
                else if (InputLock.PhoneOpen) InputLock.PhoneOpen = false;
                else if (mc.BabkaTarget != null) mc.CloseBabka();
                else if (mc.EyeTarget != null) mc.CloseEye();
                else if (gm.State == GameState.Play || gm.State == GameState.Paused) gm.TogglePause();
                return;
            }

            int number = Array.FindIndex(NumberKeys, KeyDown);
            if (overlay == Overlay.Coop)
            {
                if (Coop.Active && !Coop.Joining && number >= 0 && number < ContentDatabase.Characters.Count) Coop.Pick(number);
                return;
            }
            if (Council.Pending.Open && gm.State == GameState.Play && !InputLock.CoopPause)
            {
                if (Input.GetKeyDown(KeyCode.Y)) Council.Answer(true);
                else if (Input.GetKeyDown(KeyCode.N)) Council.Answer(false);
            }

            if (gm.State == GameState.NightInventory)
            {
                if (number >= 0) Council.Choose("frame:" + number);
                return;
            }

            if (gm.State == GameState.Event)
            {
                var options = ContentDatabase.GetEventOptions(gm.Events.Card.key);
                if (number >= 0 && number < options.Count) Council.Choose("option:" + options[number].key);
                else if (options.Count == 1 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                    Council.Choose("option:" + options[0].key);
                return;
            }

            if (gm.State == GameState.Garage)
            {
                if (number == 0) Council.Choose("sell");
                else if (number > 0 && number <= ContentDatabase.GarageDeals.Count) Council.Choose("deal:" + ContentDatabase.GarageDeals[number - 1].key);
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) Council.Choose("leave");
                return;
            }

            if (gm.State == GameState.Home)
            {
                if (number == ContentDatabase.HomeActivities.Count) Council.Choose("garage");
                if (number >= 0 && number < ContentDatabase.HomeActivities.Count)
                    Council.Choose("evening:" + ContentDatabase.HomeActivities[number].key);
                return;
            }

            if (menu != null)
            {
                menu.HandleKeys();
                return;
            }

            if (overlay == Overlay.Settings) return;

            if (overlay == Overlay.Characters)
            {
                if (number >= 0 && number < ContentDatabase.Characters.Count) Choose(ContentDatabase.Characters[number].key);
                return;
            }

            if (gm.State != GameState.Play)
            {
                if (primaryAction != null && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                    primaryAction();
                return;
            }

            if (mc.QteTarget != null)
            {
                foreach (var key in QteKeyCodes)
                {
                    if (!Input.GetKeyDown(key)) continue;
                    mc.ResolveQte(key.ToString().ToLowerInvariant() == mc.QteKey);
                    return;
                }
                return;
            }

            if (mc.LiftBox != null)
            {
                if (Input.GetKeyDown(KeyCode.Space)) mc.PressLift();
                return;
            }

            if (mc.BabkaTarget != null)
            {
                if (number >= 0 && number < 3) mc.AnswerBabka(number);
                return;
            }

            if (mc.EyeTarget != null)
            {
                if (number >= 0 && number < 3) mc.AnswerEye(number);
                return;
            }

            if (InputLock.SmokeActive || InputLock.Fallen) return;

            if (Input.GetKeyDown(KeyCode.Q))
            {
                if (InputLock.PhoneOpen) InputLock.PhoneOpen = false; else OpenPhone();
                return;
            }

            if (InputLock.PhoneOpen)
            {
                if (!Input.GetKeyDown(KeyCode.F)) return;
                if (seated)
                {
                    personal.Next();
                    Scrolled("personal");
                }
                else if (phoneTab == PhoneTab.Reels) SwipeReel();
                return;
            }

            if (InputLock.ToiletActive) return;

            if (Input.GetKeyDown(KeyCode.R)) Smile();
            if (Input.GetKeyDown(KeyCode.X)) PlayerInteraction.Instance?.TrySteal();
        }

        private static void Smile()
        {
            if (PlayerBuffs.Instance != null && !PlayerBuffs.Instance.TrySmile())
                GameManager.Instance.Toast("😴 Нечем улыбаться. Полистай рилсы [Q]", "warn");
        }

        // ==================== ОБНОВЛЕНИЕ ====================

        private void Refresh(GameManager gm)
        {
            bool playing = gm.State == GameState.Play;
            Show(hud.Root, playing && !InputLock.CoopPause);
            if (playing) hud.Refresh(InputLock.AnyOpen ? "" : currentPrompt);

            if (seated != InputLock.ToiletActive)
            {
                // Сел — телефон достаётся сам, встал — убирается.
                seated = InputLock.ToiletActive;
                Remove(ref phone);
                if (seated) OpenPhone();
                else InputLock.PhoneOpen = false;
            }
            if (InputLock.PhoneOpen && phone == null) BuildPhone();
            if (!InputLock.PhoneOpen && phone != null) Remove(ref phone);

            RefreshMinigame();

            var mc = MinigameController.Instance;
            Show(qte, playing && mc.QteTarget != null);
            if (mc.QteTarget != null)
            {
                qteLetter.text = mc.QteKey.ToUpperInvariant();
                Hud.SetBar(qteFill, 1f - mc.QteElapsed / MinigameController.QteDuration);
            }

            Show(smoke, playing && InputLock.SmokeActive);
            if (InputLock.SmokeActive) Hud.SetBar(smokeFill, SmokeBreakController.Instance.Progress01);

            Show(lift, playing && mc.LiftBox != null);
            if (mc.LiftBox != null)
            {
                Hud.SetBar(liftFill, (float)mc.LiftPresses / MinigameController.LiftPressesNeeded);
                Hud.SetBar(liftTime, 1f - mc.LiftElapsed / MinigameController.LiftDuration);
            }

            Show(toilet, playing && InputLock.ToiletActive);
            if (InputLock.ToiletActive) Hud.SetBar(toiletFill, ToiletController.Instance.Progress01);

            RefreshVoteStatus();
            RefreshToasts();
        }

        private static void Show(RectTransform rect, bool on)
        {
            if (rect.gameObject.activeSelf != on) rect.gameObject.SetActive(on);
        }

        private static void Remove(ref RectTransform rect)
        {
            if (rect != null) Destroy(rect.gameObject);
            rect = null;
        }

        // ==================== ТОСТЫ ====================

        private void AddToast(string message, string kind)
        {
            if (kind == "good") Sfx.Play(Sound.Good, 0.6f);
            else if (kind == "warn") Sfx.Play(Sound.Warn, 0.6f);

            var root = UiKit.Rect("Toast", toastRoot, UiKit.BottomLeft, 16f, 16f, 470f, 48f);
            UiKit.Fill(root, UiKit.Glass, 12f);
            var strip = UiKit.Rect("Strip", root, UiKit.Left, 0f, 0f, 6f, 30f);
            UiKit.Fill(strip, kind == "bad" ? UiKit.Bad : kind == "warn" ? UiKit.Warn : UiKit.Good, 3f);
            string text = EmojiText.Split(message, out string icon);
            UiKit.Icon(UiKit.Rect("Icon", root, UiKit.Left, 14f, 0f, 26f, 26f), icon);
            float left = icon != null ? 50f : 18f;
            if (KeyLine.HasKeys(text))
            {
                var line = new KeyLine("Text", root, UiKit.Left, left, 0f, 48f, 15, UiKit.Ink);
                line.Set(text);
                root.sizeDelta = new Vector2(Mathf.Max(root.sizeDelta.x, left + line.Root.sizeDelta.x + 14f), 48f);
            }
            else UiKit.Label(UiKit.Rect("Text", root, UiKit.Left, left, 0f, 460f - left, 48f), text, text.Length > 90 ? 14 : 16, UiKit.Ink);
            UiMotion.Enter(root, Vector2.zero, duration: 0.2f, scale: 0.92f); // место тостам раздаёт RefreshToasts

            toasts.Add((root, Time.unscaledTime + ToastSeconds));
            if (toasts.Count > 6) RemoveToast(0);
        }

        private void RemoveToast(int index)
        {
            Destroy(toasts[index].root.gameObject);
            toasts.RemoveAt(index);
        }

        private void RefreshToasts()
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
                if (Time.unscaledTime > toasts[i].expire) RemoveToast(i);
            // В смене — столбиком слева снизу; поверх экранов — вверху по центру, чтобы не закрывать карточку.
            // В главном меню там логотип, поэтому над лентой.
            var state = GameManager.Instance.State;
            bool overCard = state != GameState.Play || InputLock.CoopPause;
            for (int i = 0; i < toasts.Count; i++)
            {
                int row = toasts.Count - 1 - i;
                toasts[i].root.anchoredPosition = overCard
                    ? new Vector2((canvas.rect.width - 470f) / 2f, state == GameState.Menu && overlay != Overlay.Coop ? 196f + row * 54f : canvas.rect.height - 56f - row * 50f)
                    : new Vector2(16f, 16f + row * 54f);
            }
            toastRoot.SetAsLastSibling();
        }

        // ==================== ЭКРАНЫ ====================

        private void ShowScreen()
        {
            Remove(ref screen);
            primaryAction = null;
            menu = null;
            overlay = Overlay.None;

            // Итоги дня должны сохранить тост с результатом инвентаризации, остальным чужие тосты ни к чему.
            var state = GameManager.Instance.State;
            if (state != GameState.Play && state != GameState.DaySummary)
                while (toasts.Count > 0) RemoveToast(0);

            DrawState(state);
        }

        private void DrawState(GameState state)
        {
            switch (state)
            {
                case GameState.Play when InputLock.CoopPause: ShowPause(); break;
                case GameState.Menu when Coop.Active: ShowLobby(true); break;
                case GameState.Menu: ShowMenu(); break;
                case GameState.Paused: ShowPause(); break;
                case GameState.NightInventory: ShowNightInventory(); break;
                case GameState.DaySummary: ShowSummary(); break;
                case GameState.Home: ShowHome(); break;
                case GameState.Event: ShowEvent(); break;
                case GameState.Garage: ShowGarage(); break;
                case GameState.Fired: ShowFired(); break;
                case GameState.IrlEnding: ShowIrlEnding(); break;
                case GameState.DreamEnding: ShowDreamEnding(); break;
            }
        }

        private void ShowMenu()
        {
            var gm = GameManager.Instance;
            var save = SaveSystem.Load();
            screen = MainMenu.Create(canvas, save, gm.Purple);
            menu = MenuList.Create(screen, 64f, -206f, save != null ? 5 : 4);
            if (save != null) menu.Add("Продолжить", Loc.F("День {0}, {1} ₽. Очередь помнит вас в лицо.", save.day, Mathf.RoundToInt(save.money)), gm.ContinueGame);
            menu.Add("Начало игры", save != null ? "Новая смена с чистого листа. Старый прогресс сгорит." : "Коробки → полки → розовые окна. Пока у клиентов не кончилось терпение.",
                    ShowCharacters)
                .Add("Мультиплеер", "Страдать вчетвером. Деньги общие, виноваты все.",
                    ShowMultiplayer, badge: "проба")
                .Add("Настройки", "Мышь, звук, графика, язык и управление.", ShowSettings)
                .Add("Выход из игры", "На улицу. Там тоже очередь, но не к вам.", Quit);
        }

        private static void Quit()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                GameManager.Instance.Toast("🚪 Из браузера не выпустим. Закройте вкладку сами, как взрослый человек", "warn");
            else Application.Quit();
        }

        // ---------- Мультиплеер ----------

        private bool redrawing;
        private Text voteStatus;
        private Text pauseCode; // только у хоста

        /// <summary>Проголосовали, купили или изменились числа: та же карточка, но без выезда.</summary>
        private void RedrawDecision()
        {
            var state = GameManager.Instance.State;
            if (InputLock.PhoneOpen && phoneTab != PhoneTab.Reels) BuildPhone();
            if (canvas == null || overlay != Overlay.None || state == GameState.Menu || state == GameState.Play || state == GameState.Paused) return;
            redrawing = true;
            Remove(ref screen);
            DrawState(state);
            redrawing = false;
        }

        private ScreenCard DecisionCard(float width, float dim) => new ScreenCard(canvas, width, dim, animate: !redrawing);

        /// <summary>Кнопка решения; в кооперативе на ней видно, кто уже за.</summary>
        private static ScreenCard Decide(ScreenCard card, string caption, string choice, bool primary = true, float height = 48f,
            TextAnchor align = TextAnchor.MiddleCenter, bool enabled = true) =>
            card.Button(caption, () => Council.Choose(choice), primary, height, align, enabled, Council.VotersFor(choice));

        /// <summary>Внизу карточки: сколько проголосовало и сколько осталось думать.</summary>
        private RectTransform Finish(ScreenCard card)
        {
            voteStatus = null;
            if (Coop.PlayerCount > 1)
            {
                voteStatus = UiKit.Label(card.Slot(24f, 0f), "", 15, UiKit.AccentText, TextAnchor.MiddleLeft, UiKit.Style.Bold);
                RefreshVoteStatus();
            }
            return card.Root;
        }

        private void RefreshVoteStatus()
        {
            if (voteStatus == null) return;
            voteStatus.text = Council.VoteCount == 0 ? Loc.T("Решаем вместе: как большинство, так и будет.")
                : Loc.F("Проголосовали {0} из {1}. Ждём ещё {2} с", Council.VoteCount, Coop.PlayerCount, Mathf.CeilToInt(Council.SecondsLeft));
        }

        private void OpenCoop(Func<RectTransform> build)
        {
            Remove(ref screen);
            menu = null;
            primaryAction = null;
            overlay = Overlay.Coop;
            screen = build();
        }

        private void ShowMultiplayer()
        {
            if (!Coop.Supported)
            {
                GameManager.Instance.Toast("📦 В браузер напарники не помещаются. Мультиплеер — в версии для компьютера", "warn");
                return;
            }
            OpenCoop(() => LobbyScreen.Choose(canvas, () => Complain(Coop.Host()), ShowJoin, ShowScreen));
        }

        private void ShowJoin() => OpenCoop(() => LobbyScreen.EnterAddress(canvas, address => Complain(Coop.Join(address)), ShowMultiplayer));

        private static void Complain(string problem)
        {
            if (problem != null) GameManager.Instance.Toast(problem, "warn");
        }

        private void ShowLobby(bool animate)
        {
            var gm = GameManager.Instance;
            OpenCoop(() => Coop.Joining ? LobbyScreen.Waiting(canvas, gm.GoToMenu) : LobbyScreen.Lobby(canvas, animate, gm.StartCoop, gm.GoToMenu));
        }

        private void RefreshLobby()
        {
            RefreshPauseCode();
            if (canvas != null && Coop.Active && GameManager.Instance.State == GameState.Menu) ShowLobby(false);
        }

        private void ShowSettings() => ShowSettings(true);

        private void ShowSettings(bool animate)
        {
            Remove(ref screen);
            menu = null;
            overlay = Overlay.Settings;
            while (toasts.Count > 0) RemoveToast(0); // иначе закроют переключатели
            screen = SettingsScreen.Create(canvas, ShowScreen, () => ShowSettings(false), animate);
        }

        /// <summary>Выбор персонажа перед новой игрой: все открыты сразу, навыки — таблица characters.</summary>
        private void ShowCharacters()
        {
            Remove(ref screen);
            primaryAction = null;
            menu = null;
            overlay = Overlay.Characters;

            screen = UiKit.Stretch("Characters", canvas);
            UiKit.Fill(screen, new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.72f), blocksClicks: true);
            UiKit.Label(UiKit.Rect("Title", screen, UiKit.Top, 0f, -16f, 1200f, 50f), "кто сегодня на смене?", 30, Color.white,
                TextAnchor.MiddleCenter, UiKit.Style.Title);
            UiKit.Label(UiKit.Rect("Hint", screen, UiKit.Top, 0f, -66f, 1200f, 26f),
                "Уволить можно любого. Начни с того, кого не жалко.", 17, UiKit.Muted, TextAnchor.MiddleCenter);

            var list = ContentDatabase.Characters;
            const float width = 296f, step = 308f;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var card = UiKit.Rect("Character", screen, UiKit.Top, (i - (list.Count - 1) / 2f) * step, -100f, width, 550f);
                UiKit.Fill(card, UiKit.Card, 20f);
                UiMotion.Enter(card, new Vector2(0f, -60f), i * 0.07f, 0.35f);
                string name = EmojiText.Split(c.name, out string icon);
                UiKit.Icon(UiKit.Rect("Icon", card, UiKit.TopLeft, 16f, -14f, 48f, 48f), icon);
                UiKit.Label(UiKit.Rect("Name", card, UiKit.TopLeft, 76f, -12f, 208f, 28f), name, 17, UiKit.Ink,
                    TextAnchor.MiddleLeft, UiKit.Style.Title);
                UiKit.Label(UiKit.Rect("Role", card, UiKit.TopLeft, 76f, -40f, 208f, 24f), c.title, 14, UiKit.Muted);
                Line(card, -74f, 92f, c.story, UiKit.Ink);
                Line(card, -170f, 94f, c.skill, UiKit.Good, "+ +");
                Line(card, -268f, 58f, c.plus, UiKit.Good, "+");
                Line(card, -330f, 58f, c.minus, UiKit.Bad, "−");
                Line(card, -392f, 44f, c.quote, UiKit.Muted);
                Line(card, -440f, 40f, c.goal, UiKit.AccentText, "→");
                string key = c.key;
                UiKit.Button(UiKit.Rect("Choose", card, UiKit.Bottom, 0f, 14f, width - 32f, 44f), Loc.F("[{0}] Выбрать", i + 1), 18,
                    UiKit.Accent, Color.white, () => Choose(key));
            }
            UiKit.Button(UiKit.Rect("Back", screen, UiKit.Bottom, 0f, 16f, 200f, 40f), "← Назад", 17, UiKit.Soft, UiKit.Ink, ShowScreen);
        }

        private static void Line(RectTransform card, float y, float height, string text, Color color, string mark = null)
        {
            float left = mark == null ? 16f : 44f;
            if (mark != null)
                UiKit.Label(UiKit.Rect("Mark", card, UiKit.TopLeft, 14f, y, 30f, 20f), mark, 15, color,
                    TextAnchor.UpperLeft, UiKit.Style.Bold);
            UiKit.Label(UiKit.Rect("Line", card, UiKit.TopLeft, left, y, 296f - left - 14f, height), text, text.Length > 110 ? 14 : 15,
                mark == null ? color : UiKit.Ink, TextAnchor.UpperLeft);
        }

        private static void Choose(string key) => GameManager.Instance.StartNewGame(key);

        private void ShowPause()
        {
            var gm = GameManager.Instance;
            screen = UiKit.Stretch("Screen", canvas);
            UiKit.Fill(screen, new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.4f), blocksClicks: true);
            UiKit.SideShade(screen, 900f);
            var title = UiKit.Rect("Title", screen, UiKit.TopLeft, 64f, -170f, 560f, 64f);
            UiKit.Label(title, "пауза", 50, UiKit.Ink, TextAnchor.MiddleLeft, UiKit.Style.Title);
            UiMotion.Enter(title, new Vector2(-60f, 0f));
            var motto = UiKit.Rect("Motto", screen, UiKit.TopLeft, 64f, -238f, 560f, 26f);
            UiKit.Label(motto, Coop.Active ? "Пауза только у тебя. Напарники и очередь продолжают." : "Очередь не рассасывается даже на обеде.", 17, UiKit.Muted);
            UiMotion.Enter(motto, Vector2.zero, 0.1f);
            pauseCode = null;
            if (Coop.IsHost)
            {
                pauseCode = UiKit.Label(UiKit.Rect("Code", screen, UiKit.TopLeft, 64f, -268f, 560f, 26f), "", 17, UiKit.AccentText, style: UiKit.Style.Bold);
                RefreshPauseCode();
            }
            menu = MenuList.Create(screen, 64f, Coop.IsHost ? -310f : -290f, Coop.IsHost ? 4 : 3)
                .Add("Продолжить", Loc.F("День {0}, на счету {1} ₽.", gm.Day, Mathf.RoundToInt(gm.Money)), gm.TogglePause)
                .Add("Настройки", "Мышь, звук, графика, язык и управление.", ShowSettings);
            if (Coop.IsHost) menu.Add("Скопировать код", "Напарник может зайти и посреди смены.", LobbyScreen.CopyCode);
            menu.Add("В главное меню", Coop.IsHost ? "Смена закроется у всех. Напарники запомнят." : Coop.IsGuest ? "Напарники доработают без тебя. И обсудят."
                    : "День начнётся заново. Клиенты этого не заметят.", gm.GoToMenu);
        }

        /// <summary>Код меняется, если сервер встреч пропадал, поэтому хост видит его и во время смены.</summary>
        private void RefreshPauseCode()
        {
            if (pauseCode != null) pauseCode.text = LobbyScreen.CodeLine();
        }

        private void ShowNightInventory()
        {
            var inventory = NightInventoryController.Instance;
            if (inventory.CurrentFrames == null) return;
            var card = DecisionCard(760f, 0.7f)
                .Title("ночная смена")
                .Text("Инвентаризация: не сходится 1 товар. Пересмотри записи с камер и найди подозрительный кадр.", 48f);
            for (int i = 0; i < inventory.CurrentFrames.Count; i++)
            {
                var frame = inventory.CurrentFrames[i];
                Decide(card, $"📹 [{i + 1}]  {frame.time} — {Loc.T(frame.text)}", "frame:" + i,
                    primary: false, height: 60f, align: TextAnchor.MiddleLeft, enabled: !inventory.Crossed.Contains(i));
            }
            screen = Finish(card);
        }

        private void ShowSummary()
        {
            var gm = GameManager.Instance;
            var card = DecisionCard(540f, 0.45f)
                .Title("смена окончена")
                .Text(Loc.F("День {0}. Ноги отваливаются, но вы держитесь.", gm.Day), 26f)
                .Row("📦 Выдано заказов", gm.ServedCount.ToString())
                .Row("↩ Возвратов обработано", gm.ReturnsDone.ToString())
                .Row("😡 Злых клиентов", gm.AngryCount.ToString())
                .Row("📱 Спижжено", gm.StolenCount.ToString())
                .Row("💸 Штрафы", $"−{Mathf.RoundToInt(gm.FinesTotal)} ₽", UiKit.Bad)
                .Row("💰 Заработано за день", $"{Mathf.RoundToInt(gm.DayEarned)} ₽", UiKit.Good)
                .Row("⭐ Рейтинг", Loc.Rating(gm.Rating))
                .Space(6f)
                .Text(Loc.F("Звание дня: {0}", EmojiText.Split(gm.CurrentRankTitle(), out _)), 28f, 19, UiKit.AccentText, UiKit.Style.Bold);
            Decide(card, "Домой →", "home").Button("В меню", gm.GoToMenu, primary: false, height: 42f);
            primaryAction = () => Council.Choose("home");
            screen = Finish(card);
        }

        private void ShowHome()
        {
            var gm = GameManager.Instance;
            var activities = ContentDatabase.HomeActivities;
            var card = DecisionCard(760f, 0.7f)
                .Title("дома")
                .Text("Вечер. Единственные часы, за которые вас не штрафуют. Чем займёмся?", 32f);
            for (int i = 0; i < activities.Count; i++)
            {
                var activity = activities[i];
                string caption = Loc.T(activity.name);
                string name = EmojiText.Split(caption, out _);
                string emoji = caption.Substring(0, caption.Length - name.Length);
                Decide(card, $"{emoji}[{i + 1}]  {name}. {Loc.T(activity.description)}", "evening:" + activity.key,
                    primary: false, height: 60f, align: TextAnchor.MiddleLeft);
            }
            if (gm.Garage.Open)
                Decide(card, Loc.F("🔧 [{0}]  К Саньку в гараж. Чехол сегодня по {1} ₽, у вас {2}. Палево {3}%",
                        activities.Count + 1, gm.Garage.Price, gm.CasesInventory, gm.Garage.Heat), "garage",
                    primary: false, height: 60f, align: TextAnchor.MiddleLeft);
            // Мечта: пока не хватает — видно, сколько ещё, хватает — кнопка в концовку.
            string goal = gm.Character.goal;
            card.Space(4f).Text(Loc.F("💰 {0}: {1} из {2} ₽", goal, Mathf.FloorToInt(gm.Money), Mathf.RoundToInt(GameManager.DreamPrice)),
                    24f, 17, UiKit.Ink);
            Decide(card, Loc.F("🎁 {0} — {1} ₽", goal, Mathf.RoundToInt(GameManager.DreamPrice)), "dream", height: 44f, enabled: gm.Money >= GameManager.DreamPrice);
            screen = Finish(card);
        }

        /// <summary>Карточка события: утром до открытия или ночью после камер.</summary>
        private void ShowEvent()
        {
            var gm = GameManager.Instance;
            var current = gm.Events.Card;
            var options = ContentDatabase.GetEventOptions(current.key);
            string title = EmojiText.Split(current.title, out string icon);
            var card = DecisionCard(720f, 0.6f)
                .Icon(icon, 56f)
                .Title(title, 24)
                .Text(current.text, 104f, 18, UiKit.Ink);
            for (int i = 0; i < options.Count; i++)
            {
                var option = options[i];
                Decide(card, $"[{i + 1}]  {Loc.T(option.label)}", "option:" + option.key, primary: options.Count == 1,
                    height: 54f, enabled: ShiftEvents.CanChoose(option));
            }
            screen = Finish(card);
        }

        private void ShowGarage()
        {
            var gm = GameManager.Instance;
            var garage = gm.Garage;
            var deals = ContentDatabase.GarageDeals;
            var card = DecisionCard(760f, 0.7f)
                .Title("гараж санька")
                .Text(garage.Quote, 28f, 18, UiKit.Ink)
                .Text(Loc.F("На счету {0} ₽, чехлов {1}. Палево {2}%: с 50% по залу ходит проверяющий, на 100% обыск.",
                    Mathf.FloorToInt(gm.Money), gm.CasesInventory, garage.Heat), 46f)
                .Button(Loc.F("[1]  Продать чехол: +{0} ₽", garage.Price), () => Council.Choose("sell"), height: 50f, enabled: gm.CasesInventory > 0)
                .Text(garage.DealDone ? "Сделка на сегодня была. Санёк устал считать." : "И одна сделка за вечер:", 24f, 16);
            for (int i = 0; i < deals.Count; i++)
            {
                var deal = deals[i];
                string caption = Loc.T(deal.name);
                string name = EmojiText.Split(caption, out _);
                string emoji = caption.Substring(0, caption.Length - name.Length);
                bool owned = (deal.key == "scanner" && garage.HotScanner) || (deal.key == "alibi" && garage.Alibi);
                string price = owned ? Loc.T("Уже есть") : deal.price + " ₽";
                Decide(card, $"{emoji}[{i + 2}]  {name}. {Loc.T(deal.description)} {price}", "deal:" + deal.key,
                    primary: false, height: 56f, align: TextAnchor.MiddleLeft, enabled: garage.CanBuy(deal));
            }
            Decide(card, "Домой, пока не приехали →", "leave", height: 46f);
            screen = Finish(card);
        }

        private void ShowDreamEnding()
        {
            var gm = GameManager.Instance;
            string dimon = gm.Events.ChoiceIn("dimon");
            string debt = dimon == "give" ? "Димон вернул долг до копейки. Чехлами Poco X7 Pro Max 48px."
                : dimon == "refuse" ? "Димон помнит, что вы не заняли. Поздравил, подписался «номер скрыт»." : "";
            string sasha = gm.Events.ChoiceIn("note8") == null ? ""
                : "Димон про чемодан: «Саша? Знал. Хороший был. Временный». Его билет сдали, вернули 25 ₽.";
            screen = new ScreenCard(canvas, 680f, dim: 0.75f)
                .Title("мечта сбылась")
                .Text(gm.Character.goal, 30f, 21, UiKit.Ink, UiKit.Style.Bold)
                .Text(gm.Character.ending, 124f, 19, UiKit.Ink)
                .Text(Loc.F("На счёте осталось {0} ₽. Приложение уже придумывает, за что их списать.", Mathf.FloorToInt(gm.Money)), 48f, 17)
                .Text(debt, 42f, 17)
                .Text(sasha, 46f, 17)
                .Button("Проснуться", gm.GoToMenu)
                .Root;
            primaryAction = gm.GoToMenu;
        }

        private void ShowFired()
        {
            var card = DecisionCard(600f, 0.7f)
                .Title("вы уволены")
                .Text(firedReason, 52f, 19, UiKit.Ink)
                .Text("Единственная вакансия в городе — VILBERIS. Ваш опыт оценили в 50% денег. Чехлы и апгрейды изъяты.", 52f);
            screen = Finish(Decide(card, "Устроиться в Vilberis", "rehire"));
            primaryAction = () => Council.Choose("rehire");
        }

        private void ShowIrlEnding()
        {
            screen = new ScreenCard(canvas, 640f, dim: 0.75f)
                .Title("поздравляем")
                .Text("Вы купили точку ПВЗ в своём городе. Ирл.", 30f, 21, UiKit.Ink, UiKit.Style.Bold)
                .Text("Теперь у вас: ИП, кассовая дисциплина, договор субаренды, проверки, " +
                      "штрафы за дыхание и настоящая газель по вторникам.", 80f, 19, UiKit.Ink)
                .Text("Игра пройдена. Или только началась?", 40f, 19)
                .Button("Проснуться", GameManager.Instance.GoToMenu)
                .Root;
            primaryAction = GameManager.Instance.GoToMenu;
        }

        // ==================== ТЕЛЕФОН ====================

        private void OpenPhone()
        {
            InputLock.PhoneOpen = true;
            if (seated)
            {
                personal.Next();
                return;
            }
            phoneTab = PhoneTab.Reels;
            currentReel = ContentDatabase.RandomMeme();
            jobs.Refresh();
        }

        private void SwipeReel()
        {
            currentReel = ContentDatabase.RandomMeme();
            Scrolled("reels");
        }

        /// <summary>Свайп или отклик: иногда даёт дофамин, у каждого приложения свой шанс (таблица phone_apps).</summary>
        private void Scrolled(string appKey)
        {
            Sfx.Play(Sound.Swipe);
            var app = ContentDatabase.GetPhoneApp(appKey);
            if (UnityEngine.Random.value < app.dopamineChance)
            {
                PlayerBuffs.Instance.GrantDopamine(app.dopamineSeconds);
                GameManager.Instance.Toast(Phrase.F("💊 Дофамин! Улыбка доступна по [R] ({0}с)", app.dopamineSeconds), "good");
            }
            BuildPhone();
        }

        private void BuildPhone()
        {
            bool opening = phone == null;
            Remove(ref phone);
            phone = UiKit.Rect("Phone", canvas, UiKit.BottomRight, -24f, 40f, 350f, 590f);
            UiKit.Fill(phone, new Color32(70, 77, 100, 255), 26f, blocksClicks: true);
            if (opening) UiMotion.Enter(phone, new Vector2(0f, -320f), duration: 0.3f);
            var display = UiKit.Stretch("Display", phone, 5f);
            UiKit.Fill(display, new Color32(16, 18, 27, 255), 22f);

            if (seated)
            {
                personal.Build(display);
                PhoneFooter(display, "Личное. За перегородкой никто не осудит.");
                return;
            }
            Tab(display, 0, "Рилсы", PhoneTab.Reels);
            Tab(display, 1, "haha.ru", PhoneTab.Jobs);
            Tab(display, 2, "Хавчик", PhoneTab.Food);
            Tab(display, 3, "Донат", PhoneTab.Shop);
            Tab(display, 4, "Сканер", PhoneTab.Scanner);
            Tab(display, 5, "Ремонт", PhoneTab.Premises);
            if (phoneTab == PhoneTab.Shop) BuildShop(display);
            else if (phoneTab == PhoneTab.Scanner) BuildScanner(display);
            else if (phoneTab == PhoneTab.Premises) BuildPremises(display);
            else if (phoneTab == PhoneTab.Food) BuildFood(display);
            else if (phoneTab == PhoneTab.Jobs) jobs.Build(display, PhoneRow, () => Scrolled("haha"));
            else BuildReels(display);
            PhoneFooter(display, "ПВЗ тем временем живёт своей жизнью.");
        }

        private static void PhoneFooter(RectTransform display, string joke)
        {
            new KeyLine("Hint", display, UiKit.Bottom, 0f, 28f, 22f, 13, UiKit.Muted).Set("[Q] убрать телефон");
            UiKit.Label(UiKit.Rect("Joke", display, UiKit.Bottom, 0f, 8f, 320f, 18f), joke, 12, UiKit.Muted, TextAnchor.MiddleCenter);
        }

        private void Tab(RectTransform display, int index, string caption, PhoneTab tab)
        {
            bool active = phoneTab == tab;
            UiKit.Button(UiKit.Rect("Tab", display, UiKit.TopLeft, 8f + index * 54.5f, -12f, 52f, 38f), caption, 11,
                active ? UiKit.Accent : UiKit.Soft, active ? Color.white : UiKit.Ink, () =>
                {
                    phoneTab = tab;
                    BuildPhone();
                });
        }

        private static readonly Color PhoneRow = new Color32(32, 36, 51, 255);

        private void BuildReels(RectTransform display)
        {
            var reel = UiKit.Rect("Reel", display, UiKit.Top, 0f, -62f, 310f, 380f);
            UiKit.Fill(reel, new Color32(34, 38, 54, 255), 16f);
            EmojiText.Split(currentReel.emoji, out string icon);
            UiKit.Icon(UiKit.Rect("Emoji", reel, UiKit.Center, 0f, 60f, 130f, 130f), icon);
            UiKit.Label(UiKit.Rect("Text", reel, UiKit.Center, 0f, -90f, 270f, 110f), currentReel.text, 21, Color.white,
                TextAnchor.MiddleCenter, UiKit.Style.Bold);
            UiKit.Button(UiKit.Rect("Swipe", display, UiKit.Top, 0f, -454f, 310f, 48f), "Свайп [F]", 19,
                UiKit.Pink, Color.white, SwipeReel);
        }

        private void BuildFood(RectTransform display)
        {
            var gm = GameManager.Instance;
            float y = -62f;
            foreach (var item in ContentDatabase.Consumables)
            {
                var row = UiKit.Rect("Food", display, UiKit.Top, 0f, y, 310f, 152f);
                UiKit.Fill(row, PhoneRow, 12f);
                string name = EmojiText.Split(item.name, out string icon);
                UiKit.Icon(UiKit.Rect("Icon", row, UiKit.TopLeft, 12f, -12f, 36f, 36f), icon);
                UiKit.Label(UiKit.Rect("Name", row, UiKit.TopLeft, 58f, -12f, 244f, 36f), name, 17, UiKit.Ink,
                    TextAnchor.MiddleLeft, UiKit.Style.Bold);
                UiKit.Label(UiKit.Rect("About", row, UiKit.TopLeft, 12f, -56f, 288f, 44f), item.description, 14,
                    UiKit.Muted, TextAnchor.UpperLeft);
                UiKit.Button(UiKit.Rect("Buy", row, UiKit.Bottom, 0f, 8f, 290f, 36f), Loc.F("Употребить — {0} ₽", item.price), 15,
                    UiKit.Accent, Color.white, () => Council.Choose("food:" + item.key), enabled: gm.Money >= item.price);
                y -= 162f;
            }
        }

        private void BuildScanner(RectTransform display)
        {
            var gm = GameManager.Instance;
            ScannerCard(display, -62f, "Сейчас в руке", gm.Scanner, gm.ReturnSeconds);
            if (!gm.HasNextScanner)
            {
                UiKit.Label(UiKit.Rect("Max", display, UiKit.Top, 0f, -262f, 300f, 70f),
                    "Лучше уже некуда. Дальше только статья.", 15, UiKit.Muted, TextAnchor.MiddleCenter);
                return;
            }

            var next = gm.NextScanner;
            ScannerCard(display, -252f, "Следующий", next, next.returnSeconds * gm.ReturnSeconds / gm.Scanner.returnSeconds);
            UiKit.Button(UiKit.Rect("Buy", display, UiKit.Top, 0f, -442f, 310f, 46f), Loc.F("Купить — {0} ₽", next.price), 17,
                UiKit.Accent, Color.white, () => Council.Choose("scanner"), enabled: gm.Money >= next.price);
        }

        private void BuildPremises(RectTransform display)
        {
            var gm = GameManager.Instance;
            PremisesCard(display, -62f, "Сейчас работаем здесь", gm.Premises);
            if (!gm.HasNextPremises)
            {
                UiKit.Label(UiKit.Rect("Max", display, UiKit.Top, 0f, -262f, 300f, 70f),
                    "Дальше расти некуда: там соседи. Пока живые.", 15, UiKit.Muted, TextAnchor.MiddleCenter);
                return;
            }

            var next = gm.NextPremises;
            PremisesCard(display, -252f, gm.RepairPending ? "Откроется утром" : "Следующий ремонт", next);
            UiKit.Button(UiKit.Rect("Buy", display, UiKit.Top, 0f, -442f, 310f, 46f),
                gm.RepairPending ? "Бригада уже едет" : Loc.F("Нанять бригаду — {0} ₽", next.price), 17, UiKit.Accent, Color.white,
                () => Council.Choose("premises"), enabled: !gm.RepairPending && gm.Money >= next.price);
        }

        private static void PremisesCard(RectTransform display, float y, string caption, PremisesData premises) =>
            UpgradeCard(display, y, caption, premises.name, premises.description,
                Loc.F("Ячеек: {0}, окон: {1}, выплаты +{2}%", premises.cells, premises.windows,
                    Mathf.RoundToInt((premises.payMultiplier - 1f) * 100f)));

        private static void ScannerCard(RectTransform display, float y, string caption, ScannerData scanner, float returnSeconds) =>
            UpgradeCard(display, y, caption, scanner.name, scanner.description,
                Loc.F("Возврат: {0:0.0} сек", returnSeconds));

        private static void UpgradeCard(RectTransform display, float y, string caption, string name, string about, string stats)
        {
            var row = UiKit.Rect("Card", display, UiKit.Top, 0f, y, 310f, 180f);
            UiKit.Fill(row, PhoneRow, 12f);
            UiKit.Label(UiKit.Rect("Caption", row, UiKit.TopLeft, 12f, -8f, 288f, 20f), caption, 13, UiKit.Muted);
            UiKit.Label(UiKit.Rect("Name", row, UiKit.TopLeft, 12f, -30f, 288f, 30f), name, 20, UiKit.Ink,
                TextAnchor.MiddleLeft, UiKit.Style.Bold);
            UiKit.Label(UiKit.Rect("About", row, UiKit.TopLeft, 12f, -66f, 288f, 76f), about, 14, UiKit.Muted,
                TextAnchor.UpperLeft);
            UiKit.Label(UiKit.Rect("Stats", row, UiKit.TopLeft, 12f, -148f, 288f, 24f),
                stats, 14, UiKit.Ink, TextAnchor.MiddleLeft, UiKit.Style.Bold);
        }

        private void BuildShop(RectTransform display)
        {
            var gm = GameManager.Instance;
            float y = -60f;
            foreach (var upgrade in ContentDatabase.ShopUpgrades)
            {
                string key = upgrade.key;
                bool bought = gm.IsUpgradeBought(key);
                var row = UiKit.Rect("Upgrade", display, UiKit.Top, 0f, y, 310f, 112f);
                UiKit.Fill(row, PhoneRow, 12f);
                UiKit.Label(UiKit.Rect("Name", row, UiKit.TopLeft, 12f, -8f, 198f, 24f), upgrade.name, 14, UiKit.Ink,
                    TextAnchor.MiddleLeft, UiKit.Style.Bold);
                UiKit.Label(UiKit.Rect("About", row, UiKit.TopLeft, 12f, -38f, 288f, 68f), upgrade.description, 13,
                    UiKit.Muted, TextAnchor.UpperLeft);
                UiKit.Button(UiKit.Rect("Buy", row, UiKit.TopRight, -8f, -6f, 96f, 30f),
                    bought ? "Куплено" : upgrade.price + " ₽", 15, UiKit.Accent, Color.white,
                    () => Council.Choose("upgrade:" + key), enabled: !bought && gm.Money >= upgrade.price);
                y -= 118f;
            }

            UiKit.Button(UiKit.Rect("Case", display, UiKit.Top, 0f, y, 310f, 42f),
                Loc.F("📱 Продать чехол +150 ₽ ({0} шт.)", gm.CasesInventory), 15, UiKit.GoodFill, Color.white,
                () => Council.Choose("case"), enabled: gm.CasesInventory > 0);
            UiKit.Button(UiKit.Rect("Irl", display, UiKit.Top, 0f, y - 48f, 310f, 42f),
                "🏪 Точка ПВЗ ирл — 400 000 ₽", 15, UiKit.Pink, Color.white,
                () => Council.Choose("irl"), enabled: gm.Money >= GameManager.IrlEndingPrice);
        }

        // ==================== МИНИ-ИГРЫ ====================

        private void RefreshMinigame()
        {
            var mc = MinigameController.Instance;
            object target = mc.BabkaTarget != null ? mc.BabkaTarget : (object)mc.EyeTarget;
            string feedback = mc.BabkaTarget != null ? mc.BabkaFeedback : "";
            if (ReferenceEquals(target, shownMinigame) && feedback == shownFeedback) return;

            shownMinigame = target;
            shownFeedback = feedback;
            Remove(ref minigame);
            if (mc.BabkaTarget != null) BuildBabka(mc);
            else if (mc.EyeTarget != null) BuildEye(mc);
        }

        private RectTransform MinigamePanel(string caption, string text)
        {
            minigame = UiKit.Rect("Minigame", canvas, UiKit.BottomRight, -16f, 52f, 560f, 292f);
            UiKit.Fill(minigame, UiKit.Card, 20f, blocksClicks: true);
            UiMotion.Enter(minigame, new Vector2(60f, 0f), duration: 0.2f);
            string title = EmojiText.Split(caption, out string icon);
            UiKit.Icon(UiKit.Rect("Icon", minigame, UiKit.TopLeft, 24f, -18f, 34f, 34f), icon);
            UiKit.Label(UiKit.Rect("Title", minigame, UiKit.TopLeft, 68f, -16f, 460f, 38f), title, 17, UiKit.Ink,
                TextAnchor.MiddleLeft, UiKit.Style.Title);
            UiKit.Label(UiKit.Rect("Text", minigame, UiKit.TopLeft, 24f, -58f, 512f, 48f), text, 17, UiKit.Muted);
            return minigame;
        }

        private static void Option(RectTransform panel, int index, string caption, Action onClick)
        {
            UiKit.Button(UiKit.Rect("Option", panel, UiKit.Top, 0f, -112f - index * 50f, 512f, 44f),
                $"[{index + 1}]  {caption}", 18, UiKit.Soft, UiKit.Ink, onClick, align: TextAnchor.MiddleLeft);
        }

        private void BuildBabka(MinigameController mc)
        {
            string hint = Loc.F("«Ну это… {0}»", mc.BabkaTarget.Item.hint);
            var panel = MinigamePanel("🧓 Крокодил с бабушкой",
                mc.BabkaFeedback.Length > 0 ? Loc.T(mc.BabkaFeedback) + "\n" + hint : hint);
            for (int i = 0; i < mc.BabkaOptions.Count; i++)
            {
                int index = i;
                Option(panel, i, Loc.T(mc.BabkaOptions[i].name), () => mc.AnswerBabka(index));
            }
        }

        private void BuildEye(MinigameController mc)
        {
            // Цвет словами не подсказываем — кофта теперь видна на самом клиенте.
            var panel = MinigamePanel("👁 «Глаз Бога» (пиратская версия)",
                "Клиент без кода. Посмотри, какая на нём кофта, и найди профиль:");
            for (int i = 0; i < mc.EyeOptions.Count; i++)
            {
                int index = i;
                Option(panel, i, Loc.F("+7 9** ***-**-** · человек в {0} кофте", mc.EyeOptions[i].name), () => mc.AnswerEye(index));
            }
        }

        private void BuildQte()
        {
            qte = UiKit.Rect("Qte", canvas, UiKit.Center, 0f, 110f, 150f, 170f);
            var key = UiKit.Rect("Key", qte, UiKit.Top, 0f, 0f, 130f, 130f);
            UiKit.Fill(key, UiKit.Pink, 24f);
            qteLetter = UiKit.Label(UiKit.Stretch("Letter", key), "F", 72, Color.white, TextAnchor.MiddleCenter, UiKit.Style.Title);
            Hud.Bar(qte, UiKit.Bottom, 0f, 12f, 150f, 14f, Color.white, out qteFill);
            Show(qte, false);
        }

        private void BuildLift()
        {
            lift = UiKit.Rect("Lift", canvas, UiKit.Center, 0f, 120f, 420f, 130f);
            UiKit.Fill(lift, UiKit.Glass, 20f);
            UiKit.Label(UiKit.Rect("Text", lift, UiKit.Top, 0f, -14f, 400f, 40f), "ДОЛБИ ПРОБЕЛ!", 24, Color.white,
                TextAnchor.MiddleCenter, UiKit.Style.Title);
            Hud.Bar(lift, UiKit.Top, 0f, -66f, 360f, 24f, UiKit.Good, out liftFill);
            Hud.Bar(lift, UiKit.Top, 0f, -102f, 360f, 8f, UiKit.Warn, out liftTime);
            Show(lift, false);
        }

        /// <summary>В отличие от перекура экран не затемняем: пусть смотрит на постер.</summary>
        private void BuildToilet()
        {
            toilet = UiKit.Rect("Toilet", canvas, UiKit.Bottom, 60f, 60f, 360f, 84f);
            UiKit.Fill(toilet, UiKit.Glass, 20f);
            UiKit.Label(UiKit.Rect("Text", toilet, UiKit.Top, 0f, -12f, 350f, 34f), "Идёт важный процесс", 17, Color.white,
                TextAnchor.MiddleCenter, UiKit.Style.Title);
            Hud.Bar(toilet, UiKit.Top, 0f, -56f, 300f, 12f, UiKit.Warn, out toiletFill);
            Show(toilet, false);
        }

        private void BuildSmoke()
        {
            smoke = UiKit.Stretch("Smoke", canvas);
            UiKit.Fill(smoke, new Color(0.03f, 0.03f, 0.05f, 0.88f));
            UiKit.Icon(UiKit.Rect("Icon", smoke, UiKit.Center, 0f, 90f, 96f, 96f), "1f6ac");
            UiKit.Label(UiKit.Rect("Text", smoke, UiKit.Center, 0f, 10f, 800f, 40f), "Перекур. ПВЗ «закрыт»", 26,
                Color.white, TextAnchor.MiddleCenter, UiKit.Style.Title);
            Hud.Bar(smoke, UiKit.Center, 0f, -34f, 320f, 14f, UiKit.Warn, out smokeFill);
            Show(smoke, false);
        }
    }
}
