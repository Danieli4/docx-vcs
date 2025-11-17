# Быстрый старт

## Требования
- Windows/macOS/Linux
- Python 3.11+
- .NET 8 SDK

## 1. Создание тестового каталога
```bash
mkdir demo-docx
cd demo-docx
```

## 2. Установка Python-версии
```bash
cd python
python -m venv .venv
source .venv/bin/activate
pip install -e .
```

## 3. Первый репозиторий
```bash
mkdir project
cd project
cp ../samples/hello.docx .
docxvcs init
docxvcs add hello.docx
docxvcs commit -m "Initial"
docxvcs log
docxvcs diff hello.docx
```

## 4. Попробуйте C#-версию
```bash
cd ../../csharp
dotnet run --project src/DocxVcs.Cli -- status
```
CLI увидит те же коммиты, потому что формат хранилища совместимый.

## 5. Очистка окружения
Деактивируйте виртуальное окружение `deactivate` и удалите временные каталоги при необходимости.
