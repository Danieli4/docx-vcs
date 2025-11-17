"""Integration tests for DocxRepository."""

from __future__ import annotations

from pathlib import Path

from docx import Document

from docxvcs.repository import DocxRepository


def _build_docx(path: Path, paragraphs: list[str]) -> None:
    doc = Document()
    for paragraph in paragraphs:
        doc.add_paragraph(paragraph)
    doc.save(path)


def test_init_add_commit(tmp_path: Path) -> None:
    repo = DocxRepository(tmp_path)
    repo.init()
    file_path = tmp_path / "draft.docx"
    _build_docx(file_path, ["hello", "world"])

    repo.add("draft.docx")
    commit = repo.commit("Initial")

    assert commit.identifier
    assert commit.files["draft.docx"]["size"] > 0


def test_diff_reports_changes(tmp_path: Path) -> None:
    repo = DocxRepository(tmp_path)
    repo.init()
    file_path = tmp_path / "note.docx"
    _build_docx(file_path, ["version one"])
    repo.add("note.docx")
    repo.commit("v1")

    _build_docx(file_path, ["version one", "new paragraph"])

    diff_output = repo.diff("note.docx")
    assert "new paragraph" in diff_output
    assert diff_output.startswith("--- commit")
