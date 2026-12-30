using System.Collections.Generic;
using Gazon.Net;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>Ночная инвентаризация в конце смены: 4 "камеры", 1 верная улика.</summary>
    public class NightInventoryController : MonoBehaviour
    {
        public static NightInventoryController Instance { get; private set; }

        public List<CameraFrameData> CurrentFrames { get; private set; }

        /// <summary>Лишние кадры, которые Марина отбросила сама.</summary>
        public HashSet<int> Crossed { get; } = new HashSet<int>();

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
            Crossed.Clear();
            for (int i = 0; i < CurrentFrames.Count && Crossed.Count < GameManager.Instance.Character.camerasCrossed; i++)
                if (!CurrentFrames[i].isCorrect) Crossed.Add(i);
        }

        public void Store(ShiftSheet sheet)
        {
            if (CurrentFrames == null) return;
            sheet.frames = CurrentFrames.ConvertAll(f => new CameraFrameData { time = f.time, text = f.text }).ToArray();
            sheet.crossed = new List<int>(Crossed).ToArray();
        }

        /// <summary>Гость смотрит те же кадры, что и хост. Где улика, ему не говорят.</summary>
        public void Follow(ShiftSheet sheet)
        {
            CurrentFrames = new List<CameraFrameData>(sheet.frames);
            Crossed.Clear();
            Crossed.UnionWith(sheet.crossed);
        }

        public bool CanAnswer(int index) => CurrentFrames != null && index >= 0 && index < CurrentFrames.Count && !Crossed.Contains(index);

        public void Answer(int index)
        {
            if (!CanAnswer(index)) return;
            bool correct = CurrentFrames[index].isCorrect;
            CurrentFrames = null;

            var gm = GameManager.Instance;
            if (correct)
            {
                gm.SanyokCaught();
                return;
            }
            if (!gm.Garage.TryExcuse()) gm.Fine(100f, "Недостача не найдена. Вычли из ЗП");
            gm.ShowDaySummary();
        }
    }
}
