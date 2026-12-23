using System.Collections.Generic;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>Ночная инвентаризация в конце смены: 4 "камеры", 1 верная улика.</summary>
    public class NightInventoryController : MonoBehaviour
    {
        public static NightInventoryController Instance { get; private set; }

        public List<CameraFrameData> CurrentFrames { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnShiftEnded.AddListener(OnShiftEnded);
        }

        private void OnShiftEnded()
        {
            // Набор каждый раз разный (таблица camera_frames) — иначе со второго дня ответ известен заранее.
            CurrentFrames = ContentDatabase.RandomCameraFrames(1, 3);
        }

        public void Answer(int index)
        {
            if (CurrentFrames == null || index < 0 || index >= CurrentFrames.Count) return;
            bool correct = CurrentFrames[index].isCorrect;
            CurrentFrames = null;

            if (correct)
            {
                GameManager.Instance.Earn(50f);
                GameManager.Instance.Toast("📹 Товар найден в шкафчике Санька. Санёк говорит «это не то, чем кажется». +50 ₽", "good");
            }
            else
            {
                GameManager.Instance.Fine(100f, "Недостача не найдена. Вычли из ЗП");
            }

            GameManager.Instance.ShowDaySummary();
        }
    }
}
