#!/usr/bin/env python3
"""Одевает Universal Base Characters: базовые текстуры пака — люди в нижнем белье, а «Глазу Бога»
нужны кофты шести цветов. Рисует кофту/джинсы/кроссовки прямо в UV-развёртке: для каждого пикселя
текстуры интерполируется позиция на теле в T-позе и по ней выбирается ткань. Меш не меняется.

Запуск: python3 Tools/art/paint_clothes.py   (нужны numpy и pillow)
Результат: Assets/Art/Characters/<M|F>_<ключ>.png и Assets/Resources/Characters/F_baddie.png (грязнулька)
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
PACK = ROOT / "Assets/ThirdPatry/Universal Base Characters[Standard]/Universal Base Characters[Standard]/Base Characters"
OUT = ROOT / "Assets/Art/Characters"
OUT_BADDIE = ROOT / "Assets/Resources/Characters/F_baddie.png"  # грузится кодом, см. CharacterLook.DressBaddie
SIZE = 1024

# Порядок и ключи совпадают с CustomerColors в C#. Последние два — спецодежда.
TOPS = {
    "red": (214, 48, 49), "blue": (30, 94, 220), "green": (38, 160, 82),
    "yellow": (245, 200, 40), "pink": (245, 120, 175), "purple": (125, 65, 195),
    "courier": (250, 205, 20),
}
JEANS = {"M": (52, 66, 98), "F": (62, 78, 112)}
MODELS = {
    "M": ("Superhero_Male_FullBody.gltf", "T_Superhero_Male_Ligh.png", "MI_Superhero_Male"),
    "F": ("Superhero_Female_FullBody.gltf", "T_Superhero_Female_Light_BaseColor.png", "MI_Superhero_Female"),
}
COMP = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
DIM = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


class Gltf:
    def __init__(self, path):
        self.j = json.loads(path.read_text())
        self.bin = (path.parent / self.j["buffers"][0]["uri"]).read_bytes()

    def acc(self, i):
        a = self.j["accessors"][i]
        v = self.j["bufferViews"][a["bufferView"]]
        n = DIM[a["type"]]
        dt = np.dtype(COMP[a["componentType"]])
        off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        stride = v.get("byteStride", dt.itemsize * n)
        raw = np.frombuffer(self.bin, np.uint8, stride * (a["count"] - 1) + dt.itemsize * n, off)
        idx = np.arange(a["count"])[:, None] * stride + np.arange(dt.itemsize * n)[None]
        return raw[idx].copy().view(dt).reshape(a["count"], n)

    def bind_positions(self):
        """Позиции суставов в T-позе — из обратных bind-матриц."""
        s = self.j["skins"][0]
        m = self.acc(s["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
        p = np.linalg.inv(m)[:, :3, 3]
        return {self.j["nodes"][n]["name"]: p[k] for k, n in enumerate(s["joints"])}


def bake_positions(g, material):
    prim = next(p for m in g.j["meshes"] for p in m["primitives"]
                if g.j["materials"][p["material"]]["name"] == material)
    pos = g.acc(prim["attributes"]["POSITION"]).astype(np.float64)
    uv = g.acc(prim["attributes"]["TEXCOORD_0"]).astype(np.float64) % 1.0 * SIZE
    tri = g.acc(prim["indices"]).reshape(-1, 3)
    out = np.zeros((SIZE, SIZE, 3))
    hit = np.zeros((SIZE, SIZE), bool)
    for t in tri:
        a, b, c = uv[t]
        x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1
        x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, SIZE), min(y1, SIZE)
        d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(d) < 1e-9 or x1 <= x0 or y1 <= y0:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1] + 0.5
        w0 = ((b[1] - c[1]) * (xx - c[0]) + (c[0] - b[0]) * (yy - c[1])) / d
        w1 = ((c[1] - a[1]) * (xx - c[0]) + (a[0] - c[0]) * (yy - c[1])) / d
        w2 = 1 - w0 - w1
        k = np.minimum(np.minimum(w0, w1), w2) > -0.08  # небольшой нахлёст закрывает швы
        p = w0[..., None] * pos[t[0]] + w1[..., None] * pos[t[1]] + w2[..., None] * pos[t[2]]
        inside = np.minimum(np.minimum(w0, w1), w2) >= 0
        write = inside | (k & ~hit[y0:y1, x0:x1])
        out[y0:y1, x0:x1][write] = p[write]
        hit[y0:y1, x0:x1] |= inside
    return out, (np.abs(out).sum(-1) > 0)


def eyeliner(picture):
    """Стрелки и помада: на развёртке 1024 глаза женской модели в (135, 182) и (241, 182), рот в (188, 270)."""
    draw = ImageDraw.Draw(picture)
    for cx, side in ((135, -1), (241, 1)):
        draw.arc((cx - 27, 160, cx + 27, 206), 180, 360, fill=(14, 12, 18), width=8)
        draw.polygon([(cx + side * 20, 172), (cx + side * 27, 184), (cx + side * 50, 156)], fill=(14, 12, 18))
    mouth = picture.crop((155, 254, 221, 288))
    tint = Image.new("RGB", mouth.size, (150, 40, 70))
    mask = Image.new("L", mouth.size, 0)
    ImageDraw.Draw(mask).polygon([(2, 18), (24, 4), (33, 9), (42, 4), (64, 18), (42, 29), (24, 29)], fill=150)
    picture.paste(tint, (155, 254), mask.filter(ImageFilter.GaussianBlur(2)))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for sex, (gltf, tex, mat) in MODELS.items():
        g = Gltf(PACK / "Godot - UE" / gltf)
        j = g.bind_positions()
        pos, hit = bake_positions(g, mat)
        x, y, z = np.abs(pos[..., 0]), pos[..., 1], pos[..., 2]
        skin = Image.open(PACK / "Textures" / tex).convert("RGB").resize((SIZE, SIZE), Image.LANCZOS)
        rgb = np.asarray(skin).astype(np.float64)
        lum = rgb.mean(-1)
        soft = np.asarray(Image.fromarray(lum.astype(np.uint8)).filter(ImageFilter.GaussianBlur(24))).astype(float)
        shade = np.clip(1 + (lum / np.maximum(soft, 1) - 1) * 0.35, 0.8, 1.15)[..., None]

        wrist = abs(j["hand_l"][0]) - 0.015
        ankle = j["foot_l"][1] + 0.0
        waist = j["pelvis"][1] + 0.02
        neck_y, neck_z = j["neck_01"][1], j["neck_01"][2]
        arm = (x > abs(j["upperarm_l"][0])) & (y > waist + 0.25)  # y — иначе бёдра попадают в «рукав»
        # Ворот: наклонная плоскость — спереди ниже, сзади выше.
        collar = neck_y + 0.035 - (z - neck_z) * 0.55
        head = ~arm & (y > collar) & (x < 0.14)
        hand = arm & (x > wrist)
        shoe = ~arm & (y < ankle)
        legs = ~arm & (y >= ankle) & (y < waist)
        top = hit & ~head & ~hand & ~shoe & ~legs

        tops = dict(TOPS, baddie=(34, 34, 40)) if sex == "F" else TOPS
        for key, color in tops.items():
            img = rgb.copy()

            def fill(mask, c, k=1.0):
                img[mask] = (np.array(c) * k * shade)[mask] if np.ndim(c) == 1 else c[mask]

            fill(top, color)
            fill(top & ~arm & (y < waist + 0.05), color, 0.8)            # резинка снизу
            fill(top & (x > wrist - 0.045), color, 0.8)                  # манжеты
            fill(top & ~arm & (y > collar - 0.028) & (x < 0.13), color, 0.75)  # ворот
            fill(top & ~arm & (x < 0.007) & (z > 0) & (y > waist + 0.05), (225, 225, 230))  # молния
            if key == "courier":
                band = top & ((np.abs(y - (waist + 0.17)) < 0.022) & ~arm | (np.abs(x - (wrist - 0.12)) < 0.02))
                fill(band, (235, 238, 240))                              # светоотражайка
                fill(legs, (45, 47, 54))
            else:
                fill(legs, JEANS[sex])
            fill(legs & (y < ankle + 0.03), (38, 48, 74))
            fill(shoe, (238, 238, 240) if key != "courier" else (30, 30, 34))
            fill(shoe & (y < 0.028), (110, 112, 118))                    # подошва
            if key == "baddie":
                fill(legs, (112, 142, 182))                              # светлый клёш
                fill(shoe, (28, 28, 32))
                fill(shoe & (y < 0.04), (70, 72, 80))                    # толстая подошва
            picture = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))
            if key == "baddie":
                eyeliner(picture)
                OUT_BADDIE.parent.mkdir(parents=True, exist_ok=True)
                picture.save(OUT_BADDIE, optimize=True)
                continue
            picture.save(OUT / f"{sex}_{key}.png", optimize=True)
        print(sex, "готово; запястье", round(wrist, 2), "пояс", round(waist, 2), "ворот", round(neck_y, 2))


if __name__ == "__main__":
    main()
