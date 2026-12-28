#!/usr/bin/env python3
"""Собирает иконки для UI: в шрифтах Unity нет эмодзи, поэтому каждый эмодзи из контента и C#
кладётся картинкой в Assets/Resources/Emoji/<код>.png (см. Assets/Scripts/UI/EmojiText.cs).
Источник — Noto Emoji (Google, Apache 2.0) из npm-пакета emoji-datasource-google. Перезапускать, если добавил новый эмодзи.

Запуск: python3 Tools/art/fetch_emoji.py
"""
import io
import tarfile
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Resources/Emoji"
URL = "https://registry.npmjs.org/emoji-datasource-google/-/emoji-datasource-google-15.1.2.tgz"


def is_emoji(c):
    """Тот же набор, что EmojiText.IsEmoji в C#."""
    return c >= 0x1F000 or 0x2600 <= c <= 0x27BF or c in (0x231A, 0x23F0, 0x23F1, 0x21A9, 0x2B50)


def main():
    files = [ROOT / "Assets/Resources/GameContent.json", *(ROOT / "Assets/Scripts").rglob("*.cs")]
    codes = {ord(ch) for f in files for ch in f.read_text(encoding="utf-8") if is_emoji(ord(ch))}
    OUT.mkdir(parents=True, exist_ok=True)
    missing = {f"{c:x}" for c in codes if not (OUT / f"{c:x}.png").exists()}
    if missing:
        blob = io.BytesIO(urllib.request.urlopen(URL, timeout=300).read())
        with tarfile.open(fileobj=blob, mode="r:gz") as tar:
            for m in tar:
                if "/img/google/64/" not in m.name:
                    continue
                key = Path(m.name).stem.removesuffix("-fe0f").lstrip("0")
                if key in missing:
                    (OUT / f"{key}.png").write_bytes(tar.extractfile(m).read())
                    missing.discard(key)
    print("иконок:", len(codes) - len(missing), "| не найдены:", [chr(int(k, 16)) for k in missing])


if __name__ == "__main__":
    main()
