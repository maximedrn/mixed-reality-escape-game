---
name: tohannic-sqlite
description: "Use for Tohannic when changing GameDatabase, SQLite-net, Resources SQL, schema versions, migrations, queries, row mappings or atomic saves."
---

# SQLite persistence and migrations

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Reproduce first

Read `docs/database/README.md`, `IGameDatabase.cs`, the `GameDatabase` partial files, `GameDatabaseTests.cs` and [the persistence checks](references/persistence.md). Run from the repository root after reviewing the SQL.

```sh
python3 .agents/skills/tohannic-sqlite/scripts/resource_keys.py Unity
python3 .agents/skills/tohannic-sqlite/scripts/schema_smoke.py Unity
```

The first script compares two literal keys to Assets TextAssets. The second runs SQL against private in-memory host SQLite. A passing SQL check cannot prove the packaged assets resolve. Confirm a mismatch with the Editor on a disposable path. When the snapshot discrepancy is still present, prefer the existing unique resource keys over moving assets or duplicating SQL. Check existing first-open coverage before adding tests.

## Protect the data boundary

- Keep `Application.persistentDataPath` and Unity asset reads on the main thread. Copy text and plain inputs before scheduling database work. Preserve observable `Result<T, DatabaseError>` outcomes and typed error codes. Keep technical details out of player messages and avoid logging identities.
- Preserve `tohannic.db`. Enable foreign keys for each connection before any transaction. Recheck schema version after obtaining the write lock. Keep schema, seed and version update atomic. Verify rollback on every failure, including thrown exceptions and early returns. Reject unknown newer schemas without mutating them. Never delete or recreate a user's save to fix a migration.
- Keep parameterized queries, stable IDs and short transactions. Serialize or coordinate competing writes. Verify snapshot consistency across multi-query reads. Keep gameplay loops free of SQL, synchronous waits and per-frame tasks.
- Save the finished session and all attached measurements once in one transaction. Reject cross-session or cross-version rows. Separate durable success from a UI acknowledgment. A retry should never duplicate counts.

## Exit

Exercise first open, reopen, rollback, unsupported version and the affected query on isolated fixtures. Verify the Android IL2CPP provider, native library and row mapping path when available. State separately what the scripts, EditMode and headset proved.
