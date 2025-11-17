# Справочник команд

| Команда | Python | C# | Описание |
|---------|--------|----|----------|
| init | `docxvcs init` | `dotnet run --project src/DocxVcs.Cli -- init` | Создаёт каталог `.docxvcs/` |
| add | `docxvcs add file.docx` | `dotnet run ... -- add file.docx` | Копирует файл в staging |
| commit | `docxvcs commit -m "msg"` | `dotnet run ... -- commit "msg"` | Фиксирует изменения |
| status | `docxvcs status` | `dotnet run ... -- status` | Показывает staged/unstaged файлы |
| log | `docxvcs log` | `dotnet run ... -- log` | История коммитов |
| diff | `docxvcs diff file.docx` | `dotnet run ... -- diff file.docx` | Параграфный diff |

## Общие опции
- `--repo <путь>` (Python) / `--repo <путь>` (C#) — указать другой рабочий каталог.
- `--author` (Python) / `--author` (C#) — переопределить имя автора при коммите.

## Формат вывода diff
- `+` — добавленные параграфы.
- `-` — удалённые параграфы.
- ` ` (пробел) — неизменённые строки.

## Типичные ошибки
- «repo not found» — запустите `init`.
- «file missing» — убедитесь, что путь к docx верный.
- «nothing to commit» — сначала выполните `add`.
