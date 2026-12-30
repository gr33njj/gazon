using System;
using System.IO;
using Gazon.Core;
using Gazon.Player;
using UnityEngine;

namespace Gazon.Net
{
    /// <summary>Где сотрудник и чем занят: всё, что о нём видно со стороны.</summary>
    public struct CrewPose
    {
        [Flags]
        private enum Doing : byte { OnPhone = 1, Away = 2, Smiling = 4, Sitting = 8, Fallen = 16 }

        private const float FarAway = 200f; // дальше улицы никто не уходит
        private const float Forever = 1e7f;

        public Vector3 position;
        public float time; // у того, кто прислал
        public float yaw, patience;
        public byte role; // чьи умения: свои или с чужого бейджа
        private Doing doing;

        public bool OnPhone => (doing & Doing.OnPhone) != 0;
        public bool Away => (doing & Doing.Away) != 0;
        public bool Smiling => (doing & Doing.Smiling) != 0;
        public bool Sitting => (doing & Doing.Sitting) != 0;
        public bool Fallen => (doing & Doing.Fallen) != 0;

        public static CrewPose OfLocalPlayer()
        {
            var body = PlayerController.Instance.transform;
            var buffs = PlayerBuffs.Instance;
            return new CrewPose
            {
                time = Time.unscaledTime, position = body.position, yaw = body.eulerAngles.y, patience = buffs.PatienceMultiplier,
                role = (byte)ContentDatabase.CharacterIndex(buffs.Character.key),
                doing = (buffs.IsOnPhone ? Doing.OnPhone : 0) | (buffs.IsAway ? Doing.Away : 0) | (buffs.IsSmiling ? Doing.Smiling : 0)
                    | (InputLock.ToiletActive ? Doing.Sitting : 0) | (InputLock.Fallen ? Doing.Fallen : 0)
            };
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(time);
            writer.Write(position.x);
            writer.Write(position.y);
            writer.Write(position.z);
            writer.Write(yaw);
            writer.Write(patience);
            writer.Write((byte)doing);
            writer.Write(role);
        }

        public static CrewPose Read(BinaryReader reader) => new CrewPose
        {
            time = Number(reader, Forever), position = new Vector3(Number(reader, FarAway), Number(reader, FarAway), Number(reader, FarAway)),
            yaw = Number(reader, 360f), patience = Mathf.Clamp(Number(reader, 1f), 0.25f, 1f), doing = (Doing)reader.ReadByte(),
            role = Role(reader.ReadByte())
        };

        private static byte Role(byte role) => role < ContentDatabase.Characters.Count ? role : throw new FormatException("нет такого персонажа");

        private static float Number(BinaryReader reader, float limit)
        {
            float value = reader.ReadSingle();
            if (float.IsNaN(value)) throw new FormatException("не число");
            return Mathf.Clamp(value, -limit, limit);
        }
    }
}
