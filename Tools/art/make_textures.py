#!/usr/bin/env python3
"""Фактуры помещения: пол с потёртостями, штукатурка, потолочная плитка, асфальт.

Все тайлятся без швов. У пола в альфа-канале гладкость (швы и потёртости матовые, плитка блестит),
её включает SceneBuilder.CreateMaterial(smoothnessInAlpha: true).
Запуск: python3 Tools/art/make_textures.py && python3 Tools/art/make_meta.py   (нужны numpy и pillow)
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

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


if __name__ == "__main__":
    floor(), wall(), ceiling(), asphalt()
    print("OK:", ", ".join(sorted(p.name for p in OUT.glob("*.png"))))
