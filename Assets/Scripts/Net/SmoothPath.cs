using System.Collections.Generic;
using UnityEngine;

namespace Gazon.Net
{
    /// <summary>
    /// Который час у того, кто прислал движение, — с отставанием Delay, чтобы следующий шаг успел прийти.
    /// Пакеты приходят неровно: верим самому быстрому, а стрелки подводим плавно, иначе все шли бы рывками.
    /// </summary>
    public class RemoteClock
    {
        private const float Delay = 0.15f;  // пауза между пакетами плюс кадр у обоих
        private const float Lost = 0.4f;    // разошлись сильнее (пауза, подвисание) — ставим заново
        private const float Slew = 0.1f;    // насколько быстрее или медленнее можно идти, подводя стрелки
        private const float Forget = 0.02f;

        private float offset, now, askedAt;
        private bool heard;

        public void Hear(float time)
        {
            float difference = time - Time.unscaledTime;
            if (!heard || difference > offset || offset - difference > Lost) offset = difference;
            else offset = Mathf.Lerp(offset, difference, Forget);
            heard = true;
        }

        public float Now
        {
            get
            {
                float passed = Time.unscaledTime - askedAt;
                if (passed <= 0f) return now;
                askedAt = Time.unscaledTime;
                float right = Time.unscaledTime + offset - Delay;
                now += passed;
                now = Mathf.Abs(right - now) > Lost ? right : Mathf.MoveTowards(now, right, passed * Slew);
                return now;
            }
        }
    }

    /// <summary>Присланный путь: где предмет был в какое время. Между точками идём с той же скоростью, что и у хозяина.</summary>
    public class SmoothPath
    {
        private const float Pause = 0.25f;       // дольше молчат только о том, кто стоит
        private const float StepTime = 0.08f;
        private const float TeleportFrom = 4f;   // начало смены, а не бег
        private const int Longest = 64;

        private readonly List<(float time, Vector3 position, float yaw)> points = new List<(float, Vector3, float)>();

        public void Add(float time, Vector3 position, float yaw)
        {
            if (points.Count > 0)
            {
                var last = points[points.Count - 1];
                if (time <= last.time || (position - last.position).sqrMagnitude > TeleportFrom * TeleportFrom) points.Clear();
                else if (time - last.time > Pause) points.Add((time - StepTime, last.position, last.yaw)); // стоял, пошёл только сейчас
            }
            points.Add((time, position, yaw));
            if (points.Count > Longest) points.RemoveAt(0);
        }

        public void Place(Transform body, float now)
        {
            if (points.Count == 0) return;
            while (points.Count > 1 && points[1].time <= now) points.RemoveAt(0);
            var (time, position, yaw) = points[0];
            if (points.Count > 1 && now > time)
            {
                var next = points[1];
                float part = (now - time) / (next.time - time);
                position = Vector3.Lerp(position, next.position, part);
                yaw = Mathf.LerpAngle(yaw, next.yaw, part);
            }
            body.position = position;
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
