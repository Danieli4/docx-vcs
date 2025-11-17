"""Diff helpers for docxvcs."""

from __future__ import annotations

import difflib
from typing import Iterable


def build_diff(
    before: Iterable[str],
    after: Iterable[str],
    *,
    from_label: str = "before",
    to_label: str = "after",
) -> list[str]:
    """Возвращает unified diff как список строк."""

    return list(
        difflib.unified_diff(
            list(before),
            list(after),
            fromfile=from_label,
            tofile=to_label,
            lineterm="",
        )
    )
