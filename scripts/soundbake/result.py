"""A value or the reason there is none, so expected failures are reported instead of raised."""

from dataclasses import dataclass
from typing import Any


@dataclass(frozen=True)
class Result:
    value: Any = None
    error: str = ""

    @property
    def failed(self):
        return self.error != ""


def ok(value=None):
    return Result(value=value)


def fail(error):
    return Result(error=error)
