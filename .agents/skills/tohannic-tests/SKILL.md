---
name: tohannic-tests
description: "Use for Tohannic when designing, adding, running, removing or debugging unit, integration, PlayMode, end-to-end or headset regression tests."
---

# Risk-based Unity testing

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Require a failure story

Name the actual user-visible regression, input sequence, expected observation and why an existing check would miss it. Add a test only if it can fail for that reason, is deterministic enough to maintain, and protects a meaningful contract. Prefer extending an existing fixture. Skip tests of trivial getters, enum counts, folder names, mock choreography, copied implementation logic, redundant snapshots and frame sleeps. Never delete coverage solely to reduce test count.

## Choose the lightest valid layer

- **EditMode** for `SessionService`, typed results, stable sample windows, pose composition, puzzle prerequisites, path search or event priorities with a fake clock and deterministic inputs.
- **Integration** for `GameDatabaseTests` with a fresh temporary database and real SQLite provider. Reopen, roll back, preserve unknown versions and verify mappings. The host smoke test bypasses Unity resource loading.
- **PlayMode** for genuine Unity behavior such as scene serialization, event subscription after re-enable, input edges, stale callbacks, collision ownership and HUD state. Inspect `Project.Tests.PlayMode.asmdef` first. An assembly definition alone supplies no tests.
- **End-to-end on Quest** for spatial permission, A-only alignment, optional B residual, both eyes, confirmation audio, reset and recovery. Exercise a persisted win or loss only when a playable flow is present. Use [the matrix](references/test-matrix.md).

## Execute

For a fix, reproduce before changing code whenever practical and show it passes after. Use the matching editor and an isolated project instance. Inspect test XML for discovered counts, failures and skips. Never report zero selected tests as success. Keep device-only observations separate. A missing headset should leave a reproducible procedure and all independent checks completed.
