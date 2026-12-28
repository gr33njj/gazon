#!/usr/bin/env python3
"""Временные звуки игры: синтезирует .wav в Assets/Resources/Sounds. Как заменить на свои — Docs/Sounds.md.

    python3 Tools/art/make_sounds.py         только те, которых ещё нет: свои записи не перезатираются
    python3 Tools/art/make_sounds.py Step    переписать названные
"""
import re, sys, uuid, wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Resources/Sounds"
RATE = 22050


def sine(p): return np.sin(p * 2 * np.pi)
def square(p): return np.where(p < .5, .6, -.6)
def saw(p): return p * 2 - 1
def triangle(p): return 1 - 4 * np.abs(p - .5)


def notes(seconds, volume, shape, *hz):
    """Ноты одинаковой длины с быстрой атакой и затуханием. 0 Гц — пауза."""
    n = int(seconds * RATE)
    i = np.arange(n)
    envelope = np.minimum(1, i / 60) * (1 - i / n) ** 2 * volume
    return np.concatenate([shape(i * f / RATE % 1) * envelope if f else np.zeros(n) for f in hz])


def noise(seconds, volume, cutoff, attack=0.):
    """Шум через простой фильтр: меньше cutoff — глуше."""
    n = int(seconds * RATE)
    raw, low, out = np.random.default_rng(7).uniform(-1, 1, n), 0., np.zeros(n)
    for i in range(n):
        low += (raw[i] - low) * cutoff
        out[i] = low
    t = np.arange(n) / n
    rise = np.minimum(1, t / attack) if attack else 1
    return out / np.sqrt(cutoff) * rise * (1 - t) ** 2 * volume


def glide(seconds, volume, start, end):
    """Свист, который съезжает с одной ноты на другую и дрожит, как в мультике."""
    t = np.arange(int(seconds * RATE)) / RATE
    hz = start * (end / start) ** (t / seconds) * (1 + .04 * np.sin(t * 2 * np.pi * 18))
    return sine(np.cumsum(hz) / RATE % 1) * np.minimum(1, t / .02) * np.minimum(1, (seconds - t) / .06) * volume


def mix(*parts):
    out = np.zeros(max(len(p) for p in parts))
    for p in parts:
        out[:len(p)] += p
    return out


def rattle(seconds, hits, volume):
    """Ворота: гул и частый стук ламелей."""
    n = int(seconds * RATE)
    out = noise(seconds, volume * .5, .05, .1)
    clack = noise(.05, volume, .35)
    for at in np.linspace(0, n - len(clack) - 1, hits).astype(int):
        out[at:at + len(clack)] += clack
    return out


SOUNDS = {
    "Click": lambda: notes(.05, .25, square, 900),
    "PickUp": lambda: notes(.07, .3, triangle, 330, 495),
    "Place": lambda: noise(.13, .5, .12),
    "Cash": lambda: notes(.08, .35, triangle, 988, 1319, 1976),
    "Fine": lambda: notes(.13, .3, square, 220, 165),
    "Good": lambda: notes(.08, .3, triangle, 523, 659, 784),
    "Warn": lambda: notes(.1, .25, triangle, 440, 440),
    "Angry": lambda: notes(.11, .35, saw, 196, 185, 130),
    "Bell": lambda: notes(.22, .25, sine, 1175, 880),
    "Step": lambda: noise(.06, .16, .06),
    "Jump": lambda: noise(.12, .2, .2, .3),
    "Land": lambda: noise(.12, .4, .05),
    "Truck": lambda: notes(.28, .2, square, 1000, 0, 1000, 0, 1000),
    "Swipe": lambda: noise(.12, .2, .5),
    "Beam": lambda: notes(.045, .35, saw, 1760, 1320, 990, 1480, 740, 520),
    "QteStart": lambda: notes(.05, .35, square, 880, 1175),
    "ShiftEnd": lambda: notes(.2, .35, triangle, 784, 659, 523, 392),
    "DoorOpen": lambda: noise(.55, .22, .25, .35),
    "DoorClose": lambda: mix(noise(.5, .18, .2, .3), np.concatenate([np.zeros(int(.4 * RATE)), noise(.08, .35, .1)])),
    "Slip": lambda: glide(.42, .3, 1900, 420),
    "Splat": lambda: mix(noise(.22, .8, .05), noise(.09, .5, .5), notes(.16, .4, sine, 95)),
    "Dizzy": lambda: notes(.09, .22, sine, 1568, 2093, 1760, 2349, 1976, 2637),
    "GateOpen": lambda: rattle(1.3, 16, .3),
    "GateClose": lambda: mix(rattle(1.3, 16, .3), np.concatenate([np.zeros(int(1.25 * RATE)), noise(.2, .7, .06)])),
}


def main():
    names = sys.argv[1:] or [n for n in SOUNDS if not any(re.fullmatch(rf"{n}(_\w+)?", f.stem) for f in OUT.glob("*") if f.suffix != ".meta")]
    OUT.mkdir(parents=True, exist_ok=True)
    for name in names:
        data = (np.clip(SOUNDS[name](), -1, 1) * 32767).astype("<i2")
        with wave.open(str(OUT / f"{name}.wav"), "wb") as f:
            f.setnchannels(1), f.setsampwidth(2), f.setframerate(RATE)
            f.writeframes(data.tobytes())
        meta = OUT / f"{name}.wav.meta"
        if not meta.exists():
            meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n", encoding="utf-8", newline="\n")
    print("OK:", ", ".join(names) or "всё на месте")


if __name__ == "__main__":
    main()
