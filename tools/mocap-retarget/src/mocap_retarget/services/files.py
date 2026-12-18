"""Publish completed reports without truncating previous results on failure."""

from pathlib import Path
from tempfile import TemporaryDirectory

from mocap_retarget.utils.constants import UTF8


def atomic_text(path: Path, content: str) -> None:
    """Publish a text file with a same-filesystem replacement.

    :param path: Path to the final report.
    :type path: Path
    :param content: Complete UTF-8 text to publish.
    :type content: str
    :return: No return value.
    :rtype: None
    """
    with TemporaryDirectory(dir=path.parent) as temporary:
        staging: Path = Path(temporary) / path.name
        staging.write_text(content, encoding=UTF8)
        staging.replace(path)
