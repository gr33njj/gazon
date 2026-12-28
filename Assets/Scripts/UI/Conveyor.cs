using System.Collections.Generic;
using Gazon.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Gazon.UI
{
    /// <summary>Лента с посылками под главным меню: сканер просвечивает каждую и выносит приговор.</summary>
    public class Conveyor : MonoBehaviour
    {
        private const float Speed = 70f, Spacing = 215f, BeltHeight = 30f, CleatStep = 44f, TagTime = 1.5f;
        private static readonly (string text, bool bad)[] Verdicts =
        {
            ("ПРИНЯТО", false), ("ПОМЯТО", true), ("ОПЯТЬ ЧЕХОЛ", false), ("ТИКАЕТ", true), ("ПУСТО", true), ("ЧУЖОЕ", true),
            ("ВОЗВРАТ", true), ("ПРИНЯТО", false), ("ЛУЧШЕ НЕ ЗНАТЬ", true)
        };
        private static readonly Vector2[] Sizes =
            { new Vector2(96f, 66f), new Vector2(64f, 52f), new Vector2(118f, 48f), new Vector2(74f, 80f), new Vector2(88f, 58f) };
        private static readonly Color32[] Papers = { new Color32(190, 142, 94, 255), new Color32(168, 122, 78, 255), new Color32(206, 160, 110, 255) };

        private readonly List<RectTransform> parcels = new List<RectTransform>(), cleats = new List<RectTransform>();
        private RectTransform area, sign;
        private Image tagBack, lamp, beam;
        private Text tagText;
        private float shift, tagAge = TagTime;
        private int verdict;

        public static void Create(Transform parent)
        {
            var root = UiKit.Rect("Conveyor", parent, UiKit.Bottom, 0f, 0f, 0f, 150f);
            root.anchorMin = Vector2.zero;
            root.anchorMax = new Vector2(1f, 0f);
            root.gameObject.AddComponent<Conveyor>().Build(root);
        }

        private float Width => area.rect.width;
        private float ScannerX => Width * 0.7f;

        private void Build(RectTransform root)
        {
            area = root;
            var belt = UiKit.Rect("Belt", root, UiKit.Bottom, 0f, 0f, 0f, BeltHeight);
            belt.anchorMin = Vector2.zero;
            belt.anchorMax = new Vector2(1f, 0f);
            UiKit.Fill(belt, new Color32(26, 29, 40, 255));
            // С запасом на самый широкий монитор: сколько видно, столько и едет.
            for (float x = 0f; x < 2800f; x += CleatStep)
            {
                var cleat = UiKit.Rect("Cleat", root, UiKit.BottomLeft, x, 9f, 18f, 4f);
                UiKit.Fill(cleat, new Color32(62, 68, 90, 255));
                cleats.Add(cleat);
            }
            for (int i = 0; i < 13; i++) parcels.Add(Parcel(root, i));

            var post = UiKit.Rect("Scanner", root, UiKit.BottomLeft, 0f, BeltHeight, 14f, 112f);
            post.anchorMin = post.anchorMax = new Vector2(0.7f, 0f);
            UiKit.Fill(post, new Color32(44, 49, 66, 255), 5f);
            lamp = UiKit.Fill(UiKit.Rect("Lamp", post, UiKit.Top, 0f, -8f, 6f, 6f), UiKit.Good, 3f);
            beam = UiKit.Fill(UiKit.Rect("Beam", post, UiKit.Bottom, 0f, 0f, 3f, 90f), UiKit.Bad);

            sign = UiKit.Rect("Verdict", root, UiKit.BottomLeft, 0f, BeltHeight + 120f, 170f, 30f);
            sign.anchorMin = sign.anchorMax = new Vector2(0.7f, 0f);
            sign.pivot = UiKit.Bottom;
            tagBack = UiKit.Fill(sign, UiKit.Good, 8f);
            tagText = UiKit.Label(UiKit.Stretch("Text", sign), "", 14, UiKit.Night, TextAnchor.MiddleCenter, UiKit.Style.Bold);
            sign.gameObject.SetActive(false);
            Place();
        }

        private static RectTransform Parcel(Transform root, int index)
        {
            var size = Sizes[index % Sizes.Length];
            var box = UiKit.Rect("Parcel", root, UiKit.BottomLeft, 0f, BeltHeight, size.x, size.y);
            UiKit.Fill(box, Papers[index % Papers.Length], 4f);
            UiKit.Fill(UiKit.Rect("Lid", box, UiKit.Top, 0f, 0f, size.x, 5f), new Color(1f, 1f, 1f, 0.16f));
            UiKit.Fill(UiKit.Rect("Tape", box, UiKit.Top, 0f, 0f, 13f, size.y), UiKit.Accent);
            var label = UiKit.Rect("Label", box, UiKit.BottomRight, -6f, 6f, 28f, 20f);
            UiKit.Fill(label, new Color32(236, 238, 243, 255), 2f);
            UiKit.Barcode(label, UiKit.Center, 0f, 0f, 22f, 11f, UiKit.Night);
            return box;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), before = shift;
            shift += Speed * dt;
            Place();

            // Посылка под лучом: i-я проходит сканер, когда сдвиг перешагивает её очередное кратное.
            if (Mathf.Floor((shift - ScannerX) / Spacing) > Mathf.Floor((before - ScannerX) / Spacing)) Judge();

            tagAge += dt;
            beam.color = new Color(UiKit.Bad.r, UiKit.Bad.g, UiKit.Bad.b, 0.45f + 0.35f * Mathf.Sin(shift * 0.35f));
            if (tagAge >= TagTime) sign.gameObject.SetActive(false);
            else sign.localScale = Vector3.one * Mathf.Min(1f, 0.6f + tagAge * 4f);
        }

        private void Place()
        {
            float loop = parcels.Count * Spacing;
            for (int i = 0; i < parcels.Count; i++)
                parcels[i].anchoredPosition = new Vector2((shift + i * Spacing) % loop - parcels[i].sizeDelta.x / 2f, BeltHeight);
            for (int i = 0; i < cleats.Count; i++)
                cleats[i].anchoredPosition = new Vector2(i * CleatStep + shift % CleatStep - CleatStep, 9f);
        }

        private void Judge()
        {
            var (text, bad) = Verdicts[verdict++ % Verdicts.Length];
            tagAge = 0f;
            tagText.text = Loc.T(text);
            tagBack.color = bad ? UiKit.Warn : UiKit.Good;
            lamp.color = tagBack.color;
            sign.gameObject.SetActive(true);
        }
    }
}
