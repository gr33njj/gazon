-- project.sqlite schema — "GAZON" (см. Docs/GDD.md для контекста механик)
-- Источник истины по игровым сущностям контента. Любой новый ряд контента (реплика,
-- архетип клиента, апгрейд, штраф, мем) заводится здесь ДО того, как на него ссылается C#/ScriptableObject.
-- См. AI/Rules.md пункт 2 ("SQLite прежде всего").

PRAGMA foreign_keys = ON;

-- Общий реестр сущностей — для reserve_entity_id() из будущего Project MCP (AI/MCP.md).
-- uuid — то, на что ссылается код/ScriptableObject; kind — имя таблицы ниже.
CREATE TABLE entities (
  uuid        TEXT PRIMARY KEY,
  kind        TEXT NOT NULL,
  created_at  TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE customer_archetypes (
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  name          TEXT NOT NULL UNIQUE,       -- 'normal' | 'babka' | 'shopaholic' | ...
  spawn_weight  REAL NOT NULL,              -- относительный вес при спавне
  base_patience REAL NOT NULL,
  notes         TEXT
);

CREATE TABLE dialogue_lines (
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  category      TEXT NOT NULL,              -- 'spawn' | 'nocode' | 'angry' | 'fitting' | 'fitting_return' | 'happy' |
                                            -- 'babka_*' | 'shopaholic_*' (см. Customer.cs)
  archetype     TEXT REFERENCES customer_archetypes(name),  -- NULL = общая реплика
  text          TEXT NOT NULL
);

CREATE TABLE shop_upgrades (
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  key           TEXT NOT NULL UNIQUE,       -- 'mat' | 'mic' | 'troika' | ...
  name          TEXT NOT NULL,
  description   TEXT NOT NULL,
  price         INTEGER NOT NULL,
  effect_notes  TEXT
);

CREATE TABLE fines (
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  reason        TEXT NOT NULL,
  amount        INTEGER NOT NULL,
  is_absurd     INTEGER NOT NULL DEFAULT 1  -- 0 = штраф за реальную ошибку игрока (напр. помятая коробка)
);

CREATE TABLE memes (
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  emoji         TEXT NOT NULL,
  text          TEXT NOT NULL
);

CREATE TABLE babka_items (
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  name          TEXT NOT NULL,
  hint          TEXT NOT NULL               -- реплика-подсказка в мини-игре «Крокодил»
);

CREATE TABLE ranks (
  uuid            TEXT PRIMARY KEY REFERENCES entities(uuid),
  title           TEXT NOT NULL,
  min_day_earned  INTEGER NOT NULL,         -- нижняя граница dayEarned для этого звания
  is_purple_variant INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE camera_frames (
  uuid        TEXT PRIMARY KEY REFERENCES entities(uuid),
  time        TEXT NOT NULL,                -- время на записи, 'ЧЧ:ММ'
  text        TEXT NOT NULL,
  is_correct  INTEGER NOT NULL DEFAULT 0    -- 1 = улика; на экране всегда 1 улика + 3 пустых кадра
);

CREATE TABLE consumables (                  -- вкладка «Хавчик» в телефоне, действует сразу после покупки
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  key           TEXT NOT NULL UNIQUE,       -- 'chacha' | 'vape' (эффект по ключу — PlayerBuffs.Consume)
  name          TEXT NOT NULL,
  description   TEXT NOT NULL,
  price         INTEGER NOT NULL,
  seconds       REAL NOT NULL
);

CREATE TABLE home_activities (              -- чем заняться после смены; эффект — на весь следующий день
  uuid                TEXT PRIMARY KEY REFERENCES entities(uuid),
  key                 TEXT NOT NULL UNIQUE,
  name                TEXT NOT NULL,
  description         TEXT NOT NULL,
  morning             TEXT NOT NULL,              -- тост утром, '' = молчим
  speed_multiplier    REAL NOT NULL DEFAULT 1,
  patience_multiplier REAL NOT NULL DEFAULT 1,    -- скорость, с которой тает терпение клиентов
  dopamine_seconds    REAL NOT NULL DEFAULT 0,
  shift_delta_seconds REAL NOT NULL DEFAULT 0
);

CREATE TABLE translations (                 -- перевод любого текста игры: и контента из таблиц выше, и строк из C#
  uuid  TEXT PRIMARY KEY REFERENCES entities(uuid),
  ru    TEXT NOT NULL UNIQUE,               -- оригинал, он же ключ (Loc.T)
  en    TEXT NOT NULL
);
