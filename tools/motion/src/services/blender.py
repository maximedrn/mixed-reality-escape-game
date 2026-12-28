"""Start a package module inside Blender's isolated Python interpreter."""

from pathlib import Path
from runpy import run_module
from sys import argv, path
from typing import Final

ENTRY: Final = "__main__"


def main() -> None:
    """Expose the installed package and preserve Blender's argument separator.

    :return: No return value.
    :rtype: None
    """
    path.insert(0, str(Path(__file__).resolve().parents[2]))
    module: str = argv.pop(argv.index("--") + 1)
    run_module(module, run_name=ENTRY, alter_sys=True)


if __name__ == ENTRY:
    main()
