#!/usr/bin/env python3
"""Дописывает в .meta картинок, шрифтов и текстов раздел импортёра, если его нет (guid не меняется).

Нужен, когда ассет добавили без Unity: по .meta с одним guid Unity 6.7 импортирует .png и .ttf
как неизвестный файл, и LoadAssetAtPath<Texture2D> / Resources.Load<Font> возвращают null.
Запуск: python3 Tools/art/make_meta.py
"""
import re
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "Assets"
# Образцы — .meta, которые записала сама Unity.
PNG = ASSETS / ("ThirdPatry/Universal Base Characters[Standard]/Universal Base Characters[Standard]/"
                "Base Characters/Textures/T_Eye_Brown.png.meta")
TTF = ASSETS / "TextMesh Pro/Fonts/LiberationSans.ttf.meta"
TEXT = ("TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n"
        "  assetBundleVariant: \n")


def importer(path):
    if path.suffix == ".txt":
        return TEXT
    template = (PNG if path.suffix == ".png" else TTF).read_text(encoding="utf-8")
    block = template[re.search(r"^\w+Importer:", template, re.M).start():]
    if "Emoji" in path.parts:  # иконки интерфейса: прозрачный фон, края не заворачиваются
        block = block.replace("alphaIsTransparency: 0", "alphaIsTransparency: 1")
        block = block.replace("wrapU: 0", "wrapU: 1").replace("wrapV: 0", "wrapV: 1")
    return block


def main():
    fixed = 0
    for folder in ("Art", "Resources"):
        for path in sorted((ASSETS / folder).rglob("*")):
            if path.suffix not in (".png", ".ttf", ".txt"):
                continue
            meta = Path(f"{path}.meta")
            old = meta.read_text(encoding="utf-8") if meta.exists() else ""
            if re.search(r"^(Texture|TrueTypeFont|TextScript)Importer:", old, re.M):
                continue
            found = re.search(r"^guid: (\w+)", old, re.M)
            guid = found.group(1) if found else uuid.uuid4().hex
            meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{importer(path)}", encoding="utf-8", newline="\n")
            fixed += 1
    print(f"OK: исправлено .meta: {fixed}")


if __name__ == "__main__":
    main()
