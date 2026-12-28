using UnityEngine;

namespace Gazon.UI
{
    /// <summary>
    /// Появление элемента: проявляется, приезжает на место и при желании «плюхается» в размер. Время — unscaled, потому что в меню
    /// и на паузе игра стоит. Доиграв, снимает сама себя.
    /// </summary>
    public class UiMotion : MonoBehaviour
    {
        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 home, offset;
        private float delay, duration, startScale, age;
        private bool bounce;

        /// <param name="from">Откуда едет относительно своего места. Ноль — не двигаем: место может менять кто-то ещё.</param>
        public static void Enter(RectTransform rect, Vector2 from, float delay = 0f, float duration = 0.26f, float scale = 1f, bool bounce = false)
        {
            var motion = rect.gameObject.AddComponent<UiMotion>();
            motion.rect = rect;
            motion.group = rect.gameObject.AddComponent<CanvasGroup>();
            motion.home = rect.anchoredPosition;
            motion.offset = from;
            motion.delay = delay;
            motion.duration = duration;
            motion.startScale = scale;
            motion.bounce = bounce;
            motion.Show(0f);
        }

        private void Update()
        {
            age += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // после загрузки кадр длинный, анимация не должна проскочить
            if (age >= delay + duration) Finish();
            else Show(Mathf.Clamp01((age - delay) / duration));
        }

        public void Finish()
        {
            Show(1f);
            age = delay + duration;
            Destroy(this);
        }

        private void Show(float t)
        {
            group.alpha = Mathf.Clamp01(t * 2f);
            float left = 1f - t;
            // Отскок: проскакивает своё место и возвращается (easeOutBack).
            float done = bounce ? 1f - left * left * (left * 2.7f - 1.7f) : 1f - left * left * left;
            if (offset != Vector2.zero) rect.anchoredPosition = home + offset * (1f - done);
            if (startScale != 1f) rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, done);
        }
    }
}
