"""Command line interface for docxvcs."""

from __future__ import annotations

from pathlib import Path
from typing import Optional

import typer

from .repository import DocxRepository, RepositoryNotFoundError

app = typer.Typer(help="Система контроля версий для DOCX")


def _repo_option(path: Optional[str]) -> DocxRepository:
    root = Path(path) if path else Path.cwd()
    return DocxRepository(root)


@app.command()
def init(repo: Optional[str] = typer.Option(None, help="Каталог репозитория")) -> None:
    """Создаёт структуру .docxvcs."""

    repository = _repo_option(repo)
    repository.init()
    typer.echo(f"Репозиторий инициализирован в {repository.repo_dir}")


@app.command()
def add(
    file: str = typer.Argument(..., help="Путь к DOCX"),
    repo: Optional[str] = typer.Option(None, help="Каталог репозитория"),
) -> None:
    """Добавляет файл в staging."""

    repository = _repo_option(repo)
    staged_path = repository.add(file)
    typer.echo(f"Файл подготовлен: {staged_path}")


@app.command()
def commit(
    message: str = typer.Option(..., "-m", help="Сообщение"),
    repo: Optional[str] = typer.Option(None, help="Каталог"),
    author: Optional[str] = typer.Option(None, help="Автор"),
) -> None:
    """Создаёт коммит из staged файлов."""

    repository = _repo_option(repo)
    record = repository.commit(message=message, author=author)
    typer.echo(f"Создан коммит {record.identifier}")


@app.command()
def log(repo: Optional[str] = typer.Option(None, help="Каталог")) -> None:
    """Показывает журнал коммитов."""

    repository = _repo_option(repo)
    try:
        commits = repository.log()
    except RepositoryNotFoundError as exc:
        raise typer.Exit(code=1) from exc
    if not commits:
        typer.echo("Пока нет коммитов")
        raise typer.Exit()
    for commit in commits:
        typer.echo(f"commit {commit.identifier}")
        typer.echo(f"Author: {commit.author}")
        typer.echo(f"Date:   {commit.timestamp}")
        typer.echo(f"    {commit.message}\n")


@app.command()
def status(repo: Optional[str] = typer.Option(None, help="Каталог")) -> None:
    """Показывает статус файлов."""

    repository = _repo_option(repo)
    info = repository.status()
    typer.echo("Staged files:")
    if info["staged"]:
        for item in info["staged"]:
            typer.echo(f"  ✔ {item}")
    else:
        typer.echo("  (пусто)")
    typer.echo("Changed since last commit:")
    if info["changed"]:
        for item in info["changed"]:
            typer.echo(f"  ✏️  {item}")
    else:
        typer.echo("  (нет изменений)")


@app.command()
def diff(
    file: str = typer.Argument(..., help="Файл для сравнения"),
    repo: Optional[str] = typer.Option(None, help="Каталог"),
) -> None:
    """Показывает diff между рабочей версией и последним коммитом."""

    repository = _repo_option(repo)
    output = repository.diff(file)
    typer.echo(output if output else "Изменений не найдено")


if __name__ == "__main__":  # pragma: no cover
    app()
