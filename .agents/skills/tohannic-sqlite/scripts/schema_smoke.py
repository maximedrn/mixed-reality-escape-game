"""Run reviewed schema and seed in a fresh in-memory SQLite fixture. Never opens a save."""
import argparse
import json
from pathlib import Path
import re
import sqlite3


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path, help="Unity project directory")
    args = parser.parse_args()
    assets = args.project / "Assets"
    sources = []
    for name in ("schema.sql.bytes", "seed.sql.bytes", "migration-002.sql.bytes", "GameDatabaseConstants.cs"):
        paths = list(assets.rglob(name))
        if len(paths) != 1:
            parser.error(f"Expected one {name} in Assets, got {len(paths)}")
        sources.append(paths[0].read_text(encoding="utf-8-sig"))
    schema, seed, migration, code = sources
    versions = re.findall(r"\bconst\s+int\s+SupportedSchemaVersion\s*=\s*(\d+)\s*;", code)
    if len(versions) != 1:
        parser.error("Review SupportedSchemaVersion manually")
    db = sqlite3.connect(":memory:", isolation_level=None)
    try:
        if "unixepoch('subsec')" in seed and db.execute("SELECT unixepoch('subsec')").fetchone()[0] is None:
            parser.error("This seed needs SQLite with unixepoch('subsec') support")
        db.execute("PRAGMA foreign_keys = ON")
        if db.execute("PRAGMA foreign_keys").fetchone() != (1,):
            parser.error("Host SQLite does not enforce foreign keys")
        def authorize(action, a, b, database, caller):
            if action in (sqlite3.SQLITE_ATTACH, sqlite3.SQLITE_DETACH):
                return sqlite3.SQLITE_DENY
            if action == sqlite3.SQLITE_PRAGMA and (a or "").lower() not in {
                "user_version", "foreign_keys", "foreign_key_check", "integrity_check"
            }:
                return sqlite3.SQLITE_DENY
            return sqlite3.SQLITE_OK
        db.set_authorizer(authorize)
        db.executescript("BEGIN IMMEDIATE;\n" + schema + "\n" + seed + "\n" + migration + "\n")
        if not db.in_transaction:
            raise ValueError("Script ended the outer transaction")
        actual = db.execute("PRAGMA user_version").fetchone()[0]
        if actual != int(versions[0]):
            raise ValueError(f"PRAGMA user_version {actual}, code expects {versions[0]}")
        if db.execute("PRAGMA foreign_key_check").fetchone() is not None:
            raise ValueError("Invalid foreign key")
        if db.execute("PRAGMA integrity_check").fetchall() != [("ok",)]:
            raise ValueError("Integrity check failed")
        counts = {table: db.execute("SELECT COUNT(*) FROM " + table).fetchone()[0]
                  for table in ("content_versions", "active_content_version", "difficulties",
                                "items", "puzzles", "monster_clips")}
        if not counts["content_versions"]:
            raise ValueError("No versioned catalog after seeding")
        for view in ("leaderboard_entries", "player_ruleset_stats"):
            db.execute("SELECT * FROM " + view + " LIMIT 1").fetchone()
        db.commit()
        print(json.dumps({"host_sqlite": sqlite3.sqlite_version, "schema": actual,
                          "counts": counts, "integrity": "ok", "foreign_keys": "ok"}, indent=2))
    finally:
        if db.in_transaction:
            db.rollback()
        db.close()


if __name__ == "__main__":
    try:
        main()
    except (OSError, sqlite3.Error, ValueError) as exc:
        raise SystemExit(f"Schema smoke check failed: {exc}")
