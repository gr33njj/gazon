using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Музыка главного меню: играет по кругу, пока открыто меню, и затихает, когда началась смена.
    /// Файл — Assets/Resources/Music/Menu, заменил файл — заменилась музыка. Подробно: Docs/Sounds.md.
    /// </summary>
    public class MenuMusic : MonoBehaviour
    {
        private const float FadeIn = 2f, FadeOut = 1.2f;
        private const float LongestStep = 0.05f; // первые кадры после запуска длятся секунды, и нарастания не было бы слышно

        private AudioSource source;
        private float level; // 0..1

        public static void Create()
        {
            var clip = Resources.Load<AudioClip>("Music/Menu");
            if (clip == null)
            {
                Debug.LogWarning("Нет музыки Resources/Music/Menu — в меню будет тишина.");
                return;
            }
            var music = new GameObject("MenuMusic").AddComponent<MenuMusic>();
            music.source = music.gameObject.AddComponent<AudioSource>();
            music.source.playOnAwake = false;
            music.source.spatialBlend = 0f;
            music.source.loop = true;
            music.source.priority = 0; // звуки игры её не вытеснят
            music.source.volume = 0f;
            music.source.clip = clip;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            bool wanted = gm != null && gm.State == GameState.Menu && GameSettings.Music > 0
                && source.clip.loadState == AudioDataLoadState.Loaded;
            level = Mathf.MoveTowards(level, wanted ? 1f : 0f, Mathf.Min(Time.unscaledDeltaTime, LongestStep) / (wanted ? FadeIn : FadeOut));
            source.volume = level * GameSettings.Music / 10f;
            if (wanted && !source.isPlaying) source.Play();
            else if (level <= 0f && source.isPlaying) source.Stop(); // в следующий раз — с начала
        }
    }
}
