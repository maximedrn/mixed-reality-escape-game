"""Skeletal topology and local animation in glTF coordinates."""

from typing import ClassVar

from numpy import float64
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict


class Skeleton(BaseModel):
    """Represent parent-first joints and their local rest transforms."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    names: tuple[str, ...]
    parents: tuple[int, ...]
    offsets: NDArray[float64]
    rotations: NDArray[float64]


class Animation(BaseModel):
    """Carry local rotations and absolute root translations at uniform FPS."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    skeleton: Skeleton
    rotations: NDArray[float64]
    root_positions: NDArray[float64]
    fps: int
