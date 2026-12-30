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
        private const float CatchUp = 0.1f;      // чуть длиннее паузы между пакетами: движение ровное, отставание незаметно
        private const float TeleportFrom = 4f;   // начало смены, а не бег
        private const float TooClose = 0.45f;    // прошли сквозь друг друга: изнутри напарника ничего не видно

        private static readonly Vector3 HandsAt = new Vector3(0f, 1.05f, 0.45f);

        public static readonly List<Colleague> All = new List<Colleague>();

        private CharacterAnimator animator;
        private Renderer body;
        private CrewPose pose;
        private Vector3 from;
        private float fromYaw, progress = 1f;

        private Transform hands;
        private GameObject phone;

        /// <summary>Над чем висит имя.</summary>
        public Vector3 HeadPosition => animator.Head.position;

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
        public float PatienceMultiplier => pose.patience;

        private void Awake()
        {
            animator = GetComponent<CharacterAnimator>();
            body = GetComponentInChildren<SkinnedMeshRenderer>();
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
        }

        public void MoveTo(CrewPose next)
        {
            if (next.Fallen && !pose.Fallen) animator.Fall();
            pose = next;
            animator.Seated = next.Sitting;
            animator.Holding = next.OnPhone || CarriedBox != null;
            if (next.OnPhone && phone == null) phone = HeldItem.GivePhone(transform);
            if (phone != null) phone.SetActive(next.OnPhone);
            from = transform.position;
            fromYaw = transform.eulerAngles.y;
            progress = 0f;
            if ((next.position - from).sqrMagnitude < TeleportFrom * TeleportFrom) return;
            progress = 1f;
            Place();
        }

        private void Update()
        {
            var away = transform.position - PlayerController.Instance.transform.position;
            away.y = 0f;
            body.enabled = away.sqrMagnitude > TooClose * TooClose;
            if (progress >= 1f) return;
            progress = Mathf.Min(1f, progress + Time.unscaledDeltaTime / CatchUp);
            Place();
        }

        private void Place()
        {
            transform.position = Vector3.Lerp(from, pose.position, progress);
            transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(fromYaw, pose.yaw, progress), 0f);
        }

        // ---------- Руки ----------

        public void PickUpBox(Box box)
        {
            CarriedBox = box;
            box.SetCollider(false);
            box.transform.SetParent(hands);
            box.transform.localPosition = Vector3.zero;
            box.transform.localRotation = Quaternion.identity;
        }

        public void DropCarriedBox(bool destroyBox = false)
        {
            var box = CarriedBox;
            CarriedBox = null;
            if (box == null) return;
            box.transform.SetParent(null);
            box.SetCollider(true);
            if (destroyBox) Destroy(box.gameObject);
        }

        public void Tell(string message, string kind = "") => Coop.Tell(Id, message, kind);
        public void GrantSpeedBuff(float seconds) => Coop.Grant(Id, speed: true, seconds);
        public void GrantDopamine(float seconds) => Coop.Grant(Id, speed: false, seconds);

        public void StartQte(WindowStation window)
        {
            QteWindow = window;
            Coop.OfferQte(Id, window.Number);
        }
    }
}
