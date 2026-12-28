# Tohannic Unity refactoring goal

Start a goal in Codex from the repository root with this line.

```text
/goal Use $tohannic-refactor. Read .agents/GOAL.md and execute it end to end. Continue through every unblocked batch, verify changes, and report evidence and remaining blockers. Do not switch branches, commit or push.
```

## Outcome

Make the existing Tohannic Unity codebase easier to extend, maintain and run on Meta Quest 3. Implement safe improvements in small batches. Preserve gameplay, serialized identities, measured room geometry, French player-facing text, SQLite history and supported build profiles. Resolve demonstrated defects within scope. The required result is working changes plus evidence for the entire applicable scope.

## Operating contract

1. Read applicable instructions and [the coordinator](skills/tohannic-refactor/SKILL.md), then its [project map](skills/tohannic-refactor/references/project-map.md). Inspect the current Git root, branch, revision and status. Edit only the user-authorized checkout of `maximedrn/mixed-reality-escape-game`. Preserve the current branch and user changes.
2. Keep the user's changes safe. Do not reset, stash, clean, discard, stage, commit, push, publish, clear device data or modify real saves. Do not expose keys, personal data or raw room scans. Avoid dependency upgrades, global reformatting, replacing existing tools or adopting new frameworks without a demonstrated requirement.
3. Maintain a rolling ledger by module and risk in the session. For each batch record the intended behavior, evidence, minimal change, focused verification and remaining risk. Update the ledger before context rollover. Resume from the first incomplete item after rechecking the checkout and actual diff. Do not stop after making a plan, one fix or one green check.
4. Proceed without routine confirmations. If one check is unavailable, state the precise constraint, run the valid alternatives and advance all independent work. Ask only for a material decision, unavailable access or an irreversible action that truly blocks the remaining scope. Avoid unbounded retries. Never simulate a successful hardware run.

## Passes to finish

### 1. Inventory and baseline

Read the current README, roadmap, architecture, build profiles, repository quality tasks, packages and tests. Map every game assembly, live scene, Unity asset boundary, Persistence path and test assembly. Identify relevant tools. Classify live code, design-only behavior, prototype work and vendor assets. Use the existing [quality checks](skills/tohannic-quality/SKILL.md) and profile the relevant workload where possible.

### 2. First launch and durable saves

Use [SQLite](skills/tohannic-sqlite/SKILL.md) to compare `SchemaResource` and `SeedResource` with actual Resources keys and check the SQL in isolation. If confirmed, correct the smallest broken contract and references. Check a fresh temporary database and reopening. Protect migration, transaction and version boundaries. Apply [configuration ownership](skills/tohannic-catalog/SKILL.md) to mutable values that should change without a rebuild. Follow a justified change through schema, validation, read/write path and consumers. Keep incomplete catalog entries as drafts.

### 3. C# structure and magic values

Review Core, GameFlow, Persistence, Spatial, Interactions, Puzzles, Monster and their tests individually. Trace dependencies and ownership. Simplify unclear control flow, duplicated logic and impossible states. Apply SOLID through focused responsibilities and narrow interfaces. Use Rust-inspired typed outcomes and explicit ownership. Use Java-style encapsulation and composition when they simplify the C# model. Use abstraction or factories only where they solve a real problem. Name non-obvious literals by meaning and units. Preserve valid local identities. Keep shared code in Core only when multiple modules rely on the same contract. Replace unrelated nullable properties with explicit variants. Preserve script GUIDs, prefab bindings and inspector values. Verify generation, tool or asset changes in their owning project.

### 4. Calibration, HUD and runtime

Verify the active entry scene and real input path. Review QR marker A capture, independent marker B error, controller edges, stale readings, recovery, feedback and session lifecycle. Improve measured sampling, memory, UI layout or GC problems without changing readiness or measurement semantics. Keep tracked and virtual spaces separate. Apply interaction, puzzle, animation and monster instructions only where implemented or expressly requested. Do not implement the roadmap as a side effect.

### 5. Rendering and assets

Inspect effective URP settings, relevant passes, variants, both eyes, lighting, draw calls, mesh cost, materials and texture imports. Distinguish maps on 3D meshes, arrays and true volumes. Record memory estimates separately from measurements. Avoid blind mass reimports, speculative stripping or lower visual quality to conceal a bottleneck. Use measured refresh and repeatable scenarios. A hardware-only improvement without evidence stays a hypothesis.

### 6. Verification and handoff

For each material change choose the smallest test capable of catching its actual regression. Use existing checks first. Run relevant EditMode, SQLite integration, PlayMode and on-device E2E checks as available. Inspect test discovery and logs. Review the final diff including untracked files, generated changes and documentation links. Resolve introduced failures before moving on.

## Completion criteria

- Every relevant module and scene has a ledger entry with evidence and a disposition. A justified no-change decision is valid. Design-only features are explicitly identified.
- All authorized, feasible changes and checks are complete. No introduced failure is silently ignored. Remaining constraints are specific and reproducible. If required hardware, data or tooling is missing, label the goal partially verified and distinguish pending checks from known failures.
- Deliver a concise report in the user's language using [the evidence sheet](skills/tohannic-refactor/references/evidence.md). Include actual files changed, behavior preserved, checks and results, performance data where observed, remaining risks and safe rollback. Never claim a working headset build or a measured optimization without evidence.
