#!/usr/bin/env python3
"""Фактуры: пол с потёртостями, штукатурка, потолок, асфальт, плитка тротуара, материалы вещей и картинки коробок.

Все тайлятся без швов. У пола в альфа-канале гладкость (швы и потёртости матовые, плитка блестит),
её включает SceneBuilder.CreateMaterial(smoothnessInAlpha: true).
Запуск: python3 Tools/art/make_textures.py && python3 Tools/art/make_meta.py   (нужны numpy и pillow)
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = Path(__file__).resolve().parents[2] / "Assets/Art/Textures"
rng = np.random.default_rng(12)


def noise(size, cells):
    """Плавный бесшовный шум −1..1: случайная решётка cells×cells, растянутая с заворотом краёв."""
    grid = rng.uniform(-1, 1, (cells, cells))
    wrapped = np.pad(grid, 2, mode="wrap")
    scale = size // cells
    image = Image.fromarray(wrapped.astype(np.float32)).resize([(cells + 4) * scale] * 2, Image.BICUBIC)
    return np.asarray(image)[2 * scale:2 * scale + size, 2 * scale:2 * scale + size]


def save(name, rgb, alpha=None):
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)
    image = Image.fromarray(rgb)
    if alpha is not None:
        image.putalpha(Image.fromarray(np.clip(alpha * 255, 0, 255).astype(np.uint8)))
    OUT.mkdir(parents=True, exist_ok=True)
    image.save(OUT / f"{name}.png", optimize=True)


def streaks(size, count, length, width):
    """Следы тележек и подошв: короткие дуги, завёрнутые через края."""
    layer = Image.new("L", (size * 3, size * 3), 0)
    draw = ImageDraw.Draw(layer)
    for _ in range(count):
        x, y = rng.uniform(size, 2 * size, 2)
        angle, bend = rng.uniform(0, np.pi * 2), rng.uniform(-0.012, 0.012)
        points = []
        for _ in range(int(rng.uniform(0.3, 1) * length)):
            points.append((x, y))
            x, y, angle = x + 4 * np.cos(angle), y + 4 * np.sin(angle), angle + bend
        draw.line(points, fill=int(rng.uniform(60, 190)), width=width)
    a = np.asarray(layer.filter(ImageFilter.GaussianBlur(1.6))).astype(float) / 255
    return sum(a[i * size:(i + 1) * size, j * size:(j + 1) * size] for i in range(3) for j in range(3))


def floor():
    size, tiles = 1024, 8  # 8×8 плиток по 0,8 м
    step = size // tiles
    rgb = np.zeros((size, size, 3))
    gloss = np.zeros((size, size))
    for i in range(tiles):
        for j in range(tiles):
            base = np.array((232, 224, 209) if (i + j) % 2 else (208, 200, 184), float)
            area = np.s_[i * step:(i + 1) * step, j * step:(j + 1) * step]
            rgb[area] = base * rng.uniform(0.95, 1.03) + rng.uniform(-3, 3, 3)
            gloss[area] = rng.uniform(0.56, 0.66)
    dirt = noise(size, 8) * 0.6 + noise(size, 32) * 0.4
    marks = np.clip(streaks(size, 40, 60, 3) + streaks(size, 26, 24, 6) * 0.6, 0, 1)
    rgb *= (1 + dirt * 0.035 - marks * 0.17)[..., None]
    gloss += dirt * 0.07 - marks * 0.25
    edge = np.minimum(np.arange(size) % step, step - 1 - np.arange(size) % step)
    seam = np.minimum(edge[:, None], edge[None])
    rgb[seam < 1] = (160, 152, 138)
    rgb[seam == 1] *= 0.93
    gloss[seam < 2] = 0.12
    save("floor", rgb, gloss)


def wall():
    size = 512
    grain = noise(size, 128) * 0.5 + noise(size, 64) * 0.3 + noise(size, 8) * 0.25
    save("wall", np.repeat((248 + grain * 5)[..., None], 3, 2))


def ceiling():
    size, step = 512, 256  # 2×2 плиты по 0,6 м
    value = 238 + noise(size, 128) * 5
    pores = rng.random((size, size)) > 0.985
    value[pores] -= 26
    edge = np.minimum(np.arange(size) % step, step - 1 - np.arange(size) % step)
    seam = np.minimum(edge[:, None], edge[None])
    value[seam < 7] = 250
    value[seam == 7] = 170
    save("ceiling", np.repeat(value[..., None], 3, 2))


def asphalt():
    size = 512
    value = 205 + noise(size, 256) * 26 + noise(size, 8) * 16
    save("asphalt", np.repeat(value[..., None], 3, 2))


def grey(name, value):
    save(name, np.repeat(np.asarray(value, float)[..., None], 3, 2))


# ---------- Материалы вещей (make_props.py): светлые, цвет задаёт сам материал. Повтор — раз в метр ----------

def scratches(size, count, length, width, straight=False):
    layer = Image.new("L", (size * 3, size * 3), 0)
    draw = ImageDraw.Draw(layer)
    for _ in range(count):
        x, y = rng.uniform(size, 2 * size, 2)
        a = 0 if straight else rng.uniform(0, np.pi)
        k = rng.uniform(.3, 1) * length
        draw.line((x, y, x + np.cos(a) * k, y + np.sin(a) * k), fill=int(rng.uniform(50, 170)), width=width)
    a = np.asarray(layer.filter(ImageFilter.GaussianBlur(.7))).astype(float) / 255
    return np.clip(sum(a[i * size:(i + 1) * size, j * size:(j + 1) * size] for i in range(3) for j in range(3)), 0, 1)


def plastic():
    size = 512
    dirt = np.clip(noise(size, 8) * .7 + noise(size, 32) * .5, 0, 1)
    grey("plastic", 246 + noise(size, 256) * 4 - dirt * 9 - scratches(size, 60, 60, 2) * 20)


def brushed():
    size = 512
    lines = np.repeat(rng.uniform(-1, 1, (size, 1)), size, 1) * .5 + scratches(size, 500, 160, 1, straight=True) * -1.2
    grey("brushed", 238 + lines * 13 + noise(size, 8) * 8)


def rusty():
    size = 512
    spots = np.clip((noise(size, 16) * .6 + noise(size, 64) * .5 - .52) * 5, 0, 1)
    drip = np.clip(noise(size, 32) * .5 + np.repeat(noise(size, 64)[:1], size, 0) * .7 - .3, 0, 1)
    base = np.repeat((240 + noise(size, 128) * 6 - scratches(size, 50, 50, 2) * 25)[..., None], 3, 2)
    base = base * (1 - drip[..., None] * [.1, .16, .24])
    save("rusty", base * (1 - spots[..., None]) + np.array([150, 96, 62]) * spots[..., None] * 1.05)


def cardboard():
    size = 512
    waves = np.sin(np.arange(size) / size * 2 * np.pi * 96) * 3
    fibre = np.asarray(Image.fromarray(rng.integers(0, 255, (size, size), np.uint8)).filter(ImageFilter.BoxBlur(1))).astype(float) - 127
    grey("cardboard", 236 + waves[:, None] + fibre * .12 + noise(size, 8) * 10)


def wood():
    size = 512
    y = np.arange(size)[:, None] / size
    bend = noise(size, 4) * .035 + noise(size, 8) * .012
    rings = np.sin((y + bend) * 2 * np.pi * 26)
    fine = np.repeat(rng.uniform(-1, 1, (size, 1)), size, 1)
    grey("wood", 226 + np.sign(rings) * np.abs(rings) ** .5 * 15 + fine * 6 + noise(size, 64) * 4)


def fabric():
    size = 512
    k = np.arange(size) / size * 2 * np.pi * 64
    weave = np.sin(k)[:, None] * np.sin(k + np.pi / 2)[None]
    grey("fabric", 222 + weave * 20 + noise(size, 128) * 10 + noise(size, 8) * 14)


def paving():
    """Тротуарная плитка: кирпичики со сдвигом, пара выбитых."""
    size, rows = 1024, 16
    step = size // rows
    value = np.zeros((size, size))
    for r in range(rows):
        shift = step if r % 2 else 0
        for c in range(rows // 2):
            tone = 196 + rng.uniform(-14, 12) - (46 if rng.random() < .03 else 0)
            x0 = (c * 2 * step + shift) % size
            for x in {x0, x0 - size}:
                value[r * step:(r + 1) * step, max(0, x):max(0, x + 2 * step)] = tone
    yy, xx = np.mgrid[:size, :size]
    edge_y = np.minimum(yy % step, step - 1 - yy % step)
    sx = (xx + (yy // step % 2) * step) % (2 * step)
    seam = np.minimum(edge_y, np.minimum(sx, 2 * step - 1 - sx))
    value += noise(size, 256) * 9 + noise(size, 8) * 10
    value[seam < 3] = 118
    value[seam == 3] *= .9
    grey("paving", value)


# ---------- Нарисованный свет (SceneBuilder.Shade): 128 — без изменений, темнее — тень и грязь, светлее — пятно от лампы.
# Картинка на всю комнату, без повтора. Координаты — из RoomLayout.cs: подвинул мебель там — поправь здесь ----------

ROOM_W, ROOM_D = 22., 13.
LAMPS = [(x, z) for x in (2.75, 8.25, 13.75, 19.25) for z in (4.6, 8.6)]
RACKS = [(6.5, z, 12.5, z + .7) for z in (3., 6., 9.)]  # А, Б, В: Г докупают позже
SOLID = [(16., 2., 16.6, 11.), (.8, 11., 3., 12.1), (18.8, 10.6, 21.2, 12.5)]  # стойка, возвраты, примерочная


def facade():
    """Панелька: 4 окна на 4 этажа, 12 × 11,2 м. facade_lit — те же окна вечером: кто дома, а кто на смене."""
    n, cell = 512, 128
    rng = np.random.default_rng(11)
    day, lit = Image.new("RGB", (n, n), (178, 172, 160)), Image.new("RGB", (n, n), (0, 0, 0))
    d, e = ImageDraw.Draw(day), ImageDraw.Draw(lit)
    glow = [(255, 196, 110), (255, 214, 150), (255, 170, 90), (120, 160, 255)]
    home = set(rng.permutation(16)[:7].tolist())
    for k in range(16):
        x, y = k % 4 * cell, k // 4 * cell
        v = int(rng.integers(-9, 10))
        d.rectangle((x, y, x + cell, y + cell), fill=(178 + v, 172 + v, 160 + v))
        d.rectangle((x, y, x + cell, y + 3), fill=(112, 108, 102))
        d.rectangle((x, y, x + 3, y + cell), fill=(122, 118, 112))
        wide = k % 4 in (1, 2)
        x0, x1, y0, y1 = x + (26 if wide else 38), x + (106 if wide else 92), y + 34, y + 94
        d.rectangle((x0 - 5, y0 - 5, x1 + 5, y1 + 5), fill=(214, 210, 200))
        d.rectangle((x0, y0, x1, y1), fill=(66, 78, 96))
        d.polygon([(x0, y1), (x0 + 22, y0), (x0 + 38, y0), (x0 + 12, y1)], fill=(88, 102, 122))
        if k in home:
            e.rectangle((x0, y0, x1, y1), fill=glow[int(rng.integers(0, 4))])
            if rng.random() < .5:  # штора
                e.rectangle((x0, y0, x0 + 16, y1), fill=(150, 80, 50))
        for img in (d, e):
            img.rectangle(((x0 + x1) // 2 - 2, y0, (x0 + x1) // 2 + 2, y1), fill=(214, 210, 200) if img is d else (0, 0, 0))
        if wide and k // 4 % 2 == 0:  # балкон, на нём чья-то жизнь
            tint = [(150, 96, 74), (96, 124, 112), (150, 140, 96)][int(rng.integers(0, 3))]
            d.rectangle((x0 - 9, y1 - 14, x1 + 9, y1 + 18), fill=tint)
            e.rectangle((x0 - 9, y1 - 14, x1 + 9, y1 + 18), fill=(0, 0, 0))
        d.rectangle((x0 + 4, y1 + 20, x0 + 8, min(y1 + 20 + int(rng.integers(4, 13)), y + cell - 1)), fill=(150, 144, 134))
    save("facade", np.asarray(day).astype(float) + noise(n, 64)[..., None] * 7)
    save("facade_lit", np.asarray(lit).astype(float))


def shade(name, k):
    """k — множитель яркости 0..2."""
    a = np.clip(k * 128 + np.random.default_rng(3).uniform(-.8, .8, k.shape), 0, 255)  # шум прячет ступеньки
    grey(name, a[::-1])  # v растёт вверх, строки картинки — вниз


def plan(width):
    """Координаты X, Z каждой точки картинки width×width/2."""
    z, x = np.mgrid[:width // 2, :width]
    return (x + .5) / width * ROOM_W, (z + .5) / (width // 2) * ROOM_D


def away(x, z, box):
    """Расстояние до прямоугольника, внутри 0."""
    return np.hypot(np.maximum(0, np.maximum(box[0] - x, x - box[2])), np.maximum(0, np.maximum(box[1] - z, z - box[3])))


def pools(x, z, radius):
    return sum(np.exp(-((x - a) ** 2 + (z - b) ** 2) / radius ** 2) for a, b in LAMPS)


def edges(x, z):
    return np.minimum(np.minimum(x, ROOM_W - x), np.minimum(z, ROOM_D - z))


def room_noise(width, cells):
    return noise(width, cells)[:width // 2]


def shade_floor():
    n = 1024
    x, z = plan(n)
    k = .8 + .5 * np.clip(pools(x, z, 2.5), 0, 1.2)
    k *= 1 - .42 * np.exp(-edges(x, z) / .45)
    for box in SOLID:
        k *= 1 - .5 * np.exp(-away(x, z, box) / .28)
    for box in RACKS:  # под стеллажом темно, но не черно: ножки тонкие
        k *= 1 - .45 * np.exp(-away(x, z, box) / .25)
    # Где ходят, там затёрто: от двери к окнам и от ворот вдоль стеллажей.
    def path(x0, z0, x1, z1, w):
        t = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2), 0, 1)
        return np.exp(-(((x - x0 - t * (x1 - x0)) ** 2 + (z - z0 - t * (z1 - z0)) ** 2) / w ** 2))
    worn = np.maximum.reduce([path(22, 6.5, 17.5, 4.5, .7), path(22, 6.5, 17.5, 8.5, .7), path(4, 4.9, 15, 4.9, .6), path(4, 7.9, 15, 7.9, .6), path(14.3, 3, 14.3, 10.5, .7)])
    blots = np.clip(room_noise(n, 16) * .6 + room_noise(n, 64) * .5 - .15, 0, 1)
    k *= 1 - blots * (.13 + .16 * worn) - .05 * worn
    marks = np.clip(streaks(n, 34, 46, 2), 0, 1)[:n // 2]
    k *= 1 - marks * .2
    for a, b, r in ((15.1, 10.4, .3), (4.9, 9.9, .42), (19.9, 3.3, .24), (13.4, 1.2, .35)):  # пролитое, которое «само высохнет»
        ring = np.hypot(x - a, (z - b) * 1.15) + room_noise(n, 32) * .05
        k *= 1 - .2 * np.exp(-((ring - r) / .035) ** 2) - .1 * (ring < r)
    shade("shade_floor", k)


def shade_ceiling():
    n = 1024
    x, z = plan(n)
    z = ROOM_D - z  # потолок смотрит вниз, картинка идёт навстречу Z
    k = .72 + .42 * np.clip(pools(x, z, 1.7), 0, 1.2)
    k *= 1 - .45 * np.exp(-edges(x, z) / .5)
    k *= 1 - .1 * np.clip(room_noise(n, 8), 0, 1)
    for a, b, r in ((11.3, 11.2, .75), (17.1, 1.5, .5), (5.4, 6.4, .4)):  # соседи сверху затопили
        ring = np.hypot(x - a, z - b) + room_noise(n, 32) * .16 + room_noise(n, 16) * .14
        k *= 1 - .3 * np.exp(-((ring - r) / .05) ** 2) - .13 * (ring < r)
    shade("shade_ceiling", k)


def shade_wall():
    """8 м × высота комнаты, по длине повторяется."""
    n = 1024
    y = (np.arange(n // 2)[:, None] + .5) / (n // 2) * 3.2
    k = np.interp(y, (0, .9, 1.15, 1.7, 2.3, 2.85, 3.2), (.66, .86, 1.04, 1.18, 1.1, .9, .66)) * np.ones((1, n))
    drip = np.clip(np.repeat(noise(n, 128)[:1], n // 2, 0) * .8 + np.repeat(noise(n, 32)[:1], n // 2, 0) * .5 - .45, 0, 1)
    k *= 1 - drip * np.clip((y - 1.6) / 1.6, 0, 1) * .28
    blots = np.clip(room_noise(n, 16) * .7 + room_noise(n, 64) * .4 - .25, 0, 1)
    k *= 1 - blots * .16
    hands = np.exp(-((y - 1.3) / .22) ** 2) * np.clip(room_noise(n, 32) + .1, 0, 1)
    shade("shade_wall", k * (1 - hands * .15))


# ---------- Коробки заказов: сетка 2×2 — верх, низ, перед/зад, бока (см. parcel() в make_props.py) ----------

def parcels():
    from make_signs import FONTS
    bold = lambda size: ImageFont.truetype(str(FONTS / "RussoOne-Regular.ttf"), size)
    n = 512  # сторона одной клетки, 0,4 м
    looks = {  # имя: (картон, скотч, цвет скотча, надпись на скотче)
        "parcel_0": ((201, 150, 96), (0, 91, 255), (255, 255, 255), "gazon"),
        "parcel_1": ((186, 136, 86), (226, 196, 150), None, ""),
        "parcel_2": ((232, 229, 222), (0, 91, 255), (255, 255, 255), "gazon"),
        # Дальше — посылки конкурента: приезжают, когда вас туда уволили (World/Box.cs).
        "parcel_3": ((205, 156, 104), (140, 40, 190), (255, 255, 255), "VILBERIS"),
        "parcel_4": ((236, 228, 240), (140, 40, 190), (255, 255, 255), "VILBERIS"),
    }
    for name, (base, tape, ink, word) in looks.items():
        im = Image.new("RGB", (n * 2, n * 2), base)
        d = ImageDraw.Draw(im)
        dark = tuple(int(c * .55) for c in base)

        def strip(x, y, w, h):
            d.rectangle((x, y, x + w, y + h), fill=tape)
            if word:
                text = Image.new("RGBA", (h if h > w else w, w if h > w else h), (0, 0, 0, 0))
                t = ImageDraw.Draw(text)
                for k in range(0, text.width, 210 if word == "gazon" else 290):
                    t.text((k + 20, text.height / 2), word, font=bold(int(text.height * .6)), fill=ink, anchor="lm")
                text = text.rotate(90, expand=True) if h > w else text
                im.paste(text, (x, y), text)
        # верх: стык клапанов под скотчем, наклейка с адресом
        d.line((n + n // 2, 0, n + n // 2, n), fill=dark, width=4)
        strip(n + n // 2 - 42, 0, 84, n)
        d.line((n // 2, 0, n // 2, n), fill=dark, width=4)
        strip(n // 2 - 42, 0, 84, n)
        for cx in (0, 1):  # боковины: у высоты 0,3 м картинка занимает середину клетки
            y0 = n + n // 8
            x0 = cx * n
            if cx == 0:
                strip(x0 + n // 2 - 42, y0, 84, 110)
                # адресная наклейка
                lx, ly = x0 + 285, y0 + 130
                d.rounded_rectangle((lx, ly, lx + 185, ly + 210), 8, fill=(250, 250, 246))
                px = lx + 14
                while px < lx + 165:
                    w = int(rng.integers(2, 7))
                    d.rectangle((px, ly + 14, px + w, ly + 80), fill=(25, 25, 30))
                    px += w + int(rng.integers(3, 7))
                for k in range(5):
                    d.rectangle((lx + 14, ly + 98 + k * 17, lx + 14 + int(rng.uniform(70, 155)), ly + 105 + k * 17), fill=(120, 124, 134))
                d.rectangle((lx + 120, ly + 178, lx + 172, ly + 200), fill=(0, 91, 255))
            else:
                for k in range(2):  # «верх» стрелками
                    ax, ay = x0 + 70 + k * 74, y0 + 230
                    d.polygon([(ax, ay - 70), (ax + 28, ay - 34), (ax - 28, ay - 34)], fill=dark)
                    d.rectangle((ax - 9, ay - 34, ax + 9, ay + 20), fill=dark)
                d.rectangle((x0 + 36, y0 + 262, x0 + 178, y0 + 270), fill=dark)
        a = np.asarray(im).astype(float)
        yy, xx = np.mgrid[:n, :n]
        edge = np.minimum(np.minimum(xx, n - 1 - xx), np.minimum(yy, n - 1 - yy))
        side = np.minimum(np.minimum(xx, n - 1 - xx), np.clip(np.minimum(yy - n // 8, n - n // 8 - 1 - yy), 0, None))
        wear = np.zeros((n * 2, n * 2))
        for r in range(2):
            for c in range(2):
                wear[r * n:(r + 1) * n, c * n:(c + 1) * n] = np.exp(-(side if r else edge) / 16)
        grain = noise(n * 2, 256) * 5 + noise(n * 2, 16) * 7 + np.sin(np.arange(n * 2) * .9)[:, None] * 2.5
        a = a * (1 - .2 * wear[..., None] * (.7 + .5 * noise(n * 2, 64)[..., None])) + grain[..., None]
        save(name, a)


if __name__ == "__main__":
    floor(), wall(), ceiling(), asphalt()
    plastic(), brushed(), rusty(), cardboard(), wood(), fabric(), paving(), parcels(), facade()
    shade_floor(), shade_ceiling(), shade_wall()
    print("OK:", ", ".join(sorted(p.name for p in OUT.glob("*.png"))))
