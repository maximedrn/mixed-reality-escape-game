"""Read the validated stage parameters in Python and Blender workers."""

from json import loads
from os import environ
from pathlib import Path
from typing import Final

FINGERS: Final = "fingers"
REFERENCES: Final = "references"
PROFILE: Final = "MOTION_PROFILE"
CONTACTS: Final = "ik"


def settings() -> dict[str, dict[str, float]]:
    """Read the numeric settings passed by the motion CLI.

    :return: Model-validated parameters without Blender dependencies.
    :rtype: dict[str, dict[str, float]]
    """
    data: dict[str, dict[str, float]] = loads(environ[PROFILE])
    return {
        k: v
        for k, v in data.items()
        if k not in (REFERENCES, FINGERS, CONTACTS)
    }


def finger_angles() -> tuple[tuple[float, ...], ...]:
    """Read the five chains in the order used by the skinning weights.

    :return: Angles in degrees from the thumb to the little finger.
    :rtype: tuple[tuple[float, ...], ...]
    """
    values: dict[str, list[float]] = loads(environ[PROFILE])[FINGERS]
    return tuple(
        tuple(values[name])
        for name in ("thumb", "index", "middle", "ring", "pinky")
    )


def comparison(name: str) -> Path | None:
    """Locate optional historical data independently of the working directory.

    :param name: Reference dataset.
    :type name: str
    :return: The configured folder when one was requested.
    :rtype: Path | None
    """
    value: str | None = loads(environ[PROFILE])[REFERENCES].get(name)
    return Path(value) if value else None
