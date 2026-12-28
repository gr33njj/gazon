using System.Collections.Generic;
using System.Text;
using Gazon.Core;
using UnityEngine;

namespace Gazon.UI
{
    /// <summary>
    /// В шрифтах игры нет эмодзи (а в WebGL нет и системных), поэтому первый эмодзи строки
    /// показывается картинкой из Resources/Emoji, остальные вырезаются.
    /// Картинки докачивает Tools/art/fetch_emoji.py.
    /// </summary>
    public static class EmojiText
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>Делит строку на ключ иконки ("1f4e6" или null) и текст без эмодзи.</summary>
        public static string Split(string source, out string icon)
        {
            icon = null;
            source = Loc.T(source);
            if (string.IsNullOrEmpty(source)) return string.Empty;

            var text = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                int code = char.IsHighSurrogate(source[i]) && i + 1 < source.Length
                    ? char.ConvertToUtf32(source[i], source[++i])
                    : source[i];

                if (code == 0x2605) text.Append(Loc.T("зв.")); // ★ тоже нет в шрифте
                else if (IsEmoji(code)) icon ??= code.ToString("x");
                else if (code != 0xFE0F && code != 0x200D) text.Append(char.ConvertFromUtf32(code));
            }
            return text.ToString().Replace("  ", " ").Trim();
        }

        private static bool IsEmoji(int c) =>
            c >= 0x1F000 || (c >= 0x2600 && c <= 0x27BF) || c == 0x231A || c == 0x23F0 || c == 0x23F1 || c == 0x21A9 || c == 0x2B50;

        public static Texture2D Load(string icon)
        {
            if (string.IsNullOrEmpty(icon)) return null;
            if (!Cache.TryGetValue(icon, out var texture))
                Cache[icon] = texture = Resources.Load<Texture2D>("Emoji/" + icon);
            return texture;
        }
    }
}
