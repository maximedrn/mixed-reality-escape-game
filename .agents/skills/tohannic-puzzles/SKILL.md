---
name: tohannic-puzzles
description: "Use for Tohannic when editing puzzle definitions, prerequisite graphs, variants, hints, combinations, progression, exit conditions or reset."
---

# Puzzle progression and reset

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Identify authoritative content

Read `docs/gameplay/puzzles.md`, the relevant brief under `docs/gameplay/puzzles`, `PuzzleState` and versioned ruleset rows. The chain puzzle is a proposal. A seeded candidate does not imply selection or implementation. Do not choose an MVP puzzle while performing a refactor.

## Keep progression independent of presentation

1. Validate selected definitions by version, stable ID, variant, required inputs and prerequisites at load. Detect missing references, duplicate steps, cycles and an unreachable exit. Keep technical difficulty and player-selected difficulty distinct.
2. Use the existing `Locked`, `Available` and `Solved` vocabulary where applicable. Accept typed actions only in the proper state. Model variants by the fields they require. Keep codes as strings if leading zeroes matter. Separate the logical answer from visual or physical manipulation.
3. Make completion idempotent and scope it to a session. Propagate unlocks after successful transitions. Trigger animation or feedback from accepted results. A repeated collision, held press or delayed animation callback must not award progress twice.
4. Reset timer handles, listeners, transient physics ownership, hints and presentation on a new session. Keep historical statistics intact. Persist a final result via the session owner. Add resumable intermediate progress only if specified.

## Verify

Use one real dependency chain or a minimal fixture with an optional branch. Test an early action, valid unlock, duplicate completion and reset. Confirm all required puzzles gate the exit and optional content does not unintentionally block it.
