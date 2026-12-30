#!/usr/bin/env python3
"""Экспортирует Database/project.sqlite в Assets/Resources/GameContent.json для Unity.

Unity (тем более WebGL-билд) не может читать sqlite напрямую без нативного плагина —
поэтому контент, зарегистрированный в БД (см. AI/Rules.md, "SQLite прежде всего"),
экспортируется снапшотом в JSON, который ContentDatabase.cs грузит через Resources.Load.

Запуск: python3 Tools/ai_suite/export_content.py
Перезапускать после любого изменения project.sqlite (напрямую или через init_db.py).
"""
import json
import sqlite3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DB = ROOT / "Database" / "project.sqlite"
OUT = ROOT / "Assets" / "Resources" / "GameContent.json"
OUT_EN = ROOT / "Assets" / "Resources" / "LocalizationEn.json"


def rows(con, sql):
    cur = con.execute(sql)
    cols = [d[0] for d in cur.description]
    return [dict(zip(cols, r)) for r in cur.fetchall()]


def camel(row, flags=()):
    """snake_case колонок -> camelCase полей C#; flags — колонки 0/1, которые в C# bool."""
    def name(column):
        head, *tail = column.split("_")
        return head + "".join(w.capitalize() for w in tail)
    return {name(k): bool(v) if k in flags else v for k, v in row.items() if k != "uuid"}


def main():
    con = sqlite3.connect(DB)
    data = {
        "customerArchetypes": [
            {"name": r["name"], "spawnWeight": r["spawn_weight"], "basePatience": r["base_patience"]}
            for r in rows(con, "SELECT name, spawn_weight, base_patience FROM customer_archetypes")
        ],
        "dialogueLines": [
            {"category": r["category"], "archetype": r["archetype"] or "", "text": r["text"]}
            for r in rows(con, "SELECT category, archetype, text FROM dialogue_lines")
        ],
        "shopUpgrades": [
            {"key": r["key"], "name": r["name"], "description": r["description"], "price": r["price"]}
            for r in rows(con, "SELECT key, name, description, price FROM shop_upgrades")
        ],
        "fines": [
            {"reason": r["reason"], "amount": r["amount"], "isAbsurd": bool(r["is_absurd"])}
            for r in rows(con, "SELECT reason, amount, is_absurd FROM fines")
        ],
        "memes": [
            {"emoji": r["emoji"], "text": r["text"]}
            for r in rows(con, "SELECT emoji, text FROM memes")
        ],
        "phoneApps": [camel(r) for r in rows(con, "SELECT * FROM phone_apps")],
        "personalFeed": [camel(r) for r in rows(con, "SELECT * FROM personal_feed")],
        "vacancies": [camel(r) for r in rows(con, "SELECT * FROM vacancies")],
        "rejections": [camel(r) for r in rows(con, "SELECT * FROM rejections")],
        "babkaItems": [
            {"name": r["name"], "hint": r["hint"]}
            for r in rows(con, "SELECT name, hint FROM babka_items")
        ],
        "ranks": [
            {"title": r["title"], "minDayEarned": r["min_day_earned"], "isPurpleVariant": bool(r["is_purple_variant"])}
            for r in rows(con, "SELECT title, min_day_earned, is_purple_variant FROM ranks")
        ],
        "cameraFrames": [
            {"time": r["time"], "text": r["text"], "isCorrect": bool(r["is_correct"])}
            for r in rows(con, "SELECT time, text, is_correct FROM camera_frames")
        ],
        "consumables": rows(con, "SELECT key, name, description, price, seconds FROM consumables"),
        "homeActivities": rows(con, """SELECT key, name, description, morning, speed_multiplier AS speedMultiplier,
            patience_multiplier AS patienceMultiplier, dopamine_seconds AS dopamineSeconds,
            shift_delta_seconds AS shiftDeltaSeconds FROM home_activities"""),
        "characters": [camel(r, ("unpacks",)) for r in rows(con, "SELECT * FROM characters")],
        "scanners": [camel(r, ("forgives_dent", "beam")) for r in rows(con, "SELECT * FROM scanners")],
        "premises": [camel(r, ()) for r in rows(con, "SELECT * FROM premises")],
        "banter": [camel(r) for r in rows(con, "SELECT * FROM banter")],
        "events": [camel(r) for r in rows(con, "SELECT * FROM events")],
        "eventOptions": [camel(r) for r in rows(con, "SELECT * FROM event_options")],
        "garageDeals": [camel(r) for r in rows(con, "SELECT * FROM garage_deals")],
    }
    english = {"entries": rows(con, "SELECT ru, en FROM translations")}
    con.close()

    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
    OUT_EN.write_text(json.dumps(english, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"OK: {OUT.relative_to(ROOT)}")
    for k, v in data.items():
        print(f"  {k}: {len(v)}")


if __name__ == "__main__":
    main()
