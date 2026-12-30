using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Gazon.Core
{
    /// <summary>
    /// Сообщение, которое ещё не перевели: русский шаблон и что в него подставить. Напарники получают его как есть, и каждый
    /// читает на своём языке. Обычная строка становится им сама, со значениями — Phrase.F("… {0}", x).
    /// </summary>
    public readonly struct Phrase
    {
        private enum Look : byte { Plain, Cell, NoIcon, Name, NoDot }
        private enum Part : byte { Text, Whole, Number, Phrase }

        private const int Deepest = 3;
        // Чужому шаблону не верим: «{0:D999999999}» съело бы всю память.
        private static readonly Regex Strange = new Regex(@"\{(?!\d(:0)?\})");

        private readonly string ru;
        private readonly object[] parts;
        private readonly Look look;

        private Phrase(string ru, object[] parts, Look look = Look.Plain)
        {
            this.ru = ru;
            this.parts = parts;
            this.look = look;
        }

        public static implicit operator Phrase(string ru) => new Phrase(ru, null);

        /// <param name="parts">Строки (их тоже переведут), int, float и другие Phrase.</param>
        public static Phrase F(string ru, params object[] parts) => new Phrase(ru, parts);
        /// <summary>Ячейка: А1 или A1.</summary>
        public static Phrase Cell(string label) => new Phrase(label, null, Look.Cell);
        /// <summary>Название без картинки в начале.</summary>
        public static Phrase NoIcon(string ru) => new Phrase(ru, null, Look.NoIcon);
        /// <summary>«Лёха» из «🏋 Лёха, 23».</summary>
        public static Phrase Name(string ru) => new Phrase(ru, null, Look.Name);

        public bool IsEmpty => string.IsNullOrEmpty(ru);
        /// <summary>Без точки в конце: дальше предложение продолжится.</summary>
        public Phrase NoDot => new Phrase(ru, parts, Look.NoDot);

        /// <summary>На языке этого игрока.</summary>
        public override string ToString()
        {
            if (IsEmpty) return "";
            if (look == Look.Cell) return Loc.Cell(ru);
            string text = parts == null ? Loc.T(ru) : Loc.F(ru, (object[])parts.Clone());
            return look switch
            {
                Look.NoIcon => UI.EmojiText.Split(text, out _),
                Look.Name => UI.EmojiText.Split(text, out _).Split(',')[0],
                Look.NoDot => text.EndsWith(".") ? text.Substring(0, text.Length - 1) : text,
                _ => text
            };
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write((byte)look);
            writer.Write(ru ?? "");
            writer.Write((byte)(parts?.Length ?? 0));
            if (parts == null) return;
            foreach (var part in parts)
                switch (part)
                {
                    case string text:
                        writer.Write((byte)Part.Text);
                        writer.Write(text);
                        break;
                    case int whole:
                        writer.Write((byte)Part.Whole);
                        writer.Write(whole);
                        break;
                    case float number:
                        writer.Write((byte)Part.Number);
                        writer.Write(number);
                        break;
                    case Phrase phrase:
                        writer.Write((byte)Part.Phrase);
                        phrase.Write(writer);
                        break;
                    default:
                        throw new ArgumentException($"{part?.GetType()} в сообщении не передать: {ru}");
                }
        }

        public static Phrase Read(BinaryReader reader) => Read(reader, 0);

        private static Phrase Read(BinaryReader reader, int depth)
        {
            if (depth > Deepest) throw new FormatException("сообщение в сообщении в сообщении");
            var look = (Look)reader.ReadByte();
            string ru = reader.ReadString();
            int count = reader.ReadByte();
            if (look > Look.NoDot || (look == Look.Cell && ru.Length == 0)) throw new FormatException("непонятное сообщение");
            if (count == 0) return new Phrase(ru, null, look);
            if (Strange.IsMatch(ru)) throw new FormatException("странный шаблон");
            var parts = new object[count];
            for (int i = 0; i < count; i++)
                parts[i] = (Part)reader.ReadByte() switch
                {
                    Part.Text => reader.ReadString(),
                    Part.Whole => reader.ReadInt32(),
                    Part.Number => reader.ReadSingle(),
                    Part.Phrase => Read(reader, depth + 1),
                    _ => throw new FormatException("непонятное сообщение")
                };
            return new Phrase(ru, parts, look);
        }
    }
}
