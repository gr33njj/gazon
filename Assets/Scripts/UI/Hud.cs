using System.Collections.Generic;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Player;
using Gazon.World;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>То, что видно во время смены: верхняя строка, задача, баффы, прицел с подсказкой, реплики клиентов.</summary>
    public class Hud
    {
        private const float LowTime = 20f;

        public RectTransform Root { get; }

        private readonly RectTransform canvas;
        private readonly Text day, time, money, rating, dock, hall, cases, need, objective, prompt;
        private static readonly Color CrosshairColor = new Color(1f, 1f, 1f, 0.85f);
        private readonly Image timePill, needPill, crosshair;
        private readonly RectTransform beamPill;
        private readonly Image beamBack;
        private readonly Text beamLabel;
        private readonly RectTransform promptPill, holdFill, holdBar, smile;
        private readonly List<(RectTransform root, RawImage icon, Text text)> buffs = new List<(RectTransform, RawImage, Text)>();
        private readonly List<Bubble> bubbles = new List<Bubble>();

        private class Bubble
        {
            public RectTransform root, patience;
            public Image background, patienceImage;
            public Text text;
        }

        public Hud(RectTransform canvas)
        {
            this.canvas = canvas;
            Root = UiKit.Stretch("Hud", canvas);

            // Реплики — первыми, чтобы остальной HUD рисовался поверх них.
            for (int i = 0; i < 10; i++) bubbles.Add(CreateBubble());

            float x = 16f;
            day = Pill("1f4c5", 112f, ref x, out _);
            time = Pill("23f1", 100f, ref x, out timePill);
            money = Pill("1f4b0", 140f, ref x, out _);
            rating = Pill("2b50", 90f, ref x, out _);
            dock = Pill("1f4e6", 80f, ref x, out _);
            hall = Pill("1f9cd", 80f, ref x, out _);
            cases = Pill("1f4f1", 80f, ref x, out _);
            need = Pill("1f6bd", 100f, ref x, out needPill); // 🚽

            var objectivePill = UiKit.Rect("Objective", Root, UiKit.TopLeft, 16f, -62f, 460f, 40f);
            UiKit.Fill(objectivePill, UiKit.Accent, 12f);
            var objectiveText = UiKit.Stretch("Text", objectivePill);
            objectiveText.offsetMin = new Vector2(14f, 0f);
            objective = UiKit.Label(objectiveText, "", 17, Color.white, TextAnchor.MiddleLeft, UiKit.Style.Bold);

            for (int i = 0; i < 9; i++)
            {
                var pill = UiKit.Rect("Buff", Root, UiKit.TopRight, -16f, -16f - i * 42f, 260f, 36f);
                UiKit.Fill(pill, UiKit.Glass, 12f);
                var icon = UiKit.Icon(UiKit.Rect("Icon", pill, UiKit.Left, 10f, 0f, 22f, 22f), null);
                var text = UiKit.Label(UiKit.Rect("Text", pill, UiKit.Left, 40f, 0f, 214f, 36f), "", 16, Color.white);
                buffs.Add((pill, icon, text));
            }

            crosshair = UiKit.Fill(UiKit.Rect("Crosshair", Root, UiKit.Center, 0f, 0f, 6f, 6f), CrosshairColor, 3f);
            beamPill = UiKit.Rect("Beam", Root, UiKit.Center, 0f, 46f, 390f, 32f);
            beamBack = UiKit.Fill(beamPill, UiKit.Glass, 10f);
            beamLabel = UiKit.Label(UiKit.Stretch("Text", beamPill), "", 16, Color.white, TextAnchor.MiddleCenter, UiKit.Style.Bold);

            promptPill = UiKit.Rect("Prompt", Root, UiKit.Center, 0f, -58f, 420f, 40f);
            UiKit.Fill(promptPill, UiKit.Glass, 12f);
            var key = UiKit.Rect("Key", promptPill, UiKit.Left, 6f, 0f, 28f, 28f);
            UiKit.Fill(key, Color.white, 8f);
            UiKit.Label(UiKit.Stretch("E", key), "E", 18, UiKit.Ink, TextAnchor.MiddleCenter, UiKit.Style.Bold);
            var promptText = UiKit.Stretch("Text", promptPill);
            promptText.offsetMin = new Vector2(34f, 0f);
            prompt = UiKit.Label(promptText, "", 18, Color.white, TextAnchor.MiddleCenter, UiKit.Style.Bold);

            holdBar = Bar(Root, UiKit.Center, 0f, -92f, 200f, 10f, UiKit.Good, out holdFill);

            smile = UiKit.Rect("Smile", Root, UiKit.Top, 0f, -66f, 72f, 72f);
            UiKit.Icon(smile, "1f601");

            var keys = UiKit.Rect("Keys", Root, UiKit.BottomRight, -16f, 12f, 510f, 28f);
            UiKit.Fill(keys, UiKit.Glass, 10f);
            UiKit.Label(UiKit.Stretch("Text", keys),
                "E действие · Q телефон · R улыбка · X спиздить · Shift бег · Esc пауза", 14,
                Color.white, TextAnchor.MiddleCenter);
        }

        private Text Pill(string icon, float width, ref float x, out Image background)
        {
            var pill = UiKit.Rect("Pill", Root, UiKit.TopLeft, x, -16f, width, 38f);
            background = UiKit.Fill(pill, UiKit.Glass, 12f);
            UiKit.Icon(UiKit.Rect("Icon", pill, UiKit.Left, 10f, 0f, 22f, 22f), icon);
            x += width + 8f;
            return UiKit.Label(UiKit.Rect("Text", pill, UiKit.Left, 40f, 0f, width - 46f, 38f), "", 18, Color.white,
                TextAnchor.MiddleLeft, UiKit.Style.Bold);
        }

        public static RectTransform Bar(Transform parent, Vector2 anchor, float x, float y, float w, float h,
            Color color, out RectTransform fill)
        {
            var back = UiKit.Rect("Bar", parent, anchor, x, y, w, h);
            UiKit.Fill(back, new Color(0f, 0f, 0f, 0.45f));
            fill = UiKit.Stretch("Fill", back);
            UiKit.Fill(fill, color);
            return back;
        }

        public static void SetBar(RectTransform fill, float value01) => fill.anchorMax = new Vector2(Mathf.Clamp01(value01), 1f);

        private Bubble CreateBubble()
        {
            var b = new Bubble { root = UiKit.Rect("Bubble", Root, UiKit.BottomLeft, 0f, 0f, 190f, 46f) };
            b.root.pivot = UiKit.Bottom;
            b.background = UiKit.Fill(b.root, Color.white, 14f);
            b.text = UiKit.Label(UiKit.Stretch("Text", b.root, 5f), "", 15, UiKit.Ink, TextAnchor.MiddleCenter, UiKit.Style.Bold);
            Bar(b.root, UiKit.Bottom, 0f, -9f, 110f, 6f, UiKit.Good, out b.patience);
            b.patienceImage = b.patience.GetComponent<Image>();
            b.root.gameObject.SetActive(false);
            return b;
        }

        public void Refresh(string currentPrompt)
        {
            var gm = GameManager.Instance;
            int seconds = Mathf.Max(0, Mathf.CeilToInt(gm.ShiftTimeRemaining));
            day.text = Loc.F("День {0}", gm.Day);
            time.text = $"{seconds / 60}:{seconds % 60:00}";
            timePill.color = seconds <= LowTime ? UiKit.Bad : UiKit.Glass;
            money.text = Mathf.RoundToInt(gm.Money) + " ₽";
            rating.text = Loc.Rating(gm.Rating);
            dock.text = Box.CountOnDock().ToString();
            hall.text = Customer.CountNotLeaving().ToString();
            cases.text = gm.CasesInventory.ToString();
            if (ToiletController.Instance != null)
            {
                float level = ToiletController.Instance.Need;
                need.text = Mathf.FloorToInt(level * 100f) + "%";
                needPill.color = level > 0.85f ? UiKit.Bad : level > 0.6f ? UiKit.Warn : UiKit.Glass;
            }
            objective.text = Loc.T(Objective());

            bool hasPrompt = !string.IsNullOrEmpty(currentPrompt);
            promptPill.gameObject.SetActive(hasPrompt);
            if (hasPrompt) prompt.text = Loc.T(currentPrompt);

            var player = PlayerInteraction.Instance;
            bool holding = player != null && player.IsHolding;
            holdBar.gameObject.SetActive(holding);
            if (holding) SetBar(holdFill, player.HoldProgress01);

            RefreshBeam();
            RefreshBuffs();
            RefreshBubbles();
        }

        /// <summary>Прицел MONDEO: зелёный — товар, красный — человек.</summary>
        private void RefreshBeam()
        {
            var mondeo = MondeoScanner.Instance;
            bool owned = mondeo != null && mondeo.Owned;
            var aim = owned ? mondeo.Aim : MondeoScanner.AimKind.None;
            crosshair.color = aim == MondeoScanner.AimKind.Human ? UiKit.Bad : aim == MondeoScanner.AimKind.Goods ? UiKit.Good : CrosshairColor;
            crosshair.rectTransform.sizeDelta = Vector2.one * (aim == MondeoScanner.AimKind.None ? 6f : 12f);

            bool ready = aim != MondeoScanner.AimKind.None && mondeo.CooldownLeft <= 0f;
            beamPill.gameObject.SetActive(ready);
            if (!ready) return;
            bool human = aim == MondeoScanner.AimKind.Human;
            beamBack.color = human ? UiKit.Bad : UiKit.Glass;
            beamLabel.text = Loc.T(human ? "[ЛКМ] ОСТОРОЖНО: примешь человека" : "[ЛКМ] Принять товар");
        }

        private void RefreshBuffs()
        {
            var b = PlayerBuffs.Instance;
            smile.gameObject.SetActive(b != null && b.IsSmiling);
            if (b == null) return;

            int used = 0;
            foreach (var (icon, text) in GameManager.Instance.Events.Status()) SetBuff(used++, icon, text);
            if (b.Dopamine > 0f) SetBuff(used++, "1f48a", Loc.F("Дофамин {0}с — улыбка [R]", Mathf.CeilToInt(b.Dopamine)));
            if (b.IsSmiling) SetBuff(used++, "1f601", Loc.F("Улыбаешься {0}с", Mathf.CeilToInt(b.Smiling)));
            if (b.HasSpeedBuff) SetBuff(used++, "26a1", Loc.F("Энергетик {0}с", Mathf.CeilToInt(b.SpeedBuff)));
            if (b.Chacha > 0f) SetBuff(used++, "1f9c0", Loc.F("Чача с сырком {0}с", Mathf.CeilToInt(b.Chacha)));
            if (b.Vape > 0f) SetBuff(used++, "1f33f", Loc.F("Одноразка {0}с", Mathf.CeilToInt(b.Vape)));
            var mondeo = MondeoScanner.Instance;
            if (mondeo != null && mondeo.Owned)
            {
                if (mondeo.Locked) SetBuff(used++, "26a0", Loc.T("MONDEO на проверке"));
                else if (mondeo.CooldownLeft > 0f) SetBuff(used++, "1f4e6", Loc.F("MONDEO: заряд {0}с", Mathf.CeilToInt(mondeo.CooldownLeft)));
            }
            for (int i = 0; i < buffs.Count; i++)
            {
                buffs[i].root.gameObject.SetActive(i < used);
                // Телефон занимает правый край — список уезжает левее и ниже верхних плашек.
                buffs[i].root.anchoredPosition = InputLock.PhoneOpen
                    ? new Vector2(-390f, -62f - i * 42f)
                    : new Vector2(-16f, -16f - i * 42f);
            }
        }

        private void SetBuff(int index, string icon, string text)
        {
            UiKit.SetIcon(buffs[index].icon, icon);
            buffs[index].text.text = text;
        }

        private void RefreshBubbles()
        {
            var camera = Camera.main;
            int used = 0;
            if (camera != null)
            {
                foreach (var c in Customer.Active)
                {
                    if (used >= bubbles.Count) break;
                    if (c.Outside || (c.State == CustomerState.Leaving && !c.IsTalking)) continue;
                    var view = camera.WorldToViewportPoint(c.transform.position + Vector3.up * 2.0f);
                    if (view.z <= 0.3f || view.x < -0.1f || view.x > 1.1f || view.y < -0.1f || view.y > 1.1f) continue;

                    var b = bubbles[used++];
                    // Вьюпорт → координаты канваса: не зависит ни от разрешения, ни от масштаба UI.
                    b.root.anchoredPosition = new Vector2(view.x * canvas.rect.width, view.y * canvas.rect.height);
                    b.root.localScale = Vector3.one * Mathf.Clamp(6f / view.z, 0.55f, 1f);

                    bool alert = c.BubbleIsAlert();
                    b.background.color = alert ? UiKit.Pink : Color.white;
                    b.text.color = alert ? Color.white : UiKit.Ink;
                    b.text.text = EmojiText.Split(c.CurrentBubble(), out _);

                    bool waiting = c.State == CustomerState.AtWindow;
                    b.patience.parent.gameObject.SetActive(waiting);
                    if (waiting)
                    {
                        float left = c.Patience / c.MaxPatience;
                        SetBar(b.patience, left);
                        b.patienceImage.color = left > 0.5f ? UiKit.Good : left > 0.25f ? UiKit.Warn : UiKit.Bad;
                    }
                }
            }
            for (int i = 0; i < bubbles.Count; i++) bubbles[i].root.gameObject.SetActive(i < used);
        }

        private static string Objective()
        {
            var mc = MinigameController.Instance;
            if (mc.BabkaTarget != null) return "Крокодил: жми [1–3]";
            if (mc.EyeTarget != null) return "«Глаз Бога»: жми [1–3]";
            if (mc.QteTarget != null) return "Жми показанную клавишу!";
            if (mc.LiftBox != null) return "Тяжёлая! Долби пробел";
            if (InputLock.ToiletActive) return "Туалет. Рилсы — [Q]";
            if (InputLock.SmokeActive) return "Перекур. Очередь копит ненависть.";

            var carried = PlayerInteraction.Instance != null ? PlayerInteraction.Instance.CarriedBox : null;
            if (carried != null && carried.IsReturn) return "Возврат → оранжевый стол";
            if (carried != null && carried.AssignedCell != null) return Loc.F("Коробка → ячейка {0}", carried.AssignedCell.Label);
            if (carried != null) return "Выдай заказ в розовом окне";

            if (ToiletController.Instance != null && ToiletController.Instance.Need > 0.85f)
                return "Срочно в туалет! Дверь у приёмки";

            int late = Box.CountLateLeft();
            if (late > 0) return Loc.F("Поздняя поставка: разложи ещё {0} до конца смены", late);

            var waiting = new List<string>();
            foreach (var c in Customer.Active)
            {
                if (c.State != CustomerState.AtWindow) continue;
                if (!c.Guessed) return "Бабушка у окна ждёт крокодила";
                if (c.OrderBox != null && c.OrderBox.AssignedCell != null) waiting.Add(c.OrderBox.AssignedCell.Label);
            }
            if (waiting.Count > 0) return Loc.F("Ждут: {0}", string.Join(", ", waiting));

            int onDock = Box.CountOnDock();
            return onDock > 0 ? Loc.F("Разложи коробки с приёмки: {0}", onDock) : "Передышка. Ненадолго.";
        }
    }
}
