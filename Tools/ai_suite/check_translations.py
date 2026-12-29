#!/usr/bin/env python3
"""Проверяет, что у каждого русского текста из БД и C# есть английский перевод.

Ловит и русский текст в $"..." — такие строки перевести нельзя, нужен Loc.F("... {0}", значение).
Запуск: python3 Tools/ai_suite/check_translations.py   (код возврата 1, если чего-то не хватает)
"""
import json
import re
import sys
from pathlib import Path

from translations_en import EN

ROOT = Path(__file__).resolve().parents[2]
RU = re.compile("[А-Яа-яЁё]")
TOKEN = re.compile(r'//[^\n]*|/\*.*?\*/|(\$?)"((?:\\.|[^"\\])*)"', re.S)
SKIP_LINE = re.compile(r"LogError|LogWarning|new \w+Exception|\[Header|new RackDef|Язык / Language")
SKIP_FILES = {"Loc.cs", "WebRuntime.cs"}  # второй пишет журнал для нас, игрок его текста не видит


def code_strings(path):
    """Литералы файла; "a" + "b" склеиваются в одну строку, как это делает компилятор."""
    src = path.read_text(encoding="utf-8")
    out, end = [], -1
    for m in TOKEN.finditer(src):
        if m.group(2) is None:
            continue
        line = src[src.rfind("\n", 0, m.start()) + 1:src.find("\n", m.end())]
        if SKIP_LINE.search(line):
            continue
        value = m.group(2).replace("\\n", "\n").replace('\\"', '"')
        where = f"{path.name}:{src.count(chr(10), 0, m.start()) + 1}"
        if out and not m.group(1) and re.fullmatch(r"\s*\+\s*", src[end:m.start()]):
            out[-1] = (out[-1][0], out[-1][1] + value, out[-1][2])
        else:
            out.append((where, value, bool(m.group(1))))
        end = m.end()
    return out


def main():
    problems, used = [], set()
    for path in sorted((ROOT / "Assets/Scripts").rglob("*.cs")):
        if path.name in SKIP_FILES:
            continue
        for where, value, interpolated in code_strings(path):
            if not RU.search(value):
                continue
            used.add(value)
            if interpolated:
                problems.append(f'{where}: русский текст в $"...", нужен Loc.F: {value}')
            elif value not in EN:
                problems.append(f"{where}: нет перевода: {value}")

    content = json.loads((ROOT / "Assets/Resources/GameContent.json").read_text(encoding="utf-8"))
    for table, rows in content.items():
        for row in rows:
            for value in row.values():
                if isinstance(value, str) and RU.search(value):
                    used.add(value)
                    if value not in EN:
                        problems.append(f"{table}: нет перевода: {value}")

    for ru, en in EN.items():
        if RU.search(en):
            problems.append(f"кириллица в переводе: {en}")
        if set(re.findall(r"\{\d[^}]*\}", ru)) != set(re.findall(r"\{\d[^}]*\}", en)):
            problems.append(f"разные подстановки: {ru} / {en}")
        if ru not in used and RU.search(ru):
            problems.append(f"лишний перевод, такого текста больше нет: {ru}")

    print("\n".join(problems) or f"OK: переведено всё, строк {len(EN)}")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
