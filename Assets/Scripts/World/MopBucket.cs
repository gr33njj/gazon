using Gazon.Core;
using Gazon.Interaction;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Ведро у входа. Швабру берут на E, лужи с ней оттираются втрое быстрее. Возьмёшь коробку — вернётся сама.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MopBucket : MonoBehaviour, IInteractable
    {
        public static MopBucket Instance { get; private set; }
        public static bool InHands => Instance != null && Instance.taken;
        public static bool Scrubbing => PlayerInteraction.Instance.IsHolding && PlayerInteraction.Instance.Target is Puddle puddle && puddle != null;
        /// <summary>Швабра на смене одна: у кого из напарников она сейчас.</summary>
        private static Colleague Mate => Colleague.All.Find(mate => mate.HasMop);

        [SerializeField] private Transform mop;

        // Концы швабры относительно глаз: несёт тряпкой вперёд, черенок под мышкой.
        private static readonly Vector3 CarryHead = new Vector3(0.62f, -0.3f, 1.25f), CarryGrip = new Vector3(0.3f, -0.85f, 0.2f);
        private static readonly Vector3 ScrubGrip = new Vector3(0.32f, -0.42f, 0.5f);
        private static readonly Vector3 Stick = new Vector3(0.25f, 1.32f, 0.16f); // от тряпки к концу черенка, см. mop() в make_props.py

        // То же у напарника, от его ступней: тряпка у пола.
        private static readonly Vector3 MateHead = new Vector3(0.4f, 0.1f, 0.75f), MateGrip = new Vector3(0.16f, 1.37f, 0.35f);
        private const float MateReach = 2.6f;

        private bool taken, lent;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector3 head, grip;

        private void Awake()
        {
            Instance = this;
            restPosition = mop.localPosition;
            restRotation = mop.localRotation;
        }

        private void LateUpdate()
        {
            if (!taken)
            {
                var mate = Mate;
                if (mate != null) PoseAt(mate);
                else if (lent) Rest();
                return;
            }
            // Схватили в один миг: остаётся у того, кто раньше в списке смены. Так же решит и его компьютер.
            var rival = Mate;
            if (rival != null && rival.Id < Coop.MyPlace)
            {
                Rest();
                GameManager.Instance.Toast(Phrase.F("🧹 Потянули вдвоём. Швабра выбрала: {0}", rival.Name), "warn");
                return;
            }
            // На паузе швабра ждёт в руках, а после смены она уже никому не нужна.
            var state = GameManager.Instance.State;
            if (state != GameState.Play && state != GameState.Paused) Rest();
            else Pose(Mathf.Clamp01(Time.deltaTime * 12f));
        }

        /// <summary>У лужи опускается на неё сама и ездит, пока трут.</summary>
        private void Pose(float follow)
        {
            var player = PlayerInteraction.Instance;
            var eyes = player.HandAnchor.parent;
            Vector3 toHead = eyes.TransformPoint(CarryHead), toGrip = eyes.TransformPoint(CarryGrip);
            if (player.Target is Puddle puddle && puddle != null) // её мог вытереть напарник
            {
                toHead = puddle.transform.position + Vector3.up * 0.02f;
                if (player.IsHolding) toHead += eyes.right * (Mathf.Sin(Time.time * 16f) * 0.22f);
                toGrip = eyes.TransformPoint(ScrubGrip);
            }
            MoveTo(toHead, toGrip, follow);
        }

        private void PoseAt(Colleague mate)
        {
            var body = mate.transform;
            Vector3 toHead = body.TransformPoint(MateHead);
            var puddle = mate.IsScrubbing ? Puddle.Nearest(body.position, MateReach) : null;
            if (puddle != null) toHead = puddle.transform.position + body.right * (Mathf.Sin(Time.time * 16f) * 0.22f);
            mop.gameObject.SetActive(!mate.Hidden);
            MoveTo(toHead, body.TransformPoint(MateGrip), lent ? Mathf.Clamp01(Time.deltaTime * 12f) : 1f);
            lent = true;
        }

        private void MoveTo(Vector3 toHead, Vector3 toGrip, float follow)
        {
            toHead.y = Mathf.Max(toHead.y, 0.02f); // под пол не проваливается
            head = Vector3.Lerp(head, toHead, follow);
            grip = Vector3.Lerp(grip, toGrip, follow);
            mop.position = head;
            mop.rotation = Quaternion.FromToRotation(Stick, grip - head);
            // До дальней лужи черенок не достаёт: подрастает, чтобы не парил сам по себе.
            mop.localScale = Vector3.one * Mathf.Clamp((grip - head).magnitude / Stick.magnitude, 1f, 1.8f);
        }

        public string GetPrompt(PlayerInteraction player)
        {
            if (taken) return "Поставить швабру";
            var mate = Mate;
            if (mate != null) return Loc.F("Швабра занята: {0}", mate.Name);
            return player.CarriedBox == null ? "Взять швабру" : string.Empty;
        }

        public void Interact(PlayerInteraction player)
        {
            if (taken)
            {
                PutBack(byItself: false);
                return;
            }
            if (Mate != null) return;
            taken = true;
            Pose(1f);
            Sfx.Play(Sound.PickUp);
        }

        public void PutBack(bool byItself)
        {
            Rest();
            if (byItself) GameManager.Instance.Toast("🧹 Швабра вернулась в ведро сама. Единственная, кто тут без опозданий.");
            else Sfx.Play(Sound.Place, 0.5f);
        }

        private void Rest()
        {
            taken = lent = false;
            mop.gameObject.SetActive(true);
            mop.localPosition = restPosition;
            mop.localRotation = restRotation;
            mop.localScale = Vector3.one;
        }
    }
}
