using System.Collections.Generic;
using Gazon.Core;
using Gazon.Player;
using UnityEngine;
using FormatException = System.FormatException;

namespace Gazon.Net
{
    /// <summary>
    /// Перепалки напарников: оказались рядом — сказали друг другу пару слов. Кто и когда говорит, решает хост; слышат те, кто недалеко,
    /// каждый на своём языке. Тексты — таблица banter.
    /// </summary>
    public static class Banter
    {
        private const float Near = 3.5f, Apart = 7f, Earshot = 9f;
        private const float Farewell = 14f; // вчетвером прощаются в последние секунды смены
        private const float FirstPause = 15f, Pause = 40f, PauseSpread = 25f, Retry = 1f;

        /// <summary>Диалог: где его реплики в таблице и кто в нём участвует (номера персонажей).</summary>
        private class Dialog
        {
            public int first, count;
            public readonly List<int> cast = new List<int>();
        }

        private static List<Dialog> dialogs;
        private static readonly HashSet<Dialog> Said = new HashSet<Dialog>();
        private static readonly List<Dialog> Ready = new List<Dialog>();
        private static Dialog current, last;
        private static int line, farewellDay;
        private static float timer;
        private static float shownUntil;
        private static string shown = "";

        /// <summary>Что сейчас слышно; пусто — тихо.</summary>
        public static string Line => Time.unscaledTime < shownUntil ? shown : "";

        public static void Reset()
        {
            Said.Clear();
            current = null;
            farewellDay = 0;
            timer = FirstPause;
            shownUntil = 0f;
        }

        // ---------- Хост ----------

        public static void Tick(float dt)
        {
            var gm = GameManager.Instance;
            if (gm.State == GameState.Paused) return;
            if (gm.State != GameState.Play || Coop.PlayerCount < 2 || gm.Events.Silence)
            {
                current = null;
                return;
            }
            timer -= dt;
            if (current == null && farewellDay != gm.Day && gm.ShiftTimeRemaining < Farewell && StartFarewell()) farewellDay = gm.Day;
            if (timer > 0f) return;
            if (current == null && !Start())
            {
                timer = Retry;
                return;
            }
            // Разошлись на полуслове — договорят в другой раз.
            if (line >= current.count || (current.cast.Count == 2 && !Together(current, Apart)))
            {
                current = null;
                timer = Pause + Random.value * PauseSpread;
                return;
            }
            int index = current.first + line++;
            Hear(index);
            Coop.SendBanter(index);
            timer = Seconds(index);
        }

        private static bool StartFarewell()
        {
            var dialog = Dialogs.Find(d => d.cast.Count > 2);
            if (dialog == null || !dialog.cast.TrueForAll(who => Coop.BodyOf(who) != null)) return false;
            Begin(dialog);
            return true;
        }

        private static bool Start()
        {
            Ready.Clear();
            foreach (var dialog in Dialogs)
                if (dialog.cast.Count == 2 && Together(dialog, Near)) Ready.Add(dialog);
            if (Ready.Count == 0) return false;
            if (Ready.TrueForAll(Said.Contains)) Said.ExceptWith(Ready); // всё сказано — можно и повторить
            Ready.RemoveAll(Said.Contains);
            if (Ready.Count > 1) Ready.Remove(last); // но не то же самое сразу
            Begin(Ready[Random.Range(0, Ready.Count)]);
            return true;
        }

        private static void Begin(Dialog dialog)
        {
            current = last = dialog;
            line = 0;
            timer = 0f;
            Said.Add(dialog);
        }

        private static bool Together(Dialog dialog, float distance)
        {
            var one = Coop.BodyOf(dialog.cast[0]);
            var other = Coop.BodyOf(dialog.cast[1]);
            return one != null && other != null && (one.position - other.position).sqrMagnitude < distance * distance;
        }

        private static List<Dialog> Dialogs
        {
            get
            {
                if (dialogs != null) return dialogs;
                dialogs = new List<Dialog>();
                var lines = ContentDatabase.Banter;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i == 0 || lines[i].dialog != lines[i - 1].dialog) dialogs.Add(new Dialog { first = i });
                    var dialog = dialogs[dialogs.Count - 1];
                    dialog.count++;
                    int who = ContentDatabase.CharacterIndex(lines[i].speaker);
                    if (!dialog.cast.Contains(who)) dialog.cast.Add(who);
                }
                return dialogs;
            }
        }

        // ---------- Все ----------

        public static void Hear(int index)
        {
            if (index >= ContentDatabase.Banter.Count) throw new FormatException("нет такой реплики");
            var said = ContentDatabase.Banter[index];
            int who = ContentDatabase.CharacterIndex(said.speaker);
            var body = Coop.BodyOf(who);
            if (body == null || (body.position - PlayerController.Instance.transform.position).sqrMagnitude > Earshot * Earshot) return;
            shown = $"{Coop.NameOf(who)}: {Loc.T(said.text)}";
            shownUntil = Time.unscaledTime + Seconds(index);
        }

        /// <summary>Сколько читать реплику.</summary>
        private static float Seconds(int index) => 1.6f + 0.045f * ContentDatabase.Banter[index].text.Length;
    }
}
