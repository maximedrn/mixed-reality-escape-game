---
name: tohannic-refactor
description: "Use for Tohannic when the user requests repo-wide modernization, an autonomous /goal, or a cross-module refactor in the active project."
---

# Tohannic refactoring lead

## Establish the scope

1. Read the user request, applicable repository instructions and [snapshot map](references/project-map.md). For a whole-project pass, use the [goal contract](../../GOAL.md). For narrower work, use its safety rules and only the relevant topics.
2. Run `git rev-parse --show-toplevel`, `git branch --show-current`, `git rev-parse HEAD` and `git status --short --branch`. Write only in the user-authorized `mixed-reality-escape-game` checkout. Preserve its branch and user changes. Refresh the map from the files.
3. Identify the actual build scene and dependency graph. Label each finding runtime, test, tooling or design. Record a risk, evidence, observable contract and a feasible check for each candidate. Prioritize a boot blocker and data loss above organization, then measured frame, interaction and comfort issues.

## Execute and close

Work in small reversible batches with one purpose. Read the specialist instructions linked below immediately before the relevant task. Keep a compact ledger in the thread with status, scope, evidence, check result and next action. Re-evaluate the diff after each batch, preserve concurrent work and continue with the next independent risk. Use [the review template](references/evidence.md) to close. Do not equate opening every skill with completion.

A package or module can be complete after an evidence-backed no-change decision. A future design stays a design until requested. A failed runtime check must retain a reproduction and the exact missing prerequisite. Do not claim a green Quest build from editor or host checks.

## Routing

| Skill | Use it to |
| --- | --- |
| [`$tohannic-architecture`](../tohannic-architecture/SKILL.md) | Separate domain rules from Unity and SQLite |
| [`$tohannic-serialization`](../tohannic-serialization/SKILL.md) | Preserve GUIDs, serialized fields and scene bindings |
| [`$tohannic-literals`](../tohannic-literals/SKILL.md) | Classify implicit constants, units and string keys |
| [`$tohannic-runtime`](../tohannic-runtime/SKILL.md) | Reduce hot-path cost and lifecycle leaks on Quest |
| [`$tohannic-quality`](../tohannic-quality/SKILL.md) | Run scoped CMake, Roslyn and formatting checks |
| [`$tohannic-tests`](../tohannic-tests/SKILL.md) | Select meaningful EditMode, PlayMode and E2E tests |
| [`$tohannic-profiling`](../tohannic-profiling/SKILL.md) | Measure CPU, GPU, GC and frame pacing on hardware |
| [`$tohannic-shaders`](../tohannic-shaders/SKILL.md) | Audit passes, stereo correctness and shader variants |
| [`$tohannic-textures`](../tohannic-textures/SKILL.md) | Budget mesh textures, arrays and volume textures |
| [`$tohannic-lighting`](../tohannic-lighting/SKILL.md) | Tune URP lighting, shadows and bandwidth for Quest |
| [`$tohannic-geometry`](../tohannic-geometry/SKILL.md) | Optimize visual meshes without moving physical anchors |
| [`$tohannic-hud`](../tohannic-hud/SKILL.md) | Improve world-space readouts and interaction cues |
| [`$tohannic-audio`](../tohannic-audio/SKILL.md) | Separate player feedback from AI sound events |
| [`$tohannic-sqlite`](../tohannic-sqlite/SKILL.md) | Protect first boot, transactions and saved data |
| [`$tohannic-catalog`](../tohannic-catalog/SKILL.md) | Move editable tuning into validated SQLite data |
| [`$tohannic-sessions`](../tohannic-sessions/SKILL.md) | Protect state transitions, timings and fair ranking |
| [`$tohannic-quest`](../tohannic-quest/SKILL.md) | Validate the actual Android build and XR lifecycle |
| [`$tohannic-calibration`](../tohannic-calibration/SKILL.md) | Verify MRUK alignment and independent marker error |
| [`$tohannic-hands`](../tohannic-hands/SKILL.md) | Arbitrate tracked hands, pinch and assisted throw |
| [`$tohannic-items`](../tohannic-items/SKILL.md) | Keep grabs, constraints and impact effects coherent |
| [`$tohannic-puzzles`](../tohannic-puzzles/SKILL.md) | Keep puzzle prerequisites and reset behavior explicit |
| [`$tohannic-perception`](../tohannic-perception/SKILL.md) | Limit AI knowledge to valid sensory observations |
| [`$tohannic-monster`](../tohannic-monster/SKILL.md) | Preserve deterministic FSM and interruptible attacks |
| [`$tohannic-navigation`](../tohannic-navigation/SKILL.md) | Check adjacency, admissible search and movement |
| [`$tohannic-animation`](../tohannic-animation/SKILL.md) | Check retargeting, root motion and action timing |
