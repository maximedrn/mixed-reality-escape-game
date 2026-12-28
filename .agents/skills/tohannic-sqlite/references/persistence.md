# Storage verification

All paths in this guide are under `Unity/Assets/_Game/Modules/Persistence` unless specified. Verify against the current commit. Review both SQL files before running the host fixture.

## Resource resolution

`Database/Repository/GameDatabase.cs` calls `Resources.Load<TextAsset>` on two literal keys. The reference tree and paths in `docs/database/README.md` disagree. Unity resolves a Resources-relative path with the final asset extension removed. Preserve the inner `.sql` component.

| Constant | Key in the reference code | Asset found under the module | Candidate key |
| --- | --- | --- | --- |
| SchemaResource | `Tohannic/Database/schema.sql` | `Resources/Database/schema.sql.bytes` | `Database/schema.sql` |
| SeedResource | `Tohannic/Database/seed.sql` | `Resources/Database/seed.sql.bytes` | `Database/seed.sql` |

1. Check all Resources folders, packages and any generated assets. Confirm whether another asset supplies or shadows either key. Run `resource_keys.py` to detect missing or ambiguous local .bytes and .txt mappings. The probe only examines filenames and literal keys. It assumes plain C# literal declarations.
2. First run `GameDatabaseTests.FirstOpenInstallsCatalog` on a new temporary file with the real Unity importer. Confirm which asset fails if the test is red. Previously initialized saves can follow a different path.
3. If the discrepancy remains, prefer changing the two constants and correcting stale documentation links. Keep `tohannic.db` untouched. Repeat the test, then `ReopenPreservesPlayers`. Check the first-boot player log separately when available.
4. Run `schema_smoke.py` to isolate SQL issues from packaging. It requires a host SQLite supporting the seed's `unixepoch('subsec')`. It uses `:memory:`, enables foreign keys, runs reviewed schema and seed in one transaction, verifies `user_version`, foreign keys, integrity and the two views. The host cannot prove the SQLite library bundled in the player has identical capabilities. Never substitute a live database for the fixture.

## Host baseline

At the pinned revision the smoke check returned schema 1 with one draft version, zero active versions, five difficulties, 35 items, six puzzle candidates and 21 monster clips. Treat counts as diagnostics. Do not write assertions that freeze catalog growth. No active version is consistent with the incomplete draft.

## Failure cases

| Change | Existing check or experiment | Key observation |
| --- | --- | --- |
| Bootstrap | `FailedInitializationRollsBack`, fresh fixtures and two overlapping opens when locking changes | No partial schema or double seed |
| Unknown newer save | `UnknownSchemaVersionIsPreserved` | Error with original version and sentinel data intact |
| Schema evolution | Upgrade an old disposable fixture with sentinel data, reopen and run back-to-back upgrade attempts | One successful transition with old results retained |
| Typed catalog | `ReadCatalogReturnsVersionedConfiguration` | Requested version only, external asset failures surfaced |
| Final write | `SaveFinishedSessionReturnsTypedStatistics` and `InvalidCalibrationRollsBackTheSession` | A failed child leaves no partial record |
| Leaderboard | `ReadLeaderboardMapsRankedSession` and a targeted tie fixture if needed | Stable order and version isolation |

Use parameter binding for values, allow-listed identifiers for dynamic sorting and `EXPLAIN QUERY PLAN` with representative synthetic rows for expensive queries. Add indexes only for demonstrated access patterns. Keep existing foreign-key behavior and preserve session history. Check concurrency and migration changes with a real file and separate connections. Avoid global journal or durability changes as a shortcut.

References • [Unity Resources.Load](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Resources.Load.html) · [SQLite foreign keys](https://www.sqlite.org/foreignkeys.html) · [SQLite PRAGMAs](https://www.sqlite.org/pragma.html)

