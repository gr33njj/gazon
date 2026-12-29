using System.Collections.Generic;
using Gazon.Customers;
using Gazon.Net;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>Напарник за другим компьютером: тело, которое повторяет присланное. Столкнуться с ним нельзя: в проходе за стойкой не разойтись.</summary>
    public class Colleague : MonoBehaviour, ICrewMember
    {
        private const float CatchUp = 0.1f;      // чуть длиннее паузы между пакетами: движение ровное, отставание незаметно
        private const float TeleportFrom = 4f;   // начало смены, а не бег
        private const float TooClose = 0.45f;    // прошли сквозь друг друга: изнутри напарника ничего не видно

        public static readonly List<Colleague> All = new List<Colleague>();

        private CharacterAnimator animator;
        private Renderer body;
        private CrewPose pose;
        private Vector3 from;
        private float fromYaw, progress = 1f;

        public string Name { get; set; }
        public bool IsAway => pose.Away;
        public bool IsOnPhone => pose.OnPhone;
        public bool IsSmiling => pose.Smiling;
        public float PatienceMultiplier => pose.patience;

        private void Awake()
        {
            animator = GetComponent<CharacterAnimator>();
            body = GetComponentInChildren<SkinnedMeshRenderer>();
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
            animator.Holding = next.OnPhone;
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
    }
}
