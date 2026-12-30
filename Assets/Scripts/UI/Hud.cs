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
    /// <summary>То, что видно во время смены: верхняя строка, задача, баффы, прицел с подсказкой, реплики клиентов.</summary>
    public class Hud
    {
        private const float LowTime = 20f;

        public RectTransform Root { get; }

        private readonly RectTransform canvas;
        private readonly Text day, time, money, rating, dock, hall, cases;
        private static readonly Color WarnBack = new Color32(168, 98, 0, 235); // белый текст на ярко-жёлтом не читается
        private static readonly Color CrosshairColor = new Color(1f, 1f, 1f, 0.85f);
        private readonly Image clockBack, dayImage, crosshair, beamBack;
        private readonly RectTransform dayFill, casesGroup, holdFill, holdBar, smile;
        private readonly KeyLine objective, prompt, beam, help, purchase, banter;
        private readonly List<Buff> buffs = new List<Buff>();
        private readonly List<Bubble> bubbles = new List<Bubble>();
        private readonly List<Speaker> speakers = new List<Speaker>();
        private readonly List<Rect> taken = new List<Rect>();
        private float shownMoney = float.NaN, moneyFlash;
        private int writtenMoney = int.MinValue;
        private const float TextsEvery = 0.1f;
        private float nextTexts;
        private bool phoneShown, promptEnglish;
        private string shownPrompt;
        private Color flashColor;

        private class Buff
        {
            public RectTransform root;
            public Image back;
            public RawImage icon;
            public KeyLine text;
        }

        private class Bubble
        {
            public RectTransform root, patience;
            public Image background, patienceImage;
            public Text text;
            public string phrase; // из чего собран текст
            public bool english;
        }

        private struct Speaker
        {
            public Customer who;
            public Vector3 view;
            public int rank; // 0 — ждёт ответа у окна, 1 — просто у окна, 2 — болтает
        }

        public Hud(RectTransform canvas)
        {
            this.canvas = canvas;
            Root = UiKit.Stretch("Hud", canvas);

            // Реплики — первыми, чтобы остальной HUD рисовался поверх них.
            for (int i = 0; i < 10; i++) bubbles.Add(CreateBubble());
            for (int i = 0; i < nameTags.Length; i++) nameTags[i] = Pill("NameTag", UiKit.BottomLeft, 0f, 0f, 24f, 13, 10f);

            // Слева — деньги и рейтинг, под ними мелко то, что в зале.
            var wallet = UiKit.Rect("Wallet", Root, UiKit.TopLeft, 16f, -14f, 262f, 46f);
            UiKit.Fill(wallet, UiKit.Glass, 14f);
            money = Counter(wallet, "1f4b0", 12f, 170f, 24f, 22);
            rating = Counter(wallet, "2b50", 178f, 78f, 20f, 18);
            var counts = UiKit.Rect("Counts", Root, UiKit.TopLeft, 16f, -64f, 262f, 28f);
            dock = Counter(counts, "1f4e6", 12f, 64f, 18f, 15);
            hall = Counter(counts, "1f9cd", 82f, 64f, 18f, 15);
            cases = Counter(counts, "1f4f1", 152f, 64f, 18f, 15);
            casesGroup = (RectTransform)cases.transform.parent;

            // По центру — время, полоска оставшейся смены и текущая задача.
            var clock = UiKit.Rect("Clock", Root, UiKit.Top, 0f, -14f, 150f, 62f);
            clockBack = UiKit.Fill(clock, UiKit.Glass, 14f);
            time = UiKit.Label(UiKit.Rect("Time", clock, UiKit.Top, 0f, -4f, 150f, 34f), "", 24, UiKit.Ink, TextAnchor.MiddleCenter, UiKit.Style.Title);
            day = UiKit.Label(UiKit.Rect("Day", clock, UiKit.Top, 0f, -36f, 150f, 16f), "", 12, UiKit.Muted, TextAnchor.MiddleCenter, UiKit.Style.Bold);
            Bar(clock, UiKit.Bottom, 0f, 4f, 118f, 3f, UiKit.AccentText, out dayFill);
            dayImage = dayFill.GetComponent<Image>();
            objective = Pill("Objective", UiKit.Top, 0f, -84f, 34f, 16);

            for (int i = 0; i < 10; i++)
            {
                var buff = new Buff { text = Pill("Buff", UiKit.TopRight, 0f, 0f, 32f, 14, padding: 38f) };
                buff.root = buff.text.Root;
                buff.back = buff.root.GetComponent<Image>();
                buff.icon = UiKit.Icon(UiKit.Rect("Icon", Root, UiKit.TopRight, 0f, 0f, 20f, 20f), null);
                buffs.Add(buff);
            }

            crosshair = UiKit.Fill(UiKit.Rect("Crosshair", Root, UiKit.Center, 0f, 0f, 6f, 6f), CrosshairColor, 3f);
            beam = Pill("Beam", UiKit.Center, 0f, 46f, 34f, 15);
            beamBack = beam.Root.GetComponent<Image>();
            prompt = Pill("Prompt", UiKit.Center, 0f, -58f, 42f, 18);
            holdBar = Bar(Root, UiKit.Center, 0f, -92f, 200f, 8f, UiKit.Good, out holdFill);

            banter = Pill("Banter", UiKit.Center, 0f, -116f, 34f, 17);
            purchase = Pill("Purchase", UiKit.Top, 0f, -124f, 38f, 16);
            smile = UiKit.Rect("Smile", Root, UiKit.Top, 0f, -128f, 72f, 72f);
            UiKit.Icon(smile, "1f601");

            help = Pill("Help", UiKit.BottomRight, -16f, 14f, 36f, 14);
            help.Set("[E] действие  [Q] телефон  [R] улыбка  [X] спиздить  [Esc] пауза");
        }

        private KeyLine Pill(string name, Vector2 anchor, float x, float y, float height, int size, float padding = 14f)
        {
            var line = new KeyLine(name, Root, anchor, x, y, height, size, UiKit.Ink, padding);
            UiKit.Fill(line.Root, UiKit.Glass, 12f);
            return line;
        }

        /// <summary>Иконка с числом. Возвращает подпись, её родитель — вся пара.</summary>
        private static Text Counter(Transform parent, string icon, float x, float width, float iconSize, int size)
        {
            var root = UiKit.Rect("Counter", parent, UiKit.Left, x, 0f, width, iconSize + 10f);
            UiKit.Icon(UiKit.Rect("Icon", root, UiKit.Left, 0f, 0f, iconSize, iconSize), icon);
            var label = UiKit.Label(UiKit.Rect("Text", root, UiKit.Left, iconSize + 7f, 0f, width - iconSize - 7f, iconSize + 10f), "", size, UiKit.Ink,
                TextAnchor.MiddleLeft, UiKit.Style.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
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
            var b = new Bubble { root = UiKit.Rect("Bubble", Root, UiKit.BottomLeft, 0f, 0f, BubbleWidth, BubbleHeight) };
            b.root.pivot = UiKit.Bottom;
            b.background = UiKit.Fill(b.root, UiKit.Card, 14f);
            b.text = UiKit.Label(UiKit.Stretch("Text", b.root, 5f), "", 14, UiKit.Ink, TextAnchor.MiddleCenter, UiKit.Style.Bold);
            Bar(b.root, UiKit.Bottom, 0f, -9f, 110f, 6f, UiKit.Good, out b.patience);
            b.patienceImage = b.patience.GetComponent<Image>();
            b.root.gameObject.SetActive(false);
            return b;
        }

        public void Refresh(string currentPrompt)
        {
            var gm = GameManager.Instance;
            // Строки собираем не каждый кадр: от выброшенных строк браузер замирает на уборке памяти.
            if (Time.unscaledTime >= nextTexts || InputLock.PhoneOpen != phoneShown)
            {
                nextTexts = Time.unscaledTime + TextsEvery;
                phoneShown = InputLock.PhoneOpen;
                RefreshTexts(gm);
                RefreshBuffs();
            }
            SetBar(dayFill, gm.ShiftTimeRemaining / GameManager.ShiftDurationForDay(gm.Day));
            RefreshMoney(gm.Money);

            bool hasPrompt = !string.IsNullOrEmpty(currentPrompt);
            prompt.Root.gameObject.SetActive(hasPrompt);
            if (hasPrompt && (currentPrompt != shownPrompt || Loc.English != promptEnglish))
            {
                shownPrompt = currentPrompt;
                promptEnglish = Loc.English;
                prompt.Set("[E] " + Loc.T(currentPrompt));
            }

            var player = PlayerInteraction.Instance;
            bool holding = player != null && player.IsHolding;
            holdBar.gameObject.SetActive(holding);
            if (holding) SetBar(holdFill, player.HoldProgress01);

            RefreshBeam();
            RefreshBubbles();
            RefreshNameTags();
            RefreshPurchase();

            string said = Banter.Line;
            banter.Root.gameObject.SetActive(said.Length > 0);
            if (said.Length == 0) return;
            banter.Set(said);
            banter.Root.anchoredPosition = new Vector2(InputLock.PhoneOpen ? -187f : 0f, banter.Root.anchoredPosition.y); // телефон справа
        }

        private void RefreshTexts(GameManager gm)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(gm.ShiftTimeRemaining));
            bool hurry = seconds <= LowTime;
            day.text = Loc.F("День {0}", gm.Day);
            time.text = $"{seconds / 60}:{seconds % 60:00}";
            clockBack.color = hurry ? new Color(UiKit.Bad.r, UiKit.Bad.g, UiKit.Bad.b, 0.85f) : UiKit.Glass;
            day.color = hurry ? Color.white : UiKit.Muted;
            dayImage.color = hurry ? Color.white : UiKit.AccentText;
            rating.text = Loc.Rating(gm.Rating);
            dock.text = Box.CountOnDock().ToString();
            hall.text = Customer.CountNotLeaving().ToString();
            casesGroup.gameObject.SetActive(gm.CasesInventory > 0);
            cases.text = gm.CasesInventory.ToString();
            objective.Set(Objective());
            help.Root.gameObject.SetActive(gm.Day == 1 && !InputLock.PhoneOpen); // дальше клавиши есть в настройках
        }

        /// <summary>Деньги докручиваются до нового числа, цвет говорит, радоваться или нет.</summary>
        private void RefreshMoney(float actual)
        {
            if (float.IsNaN(shownMoney)) shownMoney = actual;
            if (Mathf.Abs(shownMoney - actual) > 0.5f)
            {
                flashColor = actual > shownMoney ? UiKit.Good : UiKit.Bad;
                moneyFlash = 1f;
                shownMoney = Mathf.MoveTowards(shownMoney, actual, Mathf.Max(60f, Mathf.Abs(actual - shownMoney) * 8f) * Time.unscaledDeltaTime);
            }
            else
            {
                shownMoney = actual;
                moneyFlash = Mathf.MoveTowards(moneyFlash, 0f, Time.unscaledDeltaTime * 2f);
            }
            int rounded = Mathf.RoundToInt(shownMoney);
            if (rounded != writtenMoney)
            {
                writtenMoney = rounded;
                money.text = rounded + " ₽";
            }
            money.color = Color.Lerp(UiKit.Ink, flashColor, moneyFlash);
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
            beam.Root.gameObject.SetActive(ready);
            if (!ready) return;
            bool human = aim == MondeoScanner.AimKind.Human;
            beamBack.color = human ? UiKit.Bad : UiKit.Glass;
            beam.Set(human ? "[ЛКМ] ОСТОРОЖНО: примешь человека" : "[ЛКМ] Принять товар");
        }

        private void RefreshBuffs()
        {
            var b = PlayerBuffs.Instance;
            smile.gameObject.SetActive(b != null && b.IsSmiling);
            if (b == null) return;

            int used = 0;
            // Туалет напоминает о себе, только когда пора задуматься.
            float level = ToiletController.Instance != null ? ToiletController.Instance.Need : 0f;
            if (level > 0.5f)
                SetBuff(used++, "1f6bd", Loc.F("Терпишь {0}%", Mathf.FloorToInt(level * 100f)), level > 0.85f ? UiKit.Bad : level > 0.7f ? WarnBack : UiKit.Glass);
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
            // Телефон занимает правый край — список уезжает левее и ниже часов.
            float right = InputLock.PhoneOpen ? -390f : -16f, top = InputLock.PhoneOpen ? -130f : -14f;
            for (int i = 0; i < buffs.Count; i++)
            {
                var buff = buffs[i];
                buff.root.gameObject.SetActive(i < used);
                buff.icon.gameObject.SetActive(i < used);
                if (i >= used) continue;
                float y = top - i * 38f;
                buff.root.anchoredPosition = new Vector2(right, y);
                buff.icon.rectTransform.anchoredPosition = new Vector2(right - buff.root.sizeDelta.x + 32f, y - 6f);
            }
        }

        private void SetBuff(int index, string icon, string text) => SetBuff(index, icon, text, UiKit.Glass);

        private void SetBuff(int index, string icon, string text, Color back)
        {
            if (index >= buffs.Count) return;
            UiKit.SetIcon(buffs[index].icon, icon);
            buffs[index].text.Set(text);
            buffs[index].back.color = back;
        }

        // ---------- Общая покупка ----------

        /// <summary>«Данил просит: …» — отвечают, не отрываясь от работы.</summary>
        private void RefreshPurchase()
        {
            var pending = Council.Pending;
            purchase.Root.gameObject.SetActive(pending.Open);
            smile.anchoredPosition = new Vector2(0f, pending.Open ? -172f : -128f);
            if (!pending.Open) return;
            string what = Loc.F("{0} просит: {1}, {2} ₽", Coop.NameAt(pending.author), Council.NameOf(pending.choice), Council.PriceOf(pending.choice));
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, pending.left));
            purchase.Set(pending.AnsweredByMe ? Loc.F("{0}. Ждём остальных, {1} с", what, seconds) : Loc.F("{0} [Y] за [N] против, {1} с", what, seconds));
        }

        // ---------- Напарники ----------

        private readonly KeyLine[] nameTags = new KeyLine[Coop.MaxPlayers - 1];

        /// <summary>Имя над головой: форма у всех одна, а клиенты тоже любят синее.</summary>
        private void RefreshNameTags()
        {
            var camera = Colleague.All.Count > 0 ? Camera.main : null;
            for (int i = 0; i < nameTags.Length; i++)
            {
                var root = nameTags[i].Root;
                var view = camera != null && i < Colleague.All.Count
                    ? camera.WorldToViewportPoint(Colleague.All[i].HeadPosition + Vector3.up * 0.4f) : Vector3.zero;
                bool visible = view.z > 0.3f && !Colleague.All[i].Hidden && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
                root.gameObject.SetActive(visible);
                if (!visible) continue;
                nameTags[i].Set(Colleague.All[i].Name);
                root.anchoredPosition = new Vector2(view.x * canvas.rect.width - root.sizeDelta.x / 2f, view.y * canvas.rect.height);
            }
        }

        // ---------- Реплики ----------

        private const float BubbleWidth = 218f, BubbleHeight = 46f, BubbleGap = 6f;

        /// <summary>
        /// Место сначала получают те, кто у окна, и первым — кто ждёт ответа. Кому не хватило места, того поднимаем выше;
        /// чужая болтовня места не требует: мельче, бледнее, а если загораживает вопрос — молчит.
        /// </summary>
        private void RefreshBubbles()
        {
            int used = 0;
            speakers.Clear();
            taken.Clear();
            taken.Add(new Rect(canvas.rect.width / 2f - 150f, canvas.rect.height - 124f, 300f, 124f)); // часы и задача
            var camera = Camera.main;
            if (camera != null)
                foreach (var c in Customer.Active)
                {
                    bool atWindow = c.State == CustomerState.AtWindow;
                    if (c.Outside || (!atWindow && !c.IsTalking)) continue;
                    var view = camera.WorldToViewportPoint(c.transform.position + Vector3.up * 2.0f);
                    if (view.z <= 0.3f || view.x < -0.1f || view.x > 1.1f || view.y < -0.1f || view.y > 1.1f) continue;
                    speakers.Add(new Speaker { who = c, view = view, rank = !atWindow ? 2 : c.BubbleIsAlert() ? 0 : 1 });
                }
            speakers.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.view.z.CompareTo(b.view.z));

            foreach (var speaker in speakers)
            {
                if (used >= bubbles.Count) break;
                bool chatter = speaker.rank == 2;
                float scale = Mathf.Clamp(6f / speaker.view.z, 0.55f, 1f) * (chatter ? 0.8f : 1f);
                float width = BubbleWidth * scale, height = (BubbleHeight + 10f) * scale;
                // Вьюпорт → координаты канваса: не зависит ни от разрешения, ни от масштаба UI.
                float x = speaker.view.x * canvas.rect.width, y = speaker.view.y * canvas.rect.height;
                if (!chatter) // вопрос не должен уйти за край или под верхние плашки
                {
                    x = Mathf.Clamp(x, width / 2f + 8f, canvas.rect.width - width / 2f - 8f);
                    y = Mathf.Min(y, canvas.rect.height - 130f - height);
                }
                if (!FindPlace(x - width / 2f, ref y, width, height, canPush: !chatter)) continue;

                var c = speaker.who;
                var b = bubbles[used++];
                b.root.anchoredPosition = new Vector2(x, y);
                b.root.localScale = Vector3.one * scale;
                bool alert = speaker.rank == 0;
                b.background.color = alert ? UiKit.Pink : chatter ? UiKit.Glass : UiKit.Card;
                b.text.color = alert ? Color.white : chatter ? UiKit.Muted : UiKit.Ink;
                string phrase = c.CurrentBubble();
                if (phrase != b.phrase || Loc.English != b.english)
                {
                    b.phrase = phrase;
                    b.english = Loc.English;
                    b.text.text = EmojiText.Split(phrase, out _);
                }

                b.patience.parent.gameObject.SetActive(!chatter);
                if (chatter) continue;
                float left = c.Patience / c.MaxPatience;
                SetBar(b.patience, left);
                b.patienceImage.color = left > 0.5f ? UiKit.Good : left > 0.25f ? UiKit.Warn : UiKit.Bad;
            }
            for (int i = 0; i < bubbles.Count; i++) bubbles[i].root.gameObject.SetActive(i < used);
        }

        private bool FindPlace(float x, ref float y, float width, float height, bool canPush)
        {
            // Каждый занятый прямоугольник поднимает не больше раза: после подъёма ниже он уже не мешает.
            for (int pass = 0; pass <= taken.Count; pass++)
            {
                bool free = true;
                foreach (var other in taken)
                {
                    if (x >= other.xMax || x + width <= other.xMin || y >= other.yMax || y + height <= other.yMin) continue;
                    if (!canPush) return false;
                    y = other.yMax + BubbleGap;
                    free = false;
                }
                if (free) break;
            }
            taken.Add(new Rect(x, y, width, height));
            return true;
        }

        private static string Objective()
        {
            var mc = MinigameController.Instance;
            if (mc.BabkaTarget != null) return "Крокодил: жми [1–3]";
            if (mc.EyeTarget != null) return "«Глаз Бога»: жми [1–3]";
            if (mc.QteTarget != null) return "Жми показанную клавишу!";
            if (mc.LiftBox != null) return "Тяжёлая! Долби пробел";
            if (InputLock.ToiletActive) return "Туалет. Телефон — [Q]";
            if (InputLock.SmokeActive) return "Перекур. Очередь копит ненависть.";

            var carried = PlayerInteraction.Instance != null ? PlayerInteraction.Instance.CarriedBox : null;
            if (carried != null && carried.IsReturn) return "Возврат → оранжевый стол";
            if (carried != null && carried.AssignedCell != null) return Loc.F("Коробка → ячейка {0}", carried.AssignedCell.Label);
            if (carried != null) return "Выдай заказ в розовом окне";

            if (ToiletController.Instance != null && ToiletController.Instance.Need > 0.85f)
                return "Срочно в туалет! Дверь у приёмки";

            int late = Box.CountLateLeft();
            if (late > 0) return Loc.F("До конца смены разложи с приёмки: {0}", late);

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
