# Формат хранилища `.docxvcs`

```
.docxvcs/
├── HEAD                # ссылка вида refs/heads/main
├── refs/
│   └── heads/
│       └── main        # идентификатор последнего коммита
├── objects/
│   └── <hash>.blob     # бинарное содержимое docx
├── commits.json        # массив коммитов
├── index.json          # staged файлы
└── staging/            # временные копии
```

## commit entry
```json
{
  "id": "20240530-abcdef",
  "message": "Initial",
  "author": "User",
  "timestamp": "2024-05-30T10:00:00Z",
  "parent": null,
  "files": {
    "contract.docx": {
      "blob": "a1b2c3",
      "size": 12345
    }
  }
}
```

## index entry
```json
{
  "files": {
    "contract.docx": {
      "source": "contract.docx",
      "staged_at": "2024-05-30T11:00:00Z"
    }
  }
}
```
