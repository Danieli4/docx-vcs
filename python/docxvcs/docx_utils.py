"""Helpers for loading DOCX documents."""

from __future__ import annotations

from pathlib import Path
from typing import Iterable

from docx import Document


def extract_paragraphs(docx_path: Path | str | Iterable[bytes]) -> list[str]:
    """Возвращает нормализованный список параграфов."""

    document = Document(docx_path)
    paragraphs: list[str] = []
    for paragraph in document.paragraphs:
        text = paragraph.text.strip()
        if text:
            paragraphs.append(text.replace("\r\n", "\n"))
    return paragraphs
