using Gazon.Core;
using Gazon.Interaction;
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

        [SerializeField] private Transform mop;

        // Концы швабры относительно глаз: несёт тряпкой вперёд, черенок под мышкой.
        private static readonly Vector3 CarryHead = new Vector3(0.62f, -0.3f, 1.25f), CarryGrip = new Vector3(0.3f, -0.85f, 0.2f);
        private static readonly Vector3 ScrubGrip = new Vector3(0.32f, -0.42f, 0.5f);
        private static readonly Vector3 Stick = new Vector3(0.25f, 1.32f, 0.16f); // от тряпки к концу черенка, см. mop() в make_props.py

        private bool taken;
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
            if (!taken) return;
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
            if (player.Target is Puddle puddle)
            {
                toHead = puddle.transform.position + Vector3.up * 0.02f;
                if (player.IsHolding) toHead += eyes.right * (Mathf.Sin(Time.time * 16f) * 0.22f);
                toGrip = eyes.TransformPoint(ScrubGrip);
            }
            toHead.y = Mathf.Max(toHead.y, 0.02f); // под пол не проваливается
            head = Vector3.Lerp(head, toHead, follow);
            grip = Vector3.Lerp(grip, toGrip, follow);
            mop.position = head;
            mop.rotation = Quaternion.FromToRotation(Stick, grip - head);
            // До дальней лужи черенок не достаёт: подрастает, чтобы не парил сам по себе.
            mop.localScale = Vector3.one * Mathf.Clamp((grip - head).magnitude / Stick.magnitude, 1f, 1.8f);
        }

        public string GetPrompt(PlayerInteraction player) =>
            taken ? "Поставить швабру" : player.CarriedBox == null ? "Взять швабру" : string.Empty;

        public void Interact(PlayerInteraction player)
        {
            if (taken)
            {
                PutBack(byItself: false);
                return;
            }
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
            taken = false;
            mop.localPosition = restPosition;
            mop.localRotation = restRotation;
            mop.localScale = Vector3.one;
        }
    }
}
