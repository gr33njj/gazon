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
                                            -- 'babka_*' | 'shopaholic_*' | 'baddie_*' | 'relative_*' | 'slip' (см. Customer.cs) |
                                            -- 'app' — пишет приложение, 'hero_<ключ персонажа>' — мысли героя (GameManager.UpdateChatter)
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

CREATE TABLE phone_apps (                   -- что листают в телефоне ради дофамина
  uuid             TEXT PRIMARY KEY REFERENCES entities(uuid),
  key              TEXT NOT NULL UNIQUE,
  dopamine_chance  REAL NOT NULL,            -- за один свайп или отклик
  dopamine_seconds INTEGER NOT NULL
);

CREATE TABLE vacancies (                    -- haha.ru: на первый отклик отвечают rejection, дальше — случайным из rejections
  uuid      TEXT PRIMARY KEY REFERENCES entities(uuid),
  emoji     TEXT NOT NULL,
  title     TEXT NOT NULL,
  company   TEXT NOT NULL,
  salary    TEXT NOT NULL,
  rejection TEXT NOT NULL
);

CREATE TABLE rejections (
  uuid TEXT PRIMARY KEY REFERENCES entities(uuid),
  text TEXT NOT NULL
);

CREATE TABLE personal_feed (                -- личный телефон в туалете: у каждого персонажа своё
  uuid          TEXT PRIMARY KEY REFERENCES entities(uuid),
  character_key TEXT NOT NULL,               -- characters.key
  app           TEXT NOT NULL,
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

CREATE TABLE characters (                   -- за кого играем; числа — навыки, база для сравнения в комментариях
  uuid               TEXT PRIMARY KEY REFERENCES entities(uuid),
  key                TEXT NOT NULL UNIQUE,
  name               TEXT NOT NULL,          -- с эмодзи, это иконка на экране выбора
  title              TEXT NOT NULL,
  story              TEXT NOT NULL,
  skill              TEXT NOT NULL,          -- сильный навык словами
  plus               TEXT NOT NULL,
  minus              TEXT NOT NULL,
  quote              TEXT NOT NULL,
  goal               TEXT NOT NULL,          -- на что копит (кнопка дома)
  ending             TEXT NOT NULL,          -- текст концовки
  lift_presses       INTEGER NOT NULL DEFAULT 10,
  heavy_speed        REAL NOT NULL DEFAULT 0.75,
  dock_seconds       REAL NOT NULL DEFAULT 60,
  smile_seconds      REAL NOT NULL DEFAULT 10,
  counter_patience   REAL NOT NULL DEFAULT 1,    -- множитель, пока стоит у стойки
  eye_options        INTEGER NOT NULL DEFAULT 3, -- вариантов в «Глазе Бога»
  unpacks            INTEGER NOT NULL DEFAULT 0, -- 1 = крадёт чехол, а коробку оставляет
  steal_risk         REAL NOT NULL DEFAULT 1,
  deposit_share      REAL NOT NULL DEFAULT 0,    -- доля заработка смены, уходящая в казино
  cameras_crossed    INTEGER NOT NULL DEFAULT 0, -- лишних ночных камер зачёркнуто
  night_reward       INTEGER NOT NULL DEFAULT 50,
  courier_chance     REAL NOT NULL DEFAULT 0.55,
  mistake_multiplier REAL NOT NULL DEFAULT 1     -- цена ошибок в QTE и мини-играх
);

CREATE TABLE scanners (                     -- покупаются по очереди, порядок строк = уровень
  uuid                TEXT PRIMARY KEY REFERENCES entities(uuid),
  key                 TEXT NOT NULL UNIQUE,
  name                TEXT NOT NULL,
  description         TEXT NOT NULL,
  sound               TEXT NOT NULL,         -- что говорит после возврата, '' = молчит
  price               INTEGER NOT NULL,
  return_seconds      REAL NOT NULL,
  qte_seconds         REAL NOT NULL,
  patience_multiplier REAL NOT NULL DEFAULT 1,
  forgives_dent       INTEGER NOT NULL DEFAULT 0, -- 1 = первая помятая за смену без штрафа
  beam                INTEGER NOT NULL DEFAULT 0  -- 1 = стреляет лучом (MondeoScanner)
);

CREATE TABLE premises (                     -- ремонт и расширение ПВЗ, по очереди, порядок строк = ступень (RoomLayout)
  uuid                TEXT PRIMARY KEY REFERENCES entities(uuid),
  key                 TEXT NOT NULL UNIQUE,
  name                TEXT NOT NULL,
  description         TEXT NOT NULL,
  morning             TEXT NOT NULL,         -- что видно утром после ремонта
  price               INTEGER NOT NULL,
  puddles             INTEGER NOT NULL,      -- сколько луж за визит оставляет грязнулька
  patience_multiplier REAL NOT NULL DEFAULT 1,
  pay_multiplier      REAL NOT NULL DEFAULT 1, -- к сдельной оплате: точка повышенного класса
  cells               INTEGER NOT NULL,      -- для карточки в телефоне, сами ячейки ставит SceneBuilder
  windows             INTEGER NOT NULL
);

CREATE TABLE events (                       -- события смены: карточка с выбором, порядок строк = очередь показа
  uuid                TEXT PRIMARY KEY REFERENCES entities(uuid),
  key                 TEXT NOT NULL UNIQUE,  -- особые правила по ключу: ShiftEvents.cs
  kind                TEXT NOT NULL CHECK (kind IN ('day','random','night','raid','act','task','note')),
  day                 INTEGER NOT NULL DEFAULT 0, -- для 'day': с какого дня (опоздавшие показываются по одному в смену)
  from_money          INTEGER NOT NULL DEFAULT 0, -- для 'act': с каких денег на счету
  title               TEXT NOT NULL,
  text                TEXT NOT NULL,
  speed_multiplier    REAL NOT NULL DEFAULT 1,
  patience_multiplier REAL NOT NULL DEFAULT 1,
  spawn_multiplier    REAL NOT NULL DEFAULT 1, -- к паузе между клиентами: меньше 1 — идут чаще
  pay_multiplier      REAL NOT NULL DEFAULT 1,
  fine_multiplier     REAL NOT NULL DEFAULT 1, -- 0 — штрафы уходят другим
  boxes_multiplier    REAL NOT NULL DEFAULT 1, -- к партии в газели
  goal                INTEGER NOT NULL DEFAULT 0, -- для 'task': сколько раз; 0 — просто не нарушить до конца смены
  reward              INTEGER NOT NULL DEFAULT 0  -- для 'task': премия, умножается на разряд
);

CREATE TABLE event_options (                -- кнопки карточки
  uuid      TEXT PRIMARY KEY REFERENCES entities(uuid),
  event_key TEXT NOT NULL REFERENCES events(key),
  key       TEXT NOT NULL,                   -- пишется в сохранение: 'dimon=give'
  label     TEXT NOT NULL,
  result    TEXT NOT NULL,                   -- тост после выбора
  money     INTEGER NOT NULL DEFAULT 0,
  rating    REAL NOT NULL DEFAULT 0,
  cases     INTEGER NOT NULL DEFAULT 0,
  heat      INTEGER NOT NULL DEFAULT 0,      -- палево, %
  seconds   INTEGER NOT NULL DEFAULT 0,      -- к длине смены
  UNIQUE (event_key, key)
);

CREATE TABLE banter (                       -- перепалки напарников: реплики диалога идут подряд, порядок строк = порядок слов
  uuid    TEXT PRIMARY KEY REFERENCES entities(uuid),
  dialog  TEXT NOT NULL,
  speaker TEXT NOT NULL,                     -- characters.key; говорящие в диалоге = кто должен быть рядом
  text    TEXT NOT NULL
);

CREATE TABLE garage_deals (                 -- гараж Санька: одна сделка за вечер, эффект по ключу в Garage.cs
  uuid        TEXT PRIMARY KEY REFERENCES entities(uuid),
  key         TEXT NOT NULL UNIQUE,
  name        TEXT NOT NULL,
  description TEXT NOT NULL,
  price       INTEGER NOT NULL
);

CREATE TABLE translations (                 -- перевод любого текста игры: и контента из таблиц выше, и строк из C#
  uuid  TEXT PRIMARY KEY REFERENCES entities(uuid),
  ru    TEXT NOT NULL UNIQUE,               -- оригинал, он же ключ (Loc.T)
  en    TEXT NOT NULL
);
