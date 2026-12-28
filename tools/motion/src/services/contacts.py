"""Mirror the IK profile into the existing, hash-loaded settings resource."""

from json import dumps
from pathlib import Path
from re import findall, subn
from typing import Final

from src.config.settings import load_config, project_path
from src.models.ik import Contacts
from src.models.pipeline import Direction, Pipeline
from src.utils.constants import TEXT_ENCODING

DOCUMENT: Final = Path(
    "Assets/_Game/Modules/Persistence/Resources/Configuration/"
    "game-settings.jsonc"
)
BODY: Final = "reach"
CONTACT: Final = "contact"
TRIALS: Final = "trials"


def replace_number(
    document: str, section: str, name: str, value: float
) -> str:
    """Replace exactly one numeric entry inside the monster contact block.

    :param document: Complete JSONC text with comments.
    :type document: str
    :param section: Known contact group.
    :type section: str
    :param name: Validated model field name.
    :type name: str
    :param value: Finite positive quantity.
    :type value: float
    :return: Updated text with comments and unrelated entries preserved.
    :rtype: str
    :raises ValueError: If a target is missing or ambiguous.
    """
    first, *parts = name.split("_")
    key: str = first + "".join(part.title() for part in parts)
    marker: str = f'      "{section}": {{'
    if document.count(marker) != 1:
        raise ValueError(f"Expected one settings section {section}")
    before, _, tail = document.partition(marker)
    block, stop, after = tail.partition("\n      }")
    pattern: str = rf'(?m)^([ \t]*"{key}":[ \t]*)[-+0-9.eE]+'
    number: str = dumps(int(value) if value.is_integer() else value)
    matches: list[str] = findall(pattern, block)
    if len(matches) == 1 and stop:
        previous: str = block.split(matches[0], 1)[1].splitlines()[0]
        if float(previous.split(",")[0]) == value:
            return document
    updated, count = subn(pattern, rf"\g<1>{number}", block)
    if count != 1 or not stop:
        raise ValueError(f"Ambiguous or missing IK setting {key}")
    return before + marker + updated + stop + after


def sync_contacts(file: Path, plan: bool = False) -> None:
    """Publish only explicitly requested settings to Unity.

    :param file: Project profile, including IK and animation direction.
    :type file: Path
    :param plan: Check without writing any files.
    :type plan: bool
    :return: No return value.
    :rtype: None
    """
    project: Pipeline = load_config(file, Pipeline)
    profile: Contacts = load_config(
        project_path(file, project.settings.ik), Contacts
    )
    path: Path = project_path(file, project.unity) / DOCUMENT
    original: str = path.read_bytes().decode(TEXT_ENCODING)
    text: str = original
    pose: Direction = load_config(
        project_path(file, project.settings.direction), Direction
    )
    groups: dict[str, dict[str, float]] = profile.model_dump(exclude={TRIALS})
    groups["handles"].update(
        lid_carry=round(pose.lid_side * pose.prefab_scale, 6),
        lid_release=pose.release,
    )
    for family, fields in groups.items():
        section: str = BODY if family == BODY else CONTACT
        for key, number in fields.items():
            text = replace_number(text, section, key, float(number))
    if text != original and not plan:
        temporary: Path = path.with_suffix(".jsonc.tmp")
        temporary.write_bytes(text.encode(TEXT_ENCODING))
        temporary.replace(path)
    print(
        path,
        "unchanged" if original == text else "pending" if plan else "updated",
    )
