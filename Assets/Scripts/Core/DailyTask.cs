using UnityEngine;

namespace Gazon.Core
{
    /// <summary>Что произошло в смене: события и задания слушают это в одном месте (ShiftEvents.Signal).</summary>
    public enum ShiftSignal
    {
        Served,
        Angry,
        Lifted,
        LiftFailed,
        Shelved,
        Smiled,    // улыбнулся тому, кто ждёт у окна
        PhoneUsed,
        ToiletUsed,
        SmokeBreak,
        Spoke      // выдача и любой разговор у окна
    }

    /// <summary>
    /// Задание приложения на смену. Тексты, цель и премия — строки таблицы events с kind='task', здесь только то,
    /// что засчитывает и что срывает. Цель 0 — ничего не нарушить до конца смены.
    /// </summary>
    public class DailyTask
    {
        private EventData task;
        private int done;

        public bool Active { get; private set; }

        public void Reset() => Active = false;

        public void Start(EventData data)
        {
            task = data;
            done = 0;
            Active = true;
        }

        /// <summary>Пусто — задания нет.</summary>
        public string Key => Active ? task.key : "";
        public int Done => done;

        /// <summary>Гость: считает хост, здесь только показать.</summary>
        public void Follow(string key, int already)
        {
            Active = key.Length > 0;
            if (!Active) return;
            task = ContentDatabase.GetEvent(key);
            done = already;
        }

        public void Signal(ShiftSignal signal)
        {
            if (!Active) return;
            switch (task.key)
            {
                case "task_streak":
                    if (signal == ShiftSignal.Served) Advance();
                    else if (signal == ShiftSignal.Angry) done = 0; // подряд — значит, сначала
                    break;
                case "task_phone": if (signal == ShiftSignal.PhoneUsed) Fail(); break;
                case "task_heavy":
                    if (signal == ShiftSignal.Lifted) Advance();
                    else if (signal == ShiftSignal.LiftFailed) Fail();
                    break;
                case "task_toilet": if (signal == ShiftSignal.ToiletUsed) Fail(); break; // не дотерпел — формально не ходил
                case "task_smile": if (signal == ShiftSignal.Smiled) Advance(); break;
                case "task_shelf": if (signal == ShiftSignal.Shelved) Advance(); break;
                default: Debug.LogError($"Нет правил для задания '{task.key}'"); break;
            }
        }

        /// <summary>Тяжёлых за смену может просто не приехать — под задание их возят чаще.</summary>
        public bool WantsHeavy => Active && task.key == "task_heavy";

        public void Settle()
        {
            if (!Active) return;
            if (task.goal == 0) Pay();
            else Fail();
        }

        public string Status => task.goal > 0 ? Loc.F("Задание: {0} из {1}", done, task.goal) : Loc.T("Задание: пока держитесь");

        private void Advance()
        {
            if (++done >= task.goal) Pay();
        }

        private void Pay()
        {
            Active = false;
            var gm = GameManager.Instance;
            float reward = Mathf.Round(task.reward * GameManager.PayMultiplierForDay(gm.Day) / 10f) * 10f;
            gm.Receive(reward);
            gm.Announce(Phrase.F("📱 Задание выполнено. Премия +{0} ₽. Приложение гордится. Собой.", reward), "good");
        }

        private void Fail()
        {
            Active = false;
            GameManager.Instance.Announce("📱 Задание провалено. Приложение не злится. Оно записало.", "warn");
        }
    }
}
