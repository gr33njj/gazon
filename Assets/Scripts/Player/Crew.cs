using System.Collections.Generic;
using System;
using Gazon.Core;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>Что миру нужно знать о сотруднике, не разбираясь, на этом он компьютере или на соседнем.</summary>
    public interface ICrewMember
    {
        /// <summary>В туалете или на перекуре.</summary>
        bool IsAway { get; }
        bool IsOnPhone { get; }
        bool IsSmiling { get; }
        /// <summary>Множитель скорости, с которой тает терпение (чача: меньше 1).</summary>
        float PatienceMultiplier { get; }
        /// <summary>Чьи умения действуют.</summary>
        CharacterData Character { get; }
    }

    /// <summary>
    /// Смена в сборе: сейчас один человек, в кооперативе — до четырёх (см. Docs/Coop.md).
    /// Клиенты и экономика спрашивают о сотрудниках здесь, а не у PlayerBuffs.Instance и InputLock:
    /// те описывают только игрока за этим компьютером.
    /// </summary>
    public static class Crew
    {
        private static readonly List<ICrewMember> Members = new List<ICrewMember>();

        public static void Join(ICrewMember member)
        {
            if (!Members.Contains(member)) Members.Add(member);
        }

        public static void Leave(ICrewMember member) => Members.Remove(member);

        /// <summary>ПВЗ закрыт, только если отошли все: пока хоть кто-то на месте, очередь терпит как обычно.</summary>
        public static bool AllAway
        {
            get
            {
                foreach (var m in Members)
                    if (!m.IsAway) return false;
                return Members.Count > 0;
            }
        }

        /// <summary>Умение самого способного в смене.</summary>
        public static float Best(Func<CharacterData, float> skill)
        {
            float best = 0f;
            foreach (var m in Members) best = Mathf.Max(best, skill(m.Character));
            return best;
        }

        /// <summary>На работе. Телефон в туалете — личное дело: он достаётся сам, штрафовать за него нечестно.</summary>
        public static bool AnyOnPhone
        {
            get
            {
                foreach (var m in Members)
                    if (m.IsOnPhone && !m.IsAway) return true;
                return false;
            }
        }

        public static bool AnySmiling
        {
            get
            {
                foreach (var m in Members)
                    if (m.IsSmiling) return true;
                return false;
            }
        }

        /// <summary>Действует самый добрый из сотрудников, эффекты не перемножаются.</summary>
        public static float PatienceMultiplier
        {
            get
            {
                float best = 1f;
                foreach (var m in Members) best = Mathf.Min(best, m.PatienceMultiplier);
                return best;
            }
        }
    }
}
