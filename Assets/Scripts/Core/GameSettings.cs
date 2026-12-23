using UnityEngine;

namespace Gazon.Core
{
    /// <summary>Пользовательские настройки (PlayerPrefs). Меняются из меню и паузы — см. GameUI.</summary>
    public static class GameSettings
    {
        private const string SensitivityKey = "gazon.sensitivity";
        private const string VolumeKey = "gazon.volume";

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

        public static void ApplyVolume() => AudioListener.volume = Volume / 10f;
    }
}
