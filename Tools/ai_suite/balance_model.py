#!/usr/bin/env python3
"""Прикидка: за сколько смен и часов копится цель (Design/Economy/economy.md).

Заработок и штрафы за смену измерены прогоном бота с исправленным штрафом за приёмку, остальное — предложения.
Меняешь число здесь — сразу видно, как едет длина игры.
"""
GOAL = 100_000
FINES = 550                     # штрафы за смену, в среднем
PAY_STEP, PAY_CAP = 0.02, 2.2   # разряд: +2% к выплатам за день, потолок x2.2
SANEK_FROM = 12                 # с какого дня можно торговать с Саньком
# Премии за сюжет: вехи по накопленному и события по дням
MILESTONES = {10_000: 1000, 25_000: 2000, 50_000: 3000, 75_000: 4000}
EVENTS = {8: 500, 14: 700, 18: 1000, 25: 1000, 30: 1500, 40: 1500, 50: 2000}


def gross(day):
    """База без разряда: к 13-му дню смена короче, выдать успеваешь меньше."""
    return 1250 if day <= 10 else 1000


def shift_seconds(day):
    return max(120, 180 - (day - 1) * 5)


def play(skill, sanek, pause, events=1.0):
    money, day, seconds, left = 0.0, 0, 0.0, dict(MILESTONES)
    while money < GOAL and day < 1000:
        day += 1
        pay = min(PAY_CAP, 1 + PAY_STEP * (day - 1))
        money += gross(day) * skill * pay - FINES
        if day >= SANEK_FROM:
            money += sanek
        money += EVENTS.get(day, 0) * events
        for level in [m for m in left if money >= m]:
            money += left.pop(level)
        seconds += shift_seconds(day) + pause
    return day, seconds / 3600


if __name__ == "__main__":
    for name, *args in (
        ("почти спидран: всё чётко, торгует с Саньком", 1.0, 300, 35),
        ("обычный игрок", 0.8, 150, 75),
        ("честный обычный, без Санька", 0.8, 0, 75),
        ("новичок, читает всё", 0.65, 100, 100),
    ):
        days, hours = play(*args)
        print(f"{name}: {days} смен, {hours:.1f} ч")
