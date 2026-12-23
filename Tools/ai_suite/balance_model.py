#!/usr/bin/env python3
"""Прикидка: за сколько смен и часов копится цель (Design/Economy/economy.md).

Заработок и штрафы за смену измерены прогоном бота с исправленным штрафом за приёмку, остальное — предложения,
прибавка от апгрейдов — оценка на глаз (Design/Economy/upgrades.md).
Меняешь число здесь — сразу видно, как едет длина игры.
"""
GOAL = 150_000
FINES = 550                     # штрафы за смену, в среднем
PAY_STEP, PAY_CAP = 0.035, 3.2  # план: +3.5% к выплатам за день, потолок x3.2 (в коде пока 2% и x2.2)
SANEK_FROM = 12                 # с какого дня можно торговать с Саньком
# Премии за сюжет: вехи по накопленному и события по дням
MILESTONES = {10_000: 1000, 25_000: 2000, 50_000: 3000, 75_000: 4000}
EVENTS = {8: 500, 14: 700, 18: 1000, 25: 1000, 30: 1500, 40: 1500, 50: 2000}

# Апгрейды: (название, цена, прибавка к выплатам, меньше штрафов ₽ за смену)
UPGRADES = [
    ("Навык 1", 1_500, 0.01, 10), ("ДАТАЛОХ", 1_500, 0.005, 5), ("Ремонт", 2_000, 0.0, 20),
    ("BEBRA", 3_500, 0.01, 5), ("Навык 2", 4_000, 0.015, 15), ("Стеллаж Г", 5_000, 0.03, 20),
    ("МЕРТВЕХ", 6_500, 0.01, 20), ("Окно 3", 9_000, 0.05, 0), ("Навык 3", 9_000, 0.02, 20),
    ("ХАНА-ВЕЛЛ", 11_000, 0.015, 15), ("Склад", 14_000, 0.03, 20), ("Второй зал", 18_000, 0.02, 0),
    ("MONDEO", 25_000, 0.02, -40),
]


def gross(day):
    """База без разряда: к 13-му дню смена короче, выдать успеваешь меньше."""
    return 1250 if day <= 10 else 1000


def shift_seconds(day):
    return max(120, 180 - (day - 1) * 5)


def play(skill, sanek, pause, upgrades=0, events=1.0):
    """upgrades — сколько первых апгрейдов из списка игрок покупает по пути."""
    money, day, seconds, left = 0.0, 0, 0.0, dict(MILESTONES)
    shop, bonus, spared = list(UPGRADES[:upgrades]), 1.0, 0
    while money < GOAL and day < 1000:
        day += 1
        pay = min(PAY_CAP, 1 + PAY_STEP * (day - 1))
        money += gross(day) * skill * pay * bonus - (FINES - spared)
        if day >= SANEK_FROM:
            money += sanek
        money += EVENTS.get(day, 0) * events
        for level in [m for m in left if money >= m]:
            money += left.pop(level)
        # Держит запас, чтобы штрафы не загнали в долг
        while shop and money >= shop[0][1] + 500:
            _, price, gain, less = shop.pop(0)
            money, bonus, spared = money - price, bonus + gain, spared + less
        seconds += shift_seconds(day) + pause
    return day, seconds / 3600


if __name__ == "__main__":
    print(f"Все апгрейды вместе: {sum(u[1] for u in UPGRADES)} ₽, "
          f"выплаты +{sum(u[2] for u in UPGRADES):.0%}, штрафы -{sum(u[3] for u in UPGRADES)} ₽")
    for name, *args in (
        ("почти спидран, без апгрейдов", 1.0, 300, 35, 0),
        ("почти спидран, 6 дешёвых апгрейдов", 1.0, 300, 35, 6),
        ("обычный игрок, 8 апгрейдов", 0.8, 150, 75, 8),
        ("обычный, честный, без Санька, 8 апгрейдов", 0.8, 0, 75, 8),
        ("обычный, скупил всё до MONDEO", 0.8, 150, 75, 13),
        ("новичок, 6 апгрейдов", 0.65, 100, 100, 6),
    ):
        days, hours = play(*args)
        print(f"{name}: {days} смен, {hours:.1f} ч")
