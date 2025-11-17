# docx-vcs

**docx-vcs** — это обучающий проект «системы контроля версий для DOCX-документов». Репозиторий содержит две полностью рабочие реализации CLI-инструмента: одну на Python и вторую на C#. Обе реализации поддерживают базовый жизненный цикл документа (инициализация репозитория, добавление файлов, коммит, просмотр истории и диффов), а также используют совместимый формат локального хранилища `.docxvcs/`.

## Возможности
- 💾 Хранение версий DOCX-файлов в локальном каталоге `.docxvcs/`.
- 🧾 Читаемый структурный журнал коммитов (сообщение, автор, время, родитель).
- 🧩 Диффы DOCX на уровне параграфов с подсветкой добавлений/удалений.
- 🌿 Простые ветки по умолчанию (`main`) с возможностью расширения.
- 🛠️ Детальная документация по архитектуре, проектным решениям и пользовательским сценариям.
- 🔀 Две независимые реализации (Python и C#), каждая со своими тестами и инструкциями по запуску.

## Структура репозитория
```
├── README.md
├── LICENSE
├── CHANGELOG.md
├── CONTRIBUTING.md
├── docs/
│   ├── architecture.md
│   ├── design-doc.md
│   ├── user-guide/
│   ├── dev-guide/
│   └── internals/
├── examples/
│   ├── single-document/
│   └── collaborative-editing/
├── python/            # Полноценная CLI-утилита на Python
│   ├── pyproject.toml
│   ├── docxvcs/
│   └── tests/
└── csharp/            # Реализация на .NET 8 (C#)
    ├── DocxVcs.sln
    ├── src/
    └── tests/
```

## Быстрый старт (Python)
1. Перейдите в каталог `python` и установите зависимости:
   ```bash
   cd python
   python -m venv .venv
   source .venv/bin/activate
   pip install -e .
   ```
2. Выполните базовый сценарий:
   ```bash
   docxvcs init
   docxvcs add docs/samples/report.docx
   docxvcs commit -m "Первый коммит"
   docxvcs log
   docxvcs diff docs/samples/report.docx
   ```
3. Тесты запускаются командой `pytest` внутри каталога `python`.

## Быстрый старт (C#)
1. Перейдите в каталог `csharp` и восстановите зависимости:
   ```bash
   cd csharp
   dotnet restore
   ```
2. Запустите CLI напрямую:
   ```bash
   dotnet run --project src/DocxVcs.Cli -- init
   dotnet run --project src/DocxVcs.Cli -- add docs/samples/report.docx
   dotnet run --project src/DocxVcs.Cli -- commit "Первый коммит"
   dotnet run --project src/DocxVcs.Cli -- log
   dotnet run --project src/DocxVcs.Cli -- diff docs/samples/report.docx
   ```
3. Автотесты запускаются командой `dotnet test` внутри каталога `csharp`.

## Документация
- **architecture.md** — обзор модулей и взаимодействий.
- **design-doc.md** — цели, предположения и roadmap.
- **user-guide/** — инструкции для пользователей (quick start, команды, workflows).
- **dev-guide/** — руководство для разработчиков (contributing, coding style, roadmap).
- **internals/** — детали формата хранилища и алгоритмов diff/merge.

## Лицензия
Проект распространяется по лицензии MIT (см. файл [LICENSE](LICENSE)).
