using System.Collections.Generic;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Net;
using Gazon.World;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>Напарник за другим компьютером: тело, которое повторяет присланное. Столкнуться с ним нельзя: в проходе за стойкой не разойтись.</summary>
    public class Colleague : MonoBehaviour, ICrewMember, IWorker
    {
        private const float TooClose = 0.45f;    // прошли сквозь друг друга: изнутри напарника ничего не видно

        private static readonly Vector3 HandsAt = new Vector3(0f, 1.05f, 0.45f);

        public static readonly List<Colleague> All = new List<Colleague>();

        private CharacterAnimator animator;
        private CrewPose pose;
        private readonly RemoteClock clock = new RemoteClock();
        private readonly SmoothPath path = new SmoothPath();

        private readonly ScannerBeam beam = new ScannerBeam();
        private Transform hands;
        private GameObject phone;

        /// <summary>Над чем висит имя.</summary>
        public Vector3 HeadPosition => animator.Head.position;

        /// <summary>Стоим внутри него: ни тела, ни вещей в руках, ни имени.</summary>
        public bool Hidden { get; private set; }

        public string Name { get; set; }
        /// <summary>Место в смене, см. Coop.MyPlace.</summary>
        public byte Id { get; set; }
        public Box CarriedBox { get; private set; }
        /// <summary>У какого окна он сейчас ловит клавишу (знает только хост).</summary>
        public WindowStation QteWindow { get; set; }
        public CharacterData Character => ContentDatabase.Characters[pose.role];
        public bool IsAway => pose.Away;
        public bool IsOnPhone => pose.OnPhone;
        public bool IsSmiling => pose.Smiling;
        public bool IsSitting => pose.Sitting;
        public bool HasMop => pose.HasMop;
        public bool IsScrubbing => pose.Scrubbing;
        public float PatienceMultiplier => pose.patience;

        private void Awake()
        {
            animator = GetComponent<CharacterAnimator>();
            hands = new GameObject("Hands").transform;
            hands.SetParent(transform, false);
            hands.localPosition = HandsAt;
        }

        private void OnEnable()
        {
            All.Add(this);
            Crew.Join(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
            Crew.Leave(this);
            beam.Remove();
        }

        /// <summary>Просканировал что-то (или кого-то) лучом.</summary>
        public void Shine(Vector3 at)
        {
            beam.Fire(at);
            Sfx.Play(Sound.Beam, 0.4f);
        }

        public void MoveTo(CrewPose next)
        {
            if (next.Fallen && !pose.Fallen) animator.Fall();
            pose = next;
            animator.Seated = next.Sitting;
            animator.Holding = next.OnPhone || next.HasMop || CarriedBox != null;
            if (next.OnPhone && phone == null) GivePhone();
            if (phone != null) phone.SetActive(next.OnPhone);
            clock.Hear(next.time);
            path.Add(next.time, next.position, next.yaw);
        }

        private void Update()
        {
            path.Place(transform, clock.Now);
            beam.Draw(hands.position);
            var away = transform.position - PlayerController.Instance.transform.position;
            away.y = 0f;
            bool inside = away.sqrMagnitude < TooClose * TooClose;
            if (inside == Hidden) return;
            Hidden = inside;
            Show(transform, !inside);
        }

        private void GivePhone()
        {
            phone = HeldItem.GivePhone(transform);
            Show(phone.transform, !Hidden);
        }

        private static void Show(Transform thing, bool visible)
        {
            foreach (var part in thing.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !visible;
        }

        // ---------- Руки ----------

        public void PickUpBox(Box box)
        {
            CarriedBox = box;
            box.SetCollider(false);
            box.transform.SetParent(hands);
            box.transform.localPosition = Vector3.zero;
            box.transform.localRotation = Quaternion.identity;
            Show(box.transform, !Hidden);
        }

        public void DropCarriedBox(bool destroyBox = false)
        {
            var box = CarriedBox;
            CarriedBox = null;
            if (box == null) return;
            box.transform.SetParent(null);
            Show(box.transform, true);
            box.SetCollider(true);
            if (destroyBox) Destroy(box.gameObject);
        }

        public void Tell(Phrase message, string kind = "") => Coop.Tell(Id, message, kind);
        public void GrantSpeedBuff(float seconds) => Coop.Grant(Id, speed: true, seconds);
        public void GrantDopamine(float seconds) => Coop.Grant(Id, speed: false, seconds);

        public void StartQte(WindowStation window)
        {
            QteWindow = window;
            Coop.OfferQte(Id, window.Number);
        }
    }
}
