---
name: tohannic-catalog
description: "Use for Tohannic when deciding what belongs in SQLite, ScriptableObjects, prefabs, constants or settings, and editing catalogs, balancing, publication or asset references."
---

# Versioned gameplay configuration

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Classify by change owner

Inventory each adjustable value with path, consumer, units, range, owner, update frequency, persistence and existing schema support. A gameplay or operator setting that should change across launches without a rebuild belongs in the local SQLite model when feasible. Route an actual change through an existing read and write or controlled import path. A seed edit alone cannot update existing databases. Avoid inventing an admin service.

| Concern | Source of truth |
| --- | --- |
| Adjustable difficulty, timings, noise thresholds, interactions, selected puzzles and hints | Versioned typed tables and validated application models |
| Player identity, finished sessions, calibration observations, preferences requiring persistence | Durable typed records with explicit lifetime |
| Wiring to scene objects, authored prefabs, clips, materials and fonts | Unity assets or scene bindings, with stable `asset_refs` keys for selection |
| Build capabilities, shader implementations, schema migrations and fixed unit conversion | Code, packages or build settings |
| Live tracking pose, input edge and current frame state | Session memory, with only justified durable summaries |

## Change a setting end to end

1. Read schema, seed, `Rows/Catalog`, `GameCatalog`, `ReadCatalogAsync` and `ReadActiveCatalogAsync`. Prefer an existing typed column. Preserve units and distinguish missing from zero. Do not scatter nullable fields or fall back silently to arbitrary defaults.
2. Model bounds and cross-field invariants in both data and load validation where appropriate. Resolve assets and verify types before starting play. A database key cannot package a missing asset. Keep any local authoring asset and published data from competing as independent authorities.
3. Treat `documentation-001` as an incomplete draft. For an explicitly requested publishing feature, validate a new version, publish and switch the active pointer atomically. Keep published history immutable. Pin version and ruleset for a running session. Reload deliberately at the next safe boundary.
4. Check an existing save upgrade, invalid ranges, missing resource, no active version, a successful change without a player rebuild and unchanged historical results. If there is no approved runtime edit path yet, name that gap instead of claiming dynamic configuration.
