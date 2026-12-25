using System;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Газель за воротами приёмки: подъезжает, выгружается (колбэк DockSpawner) и уезжает.</summary>
    public class DeliveryVan : MonoBehaviour
    {
        [SerializeField] private Vector3 parkedPosition;
        [SerializeField] private float driveDistance = 22f;
        [SerializeField] private float driveSeconds = 3f;
        [SerializeField] private float unloadSeconds = 3.5f;

        private float time = -1f; // < 0 — на линии нет
        private Action onArrived;

        /// <summary>Ворота держим открытыми, пока газель подъезжает и разгружается.</summary>
        public bool NeedsGate => time >= 0f && time < driveSeconds + unloadSeconds;

        private void Awake() => Hide();

        public void Deliver(Action arrived)
        {
            onArrived = arrived;
            time = 0f;
        }

        public void Hide()
        {
            time = -1f;
            onArrived = null;
            transform.position = parkedPosition + Vector3.back * driveDistance;
        }

        private void Update()
        {
            if (time < 0f) return;
            time += Time.deltaTime;

            if (time < driveSeconds)
            {
                float left = 1f - time / driveSeconds;
                transform.position = parkedPosition + Vector3.back * (driveDistance * left * left);
                return;
            }

            transform.position = parkedPosition;
            if (onArrived != null)
            {
                var callback = onArrived;
                onArrived = null;
                callback();
            }

            float leaving = (time - driveSeconds - unloadSeconds) / driveSeconds;
            if (leaving <= 0f) return;
            transform.position = parkedPosition + Vector3.forward * (driveDistance * leaving * leaving);
            if (leaving >= 1f) Hide();
        }
    }
}
