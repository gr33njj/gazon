using UnityEngine;

namespace Gazon.Core
{
    /// <summary>Пользовательские настройки (PlayerPrefs). Меняются из меню и паузы — см. GameUI.</summary>
    public static class GameSettings
    {
        private const string SensitivityKey = "gazon.sensitivity";
        private const string VolumeKey = "gazon.volume";
        private const string MusicKey = "gazon.music";
        private const string GraphicsKey = "gazon.graphics";

        /// <summary>1..20, по умолчанию 10.</summary>
        public static int Sensitivity
        {
            get => PlayerPrefs.GetInt(SensitivityKey, 10);
            set { PlayerPrefs.SetInt(SensitivityKey, Mathf.Clamp(value, 1, 20)); PlayerPrefs.Save(); }
        }

        /// <summary>0..10, по умолчанию 7.</summary>
        public static int Volume
        {
            get => PlayerPrefs.GetInt(VolumeKey, 7);
            set
            {
                PlayerPrefs.SetInt(VolumeKey, Mathf.Clamp(value, 0, 10));
                PlayerPrefs.Save();
                ApplyVolume();
            }
        }

        /// <summary>Музыка меню, 0..10 от общей громкости; 0 — выключена.</summary>
        public static int Music
        {
            get => PlayerPrefs.GetInt(MusicKey, 6);
            set { PlayerPrefs.SetInt(MusicKey, Mathf.Clamp(value, 0, 10)); PlayerPrefs.Save(); }
        }

        /// <summary>1 — быстро, 2 — красиво. До первого выбора встроенной графике Intel ставим «быстро»:
        /// на UHD 630 со всеми лампами выходило около 20 кадров в секунду.</summary>
        public static int Graphics
        {
            get => PlayerPrefs.GetInt(GraphicsKey, IsWeakGpu || IsBrowser ? 1 : 2);
            set { PlayerPrefs.SetInt(GraphicsKey, Mathf.Clamp(value, 1, 2)); PlayerPrefs.Save(); }
        }

        /// <summary>Браузер часто берёт встроенную видеокарту, даже если в компьютере есть вторая, мощнее.</summary>
        private static bool IsBrowser => Application.platform == RuntimePlatform.WebGLPlayer;

        private static bool IsWeakGpu =>
            SystemInfo.graphicsDeviceName.Contains("Intel") && !SystemInfo.graphicsDeviceName.Contains("Arc");

        public static void ApplyVolume() => AudioListener.volume = Volume / 10f;
    }
}
