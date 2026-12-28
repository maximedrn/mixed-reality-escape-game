"""Compare literal Resources keys with the checked-out SQL TextAssets. Read only."""
from pathlib import Path
import argparse
import re
import sys


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path, help="Unity project directory")
    assets = parser.parse_args().project / "Assets"
    paths = sorted(assets.rglob("GameDatabaseConstants.cs"))
    if len(paths) != 1:
        parser.error(f"Expected one Assets/**/GameDatabaseConstants.cs, found {len(paths)}")
    code = paths[0].read_text(encoding="utf-8-sig")
    indexed = {}
    for file in sorted(assets.rglob("*")):
        if not file.is_file() or file.suffix.lower() not in {".bytes", ".txt"}:
            continue
        parts = file.relative_to(assets).parts
        if "Resources" not in parts[:-1]:
            continue
        key = Path(*parts[parts.index("Resources") + 1:]).with_suffix("").as_posix()
        indexed.setdefault(key.casefold(), []).append((key, file.relative_to(assets)))
    errors = 0
    for name in ("SchemaResource", "SeedResource", "MigrationResource"):
        matches = re.findall(r'^\s*(?:(?:private|public|internal)\s+)?const\s+string\s+'
                             + name + r'\s*=\s*"([^"\\]+)"\s*;', code, re.M)
        if len(matches) != 1:
            parser.error(f"Review {name} manually, no unique plain literal declaration")
        key = matches[0]
        hits = indexed.get(key.casefold(), [])
        if len(hits) == 1:
            print(f"OK {name} {key} -> Assets/{hits[0][1]}")
        else:
            errors += 1
            print(f"{'AMBIGUOUS' if hits else 'MISSING'} {name} {key}")
            candidates = hits or [pair for group in indexed.values() for pair in group
                                  if Path(pair[0]).name.casefold() == Path(key).name.casefold()]
            for candidate, path in candidates:
                print(f"  candidate {candidate} -> Assets/{path}")
    return int(errors > 0)


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, UnicodeError) as exc:
        sys.exit(f"Input error {exc}")
