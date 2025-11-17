"""Core storage management for docxvcs."""

from __future__ import annotations

from dataclasses import dataclass
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import shutil
import uuid

from .docx_utils import extract_paragraphs
from .diffing import build_diff


@dataclass
class CommitRecord:
    """Representation of a stored commit."""

    identifier: str
    message: str
    author: str
    timestamp: str
    parent: str | None
    files: dict


class RepositoryNotFoundError(RuntimeError):
    """Raised when `.docxvcs` directory is missing."""


class DocxRepository:
    """High level API for working with the `.docxvcs` structure."""

    repo_dirname = ".docxvcs"

    def __init__(self, root: Path | str | None = None) -> None:
        self.root = Path(root or Path.cwd()).resolve()
        self.repo_dir = self.root / self.repo_dirname
        self.objects_dir = self.repo_dir / "objects"
        self.refs_dir = self.repo_dir / "refs" / "heads"
        self.staging_dir = self.repo_dir / "staging"
        self.index_file = self.repo_dir / "index.json"
        self.commits_file = self.repo_dir / "commits.json"
        self.head_file = self.repo_dir / "HEAD"

    # ------------------------------------------------------------------
    # helpers
    # ------------------------------------------------------------------
    def _ensure_repo_exists(self) -> None:
        if not self.repo_dir.exists():
            raise RepositoryNotFoundError(
                f"Не найден каталог {self.repo_dirname}. Выполните `docxvcs init`."
            )

    def _load_json(self, path: Path, default):  # type: ignore[override]
        if not path.exists():
            return default
        with path.open("r", encoding="utf-8") as handle:
            return json.load(handle)

    def _save_json(self, path: Path, data) -> None:  # type: ignore[override]
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open("w", encoding="utf-8") as handle:
            json.dump(data, handle, indent=2, ensure_ascii=False)

    def _current_branch_ref(self) -> Path:
        self._ensure_repo_exists()
        if not self.head_file.exists():
            return self.refs_dir / "main"
        with self.head_file.open("r", encoding="utf-8") as handle:
            rel = handle.read().strip() or "refs/heads/main"
        return self.repo_dir / rel

    def _read_head_commit_id(self) -> str | None:
        ref = self._current_branch_ref()
        if not ref.exists():
            return None
        with ref.open("r", encoding="utf-8") as handle:
            value = handle.read().strip()
        return value or None

    def _write_head_commit_id(self, commit_id: str) -> None:
        ref = self._current_branch_ref()
        ref.parent.mkdir(parents=True, exist_ok=True)
        with ref.open("w", encoding="utf-8") as handle:
            handle.write(commit_id)

    def _generate_commit_id(self) -> str:
        now = dt.datetime.utcnow().strftime("%Y%m%d%H%M%S")
        suffix = uuid.uuid4().hex[:6]
        return f"{now}-{suffix}"

    def _hash_content(self, content: bytes) -> str:
        return hashlib.sha256(content).hexdigest()[:16]

    def _load_commits(self) -> list[dict]:
        return self._load_json(self.commits_file, [])

    def _save_commits(self, commits: list[dict]) -> None:
        self._save_json(self.commits_file, commits)

    def _load_index(self) -> dict:
        return self._load_json(self.index_file, {"files": {}})

    def _save_index(self, index: dict) -> None:
        self._save_json(self.index_file, index)

    def _get_commit(self, commit_id: str | None) -> CommitRecord | None:
        if not commit_id:
            return None
        for record in self._load_commits():
            if record["id"] == commit_id:
                return CommitRecord(
                    identifier=record["id"],
                    message=record["message"],
                    author=record["author"],
                    timestamp=record["timestamp"],
                    parent=record.get("parent"),
                    files=record.get("files", {}),
                )
        return None

    # ------------------------------------------------------------------
    # public operations
    # ------------------------------------------------------------------
    def init(self) -> None:
        """Создаёт структуру `.docxvcs`. Safe для повторного запуска."""

        self.repo_dir.mkdir(parents=True, exist_ok=True)
        self.objects_dir.mkdir(parents=True, exist_ok=True)
        self.refs_dir.mkdir(parents=True, exist_ok=True)
        self.staging_dir.mkdir(parents=True, exist_ok=True)
        if not self.head_file.exists():
            with self.head_file.open("w", encoding="utf-8") as handle:
                handle.write("refs/heads/main")
        self._save_index({"files": {}})
        self._save_commits(self._load_commits())

    def add(self, file_path: str | os.PathLike[str]) -> Path:
        """Ставит файл в staging area."""

        self._ensure_repo_exists()
        full_path = (self.root / Path(file_path)).resolve()
        if not full_path.exists():
            raise FileNotFoundError(f"Файл {file_path} не найден")
        if full_path.suffix.lower() != ".docx":
            raise ValueError("Поддерживаются только файлы .docx")

        rel_path = os.path.relpath(full_path, self.root)
        staged_target = self.staging_dir / rel_path
        staged_target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(full_path, staged_target)

        index = self._load_index()
        index.setdefault("files", {})[rel_path] = {
            "source": rel_path,
            "staged_at": dt.datetime.utcnow().isoformat(),
        }
        self._save_index(index)
        return staged_target

    def commit(self, message: str, author: str | None = None) -> CommitRecord:
        """Создаёт новый коммит из staged файлов."""

        self._ensure_repo_exists()
        index = self._load_index()
        staged_files = index.get("files", {})
        if not staged_files:
            raise RuntimeError("Нет файлов в staging area")

        commits = self._load_commits()
        parent_id = self._read_head_commit_id()
        parent_record = self._get_commit(parent_id)
        files_snapshot = dict(parent_record.files if parent_record else {})

        new_files = {}
        for rel_path in staged_files:
            staged_file = self.staging_dir / rel_path
            with staged_file.open("rb") as handle:
                content = handle.read()
            blob_id = self._hash_content(content)
            blob_path = self.objects_dir / f"{blob_id}.blob"
            blob_path.parent.mkdir(parents=True, exist_ok=True)
            with blob_path.open("wb") as blob_handle:
                blob_handle.write(content)
            new_files[rel_path] = {
                "blob": blob_id,
                "size": len(content),
            }
            files_snapshot[rel_path] = new_files[rel_path]
            staged_file.unlink(missing_ok=True)

        index["files"] = {}
        self._save_index(index)

        commit_id = self._generate_commit_id()
        record = {
            "id": commit_id,
            "message": message,
            "author": author or os.environ.get("DOCXVCS_AUTHOR", "Anon"),
            "timestamp": dt.datetime.utcnow().isoformat(),
            "parent": parent_id,
            "files": files_snapshot,
        }
        commits.append(record)
        self._save_commits(commits)
        self._write_head_commit_id(commit_id)

        return CommitRecord(
            identifier=record["id"],
            message=record["message"],
            author=record["author"],
            timestamp=record["timestamp"],
            parent=record["parent"],
            files=record["files"],
        )

    def log(self) -> list[CommitRecord]:
        """Возвращает список коммитов от нового к старому."""

        commits = [
            CommitRecord(
                identifier=item["id"],
                message=item["message"],
                author=item["author"],
                timestamp=item["timestamp"],
                parent=item.get("parent"),
                files=item.get("files", {}),
            )
            for item in reversed(self._load_commits())
        ]
        return commits

    def status(self) -> dict:
        """Возвращает информацию об индексированных файлах и изменениях."""

        self._ensure_repo_exists()
        index = self._load_index()
        staged = sorted(index.get("files", {}).keys())
        parent_record = self._get_commit(self._read_head_commit_id())
        tracked = parent_record.files if parent_record else {}
        changed: list[str] = []
        for rel_path, meta in tracked.items():
            work_file = self.root / rel_path
            blob_path = self.objects_dir / f"{meta['blob']}.blob"
            if not work_file.exists():
                changed.append(rel_path)
                continue
            with work_file.open("rb") as handle:
                work_content = handle.read()
            with blob_path.open("rb") as handle:
                blob_content = handle.read()
            if hashlib.sha256(work_content).digest() != hashlib.sha256(blob_content).digest():
                changed.append(rel_path)
        return {"staged": staged, "changed": changed}

    def diff(self, file_path: str | os.PathLike[str]) -> str:
        """Строит diff между рабочим файлом и последним коммитом."""

        self._ensure_repo_exists()
        rel_path = os.path.relpath(self.root / file_path, self.root)
        parent_record = self._get_commit(self._read_head_commit_id())
        if not parent_record or rel_path not in parent_record.files:
            raise RuntimeError("Файл ещё не закоммичен — нечего сравнивать")

        blob_id = parent_record.files[rel_path]["blob"]
        blob_path = self.objects_dir / f"{blob_id}.blob"
        current_path = (self.root / rel_path).resolve()

        if not current_path.exists():
            raise FileNotFoundError(f"Файл {file_path} отсутствует в рабочем каталоге")

        base_lines = extract_paragraphs(blob_path)
        current_lines = extract_paragraphs(current_path)
        return "\n".join(
            build_diff(
                base_lines,
                current_lines,
                from_label=f"commit:{blob_id}",
                to_label="working-copy",
            )
        )
