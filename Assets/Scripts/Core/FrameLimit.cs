using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gazon.Core
{
    /// <summary>
    /// Потолок нагрузки на видеокарту. Без него игра рисует столько кадров, сколько успеет, и сильнее всего — на паузе, где мир
    /// стоит. Нужен сам по себе; что вылеты в превью были из-за этого, не доказано (Docs/Decisions.md, 2026-12-27).
    /// </summary>
    public static class FrameLimit
    {
        private const int PlayFps = 60, IdleFps = 30; // idle — пауза, меню, карточки и вечер
        private const float MaxWidth = 1920f;         // картинку шире растягиваем: на 4K пикселей вчетверо больше

        private static float baseScale;
        private static int scaledFor;

        public static void Apply(GameState state)
        {
            QualitySettings.vSyncCount = 0; // иначе targetFrameRate не действует
            int fps = state == GameState.Play ? PlayFps : IdleFps;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebRuntime.LimitFrames(fps); // targetFrameRate в браузере врёт на мониторах быстрее 60 Гц
#else
            Application.targetFrameRate = fps;
#endif
        }

        /// <summary>Интерфейс рисуется поверх в полном разрешении, поэтому буквы остаются чёткими.</summary>
        public static void FitResolution()
        {
            if (Application.isEditor || scaledFor == Screen.width) return; // в редакторе это испортило бы сам ассет
            var pipeline = UniversalRenderPipeline.asset;
            if (pipeline == null) return;
            if (baseScale == 0f) baseScale = pipeline.renderScale;
            scaledFor = Screen.width;
            pipeline.renderScale = Mathf.Min(baseScale, MaxWidth / scaledFor);
        }
    }
}
