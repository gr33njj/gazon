using System.Collections.Generic;
using UnityEngine;

namespace Gazon.Customers
{
    /// <summary>
    /// Процедурная ходьба и стойка для людей из Tools/art/make_people.py — вместо T-позы и без Mixamo.
    /// Повороты задаются в осях персонажа (X — вправо, Y — вверх, Z — вперёд) поверх позы покоя,
    /// поэтому скрипту всё равно, как ориентированы локальные оси костей после импорта FBX.
    /// Появятся настоящие клипы — этот компонент просто снимается с префаба.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        private const float MetersPerCycle = 1.5f;
        private static readonly string[] Sides = { "_l", "_r" };

        public float Stoop { get; set; }
        /// <summary>Сидит на скамейке (второй зал).</summary>
        public bool Seated { get; set; }

        /// <summary>Правая рука согнута и держит вещь перед собой (HeldItem).</summary>
        public bool Holding { get; set; }

        /// <summary>Сколько длится падение целиком: поехал, шлёпнулся, полежал, встал.</summary>
        public const float FallSeconds = 2.8f;
        /// <summary>Когда спина встречается с полом.</summary>
        public const float SplatAt = 0.45f;
        public const float RiseAt = 1.9f;
        private const float LyingHeight = 0.14f; // таз лежащего над полом
        private float fall = -1f; // секунд с начала падения, меньше нуля — на ногах
        private Quaternion body = Quaternion.identity;

        public Transform Head => bones.TryGetValue("Head", out var head) ? head : transform;

        public void Fall() => fall = 0f;

        private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        private readonly Dictionary<string, Quaternion> rest = new Dictionary<string, Quaternion>();
        private readonly Dictionary<string, float> armSide = new Dictionary<string, float>();
        private Vector3 lastPosition;
        private float phase;
        private float walk; // 0 — стоит, 1 — идёт
        private float sit;  // 0 — стоит, 1 — сидит
        private Transform pelvis;
        private Vector3 pelvisRest;
        private Transform leftFoot, rightFoot;
        private float footRest; // высота щиколотки в позе покоя
        private float sitDrop;     // на столько метров опускается таз, чтобы сесть на скамейку
        private float legLength = LegLength;
        private const float LegLength = 0.86f; // при такой ноге шаг ровно MetersPerCycle / 2
        private const float BenchHeight = 0.45f, ThighRadius = 0.09f;

        private void Awake()
        {
            var toLocal = Quaternion.Inverse(transform.rotation);
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (bones.ContainsKey(t.name)) continue;
                bones[t.name] = t;
                rest[t.name] = toLocal * t.rotation;
            }
            foreach (var side in Sides)
                if (bones.TryGetValue("upperarm" + side, out var arm))
                    armSide[side] = Mathf.Sign(transform.InverseTransformPoint(arm.position).x);

            if (bones.TryGetValue("pelvis", out pelvis)) pelvisRest = transform.InverseTransformPoint(pelvis.position);
            if (bones.TryGetValue("thigh_l", out var hip) && bones.TryGetValue("calf_l", out var shin))
            {
                float hipHeight = transform.InverseTransformPoint(hip.position).y;
                float shinHeight = transform.InverseTransformPoint(shin.position).y;
                legLength = hipHeight;
                // Длинноногие сидят на краю повыше, коротконогие болтают ногами — но в пол не проваливается никто.
                sitDrop = hipHeight - Mathf.Clamp(shinHeight, BenchHeight + ThighRadius, BenchHeight + ThighRadius + 0.06f);
            }

            if (bones.TryGetValue("foot_l", out leftFoot)) footRest = transform.InverseTransformPoint(leftFoot.position).y;
            bones.TryGetValue("foot_r", out rightFoot);

