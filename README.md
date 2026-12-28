# GAZON — GameProject

Симулятор работы в ПВЗ (пункт выдачи заказов), чёрная комедия, от первого лица.
Портируется из HTML/Three.js MVP (`../GAZON PVZ Simulator.dc.html`) в Unity 6, целевая платформа — PC/Steam.

## Как запустить
Открыть проект в Unity **6000.7.1f1** (6.7 LTS; для сборки в браузер нужен модуль Web Build Support), выбрать **Gazon → Пересобрать и сохранить сцену игры**, нажать **Play**.

## Что уже есть в этой папке
- `Assets/` — сама игра (см. `Assets/Scripts/README.md`), сцену целиком строит `Assets/Editor/SceneBuilder.cs`.
- `Tools/art/` — скрипты, которыми сделаны вывески, люди (`make_people.py`), стойка и газель (`make_props.py`) и иконки эмодзи.
- `Docs/GDD.md` — механики, извлечённые из MVP построчным разбором кода.
- `Docs/Architecture.md` — план AI-first экосистемы разработки (MCP-серверы, веб-панель) по фазам,
  с обоснованием порядка.
- `Docs/Decisions.md` — журнал решений.
- `Design/` — черновики по миру, экономике, клиентам (дополняет GDD, не дублирует).
- `AI/` — правила и контекст для Claude Code (или любого другого агента) в этом репозитории.
- `Database/schema.sql` + `Database/project.sqlite` — база игрового контента (архетипы клиентов,
  реплики, штрафы, мемы, апгрейды донат-магазина, товары бабушки, звания), пересобирается через
  `python3 Tools/ai_suite/init_db.py`.
  Новый текст в игре — перевод в `Tools/ai_suite/translations_en.py`, затем `init_db.py`, `export_content.py`
  и `check_translations.py`.
- `.claude/CLAUDE.md` — инструкции для Claude Code.
