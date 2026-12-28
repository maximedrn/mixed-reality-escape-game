"""Export the selected attack takes without affecting the matching openers."""

import sys
from pathlib import Path

from src.export import contacts as exporter

if __name__ == "__main__":
    out: Path = Path(sys.argv[-1]).resolve()
    exporter.export(str(out / "MonsterAttacks.fbx"), attacks=True)