            lastPosition = transform.position;
            phase = Random.value;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float distance = Vector3.Distance(transform.position, lastPosition);
            lastPosition = transform.position;
            walk = Mathf.MoveTowards(walk, distance / dt > 0.2f ? 1f : 0f, dt * 5f);
            sit = Mathf.MoveTowards(sit, Seated ? 1f : 0f, dt * 3f);
            phase = (phase + distance / (MetersPerCycle * legLength / LegLength) + (1f - walk) * dt * 0.25f) % 1f;
            if (fall >= 0f)
            {
                fall += dt;
                if (fall >= FallSeconds) fall = -1f;
            }
            Pose();
        }

        private void Pose()
        {
            float angle = phase * 2f * Mathf.PI;
            float swing = Mathf.Sin(angle) * walk;
            float breath = Mathf.Sin(angle) * (1f - walk);
            var (tilt, drop, hop, kick, bend) = FallPose();
            body = X(tilt);
            Turn("pelvis", Quaternion.identity);
            if (pelvis != null)
                pelvis.position = transform.TransformPoint(pelvisRest) + Vector3.up * (hop - sitDrop * sit - (pelvisRest.y - LyingHeight) * drop);

            Turn("spine_01", X(Stoop * 0.4f));
            Turn("spine_02", X(Stoop * 0.7f + breath));
            Turn("spine_03", X(Stoop + breath));
            Turn("neck_01", X(Stoop * 0.6f));
            Turn("Head", X(Stoop * 0.2f - breath));

            for (int i = 0; i < Sides.Length; i++)
            {
                string side = Sides[i];
                float sign = i == 0 ? 1f : -1f;

                float thigh = -28f * swing * sign;
                float knee = thigh + Mathf.Max(0f, -sign * Mathf.Cos(angle)) * 40f * walk + 3f;
                float raised = kick * (i == 0 ? 1f : 0.8f); // ноги взлетают вразнобой
                Turn("thigh" + side, X(Mathf.Lerp(thigh, -86f, sit) + raised));
                Turn("calf" + side, X(knee + raised + bend));
                Turn("foot" + side, X(knee * 0.4f + raised + bend));

                if (!armSide.TryGetValue(side, out float outward)) continue;
                float arm = 22f * swing * sign - Stoop * 0.3f - 22f * sit;
                if (fall >= 0f && fall < RiseAt)
                {
                    // Сначала мельница, потом звезда на полу.
                    var flung = fall < SplatAt ? X(-fall * 1100f * sign) * Z(-20f * outward) : Z(-12f * outward);
                    Turn("upperarm" + side, flung);
                    Turn("lowerarm" + side, flung);
                    Turn("hand" + side, flung);
                    continue;
                }
                bool holds = Holding && i == 1;
                if (holds) arm = -18f - Stoop * 0.3f;
                Turn("upperarm" + side, X(arm) * Z(-76f * outward));
                var forearm = X(holds ? -100f : arm - 14f - 10f * walk - 38f * sit) * Z(-81f * outward);
                Turn("lowerarm" + side, forearm);
                Turn("hand" + side, forearm);
            }
            PlantFeet();
        }

        /// <summary>Падение по секундам: наклон спины, насколько опущен таз, подскок, ноги вверх, сгиб коленей.</summary>
        private (float tilt, float drop, float hop, float kick, float bend) FallPose()
        {
            const float flat = -88f;
            if (fall < 0f) return (0f, 0f, 0f, 0f, 0f);
            if (fall < SplatAt)
            {
                float t = fall / SplatAt;
                return (flat * t * t, t * t * t, 0.3f * Mathf.Sin(t * Mathf.PI), -80f * Mathf.Sin(t * Mathf.PI / 2f), 0f);
            }
            if (fall < RiseAt)
            {
                float t = fall - SplatAt;
                float bounce = 0.12f * Mathf.Abs(Mathf.Sin(t * 14f)) * Mathf.Max(0f, 1f - t * 2.5f);
                return (flat, 1f, bounce, Mathf.Lerp(-80f, -4f, t / 0.35f), 0f);
            }
            float up = Mathf.SmoothStep(0f, 1f, (fall - RiseAt) / (FallSeconds - RiseAt));
            float squat = Mathf.Sin(up * Mathf.PI);
            return (flat * (1f - up), 1f - up, 0f, -4f * (1f - up) - 75f * squat, 85f * squat);
        }

        /// <summary>Широкий шаг короче прямой ноги: опускаем таз, чтобы нижняя стопа стояла на полу, а не летела.</summary>
        private void PlantFeet()
        {
            if (fall >= 0f || pelvis == null || leftFoot == null || rightFoot == null) return;
            float lowest = Mathf.Min(transform.InverseTransformPoint(leftFoot.position).y, transform.InverseTransformPoint(rightFoot.position).y);
            pelvis.position += transform.TransformVector(Vector3.up * ((footRest - lowest) * (1f - sit)));
        }

        private static Quaternion X(float degrees) => Quaternion.AngleAxis(degrees, Vector3.right);
        private static Quaternion Z(float degrees) => Quaternion.AngleAxis(degrees, Vector3.forward);

        /// <summary>Порядок вызовов важен: сначала родитель, потом ребёнок.</summary>
        private void Turn(string bone, Quaternion turn)
        {
            if (bones.TryGetValue(bone, out var t)) t.rotation = transform.rotation * body * turn * rest[bone];
        }
    }
}
