# Пример: одиночная работа над документом

1. Скопируйте сюда любой `.docx`.
2. Выполните команды:
   ```bash
   docxvcs init
   docxvcs add report.docx
   docxvcs commit -m "Initial"
   ```
3. После правок выполните `docxvcs diff report.docx`, чтобы увидеть изменения.
