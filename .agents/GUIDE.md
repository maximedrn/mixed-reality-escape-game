# Tohannic: No Way Out • Codex skills

This repository-local pack contains 26 English skills, six optional Python tools, a goal contract and specialist reference sheets. It contains no Unity assets, player saves, project source files or branch patch. See the [verified snapshot map](skills/tohannic-refactor/references/project-map.md) for what was inspected.

## Install

1. Check that the open repository is `mixed-reality-escape-game`. Preview the archive and extract it to a temporary folder first if you already have a `.agents` folder. Include hidden files.
2. Merge the archive's `.agents` folder into the repository root next to `Unity` and `docs`. The entry file must be `.agents/skills/tohannic-refactor/SKILL.md`. Preserve any other skills, goals and instructions. Do not extract into Assets or replace `Unity/.codex/skills`. Review `AGENTS.md.example` only if you want to merge the optional excerpt.
3. Open Codex at that root. Start a fresh session if the skill list has not refreshed. Invoke a skill by its `$` name. If discovery is unavailable, ask Codex to read the corresponding SKILL.md and its linked instructions directly.

## Whole-project run

```text
/goal Use $tohannic-refactor. Read .agents/GOAL.md and execute it end to end. Continue through every unblocked batch, verify changes, and report evidence and remaining blockers. Do not switch branches, commit or push.
```

Read [GOAL.md](GOAL.md) for branch guards, the work queue and exit conditions. If goals are unavailable, remove the slash command and submit the remaining instruction as a regular task. Continuation depends on the active Codex environment, its permissions and usage limits.

## Focused examples

```text
Use $tohannic-sqlite. Reproduce the first-open resource issue against disposable fixtures, make the smallest confirmed fix and verify reopen and rollback.
Use $tohannic-literals and $tohannic-hud. Remove the duplication between the B threshold and its displayed label while preserving French UI and button behavior.
Use $tohannic-shaders and $tohannic-textures. Measure active draws and texture costs before changing anything.
Use $tohannic-calibration. Verify that changing B cannot change room alignment. Do not alter A/X or B/Y semantics.
```

## Optional local tools

Run from the root using Python 3.10+ and the standard library. On Windows substitute `py -3` for `python3` if needed. No tool writes project files or opens a player save. The SQL tool executes the reviewed project schema and seed in memory and needs a SQLite build with subsecond timestamp support. The scripts are diagnostic aids. They cannot replace an Editor import or a device capture.

```sh
python3 .agents/skills/tohannic-architecture/scripts/assembly_graph.py Unity
python3 .agents/skills/tohannic-literals/scripts/literal_review.py Unity/Assets/_Game/Modules
python3 .agents/skills/tohannic-sqlite/scripts/resource_keys.py Unity
python3 .agents/skills/tohannic-sqlite/scripts/schema_smoke.py Unity
python3 .agents/skills/tohannic-textures/scripts/texture_budget.py r8 128 128 --depth 128 --mips
```

For the frame tool use a normalized CSV with a `frame_ms` header and optional `cpu_ms`, `gpu_ms` and `gc_bytes` columns. Supply a real capture and the observed refresh rate. The following example assumes a measured rate of 90 Hz.

```sh
python3 .agents/skills/tohannic-profiling/scripts/frame_stats.py capture.csv --hz 90
```

## Catalog

| Skill | Use it to |
| --- | --- |
| [`$tohannic-refactor`](skills/tohannic-refactor/SKILL.md) | Coordinate a verified Unity refactor |
| [`$tohannic-architecture`](skills/tohannic-architecture/SKILL.md) | Separate domain rules from Unity and SQLite |
| [`$tohannic-serialization`](skills/tohannic-serialization/SKILL.md) | Preserve GUIDs, serialized fields and scene bindings |
| [`$tohannic-literals`](skills/tohannic-literals/SKILL.md) | Classify implicit constants, units and string keys |
| [`$tohannic-runtime`](skills/tohannic-runtime/SKILL.md) | Reduce hot-path cost and lifecycle leaks on Quest |
| [`$tohannic-quality`](skills/tohannic-quality/SKILL.md) | Run scoped CMake, Roslyn and formatting checks |
| [`$tohannic-tests`](skills/tohannic-tests/SKILL.md) | Select meaningful EditMode, PlayMode and E2E tests |
| [`$tohannic-profiling`](skills/tohannic-profiling/SKILL.md) | Measure CPU, GPU, GC and frame pacing on hardware |
| [`$tohannic-shaders`](skills/tohannic-shaders/SKILL.md) | Audit passes, stereo correctness and shader variants |
| [`$tohannic-textures`](skills/tohannic-textures/SKILL.md) | Budget mesh textures, arrays and volume textures |
| [`$tohannic-lighting`](skills/tohannic-lighting/SKILL.md) | Tune URP lighting, shadows and bandwidth for Quest |
| [`$tohannic-geometry`](skills/tohannic-geometry/SKILL.md) | Optimize visual meshes without moving physical anchors |
| [`$tohannic-hud`](skills/tohannic-hud/SKILL.md) | Improve world-space readouts and interaction cues |
| [`$tohannic-audio`](skills/tohannic-audio/SKILL.md) | Separate player feedback from AI sound events |
| [`$tohannic-sqlite`](skills/tohannic-sqlite/SKILL.md) | Protect first boot, transactions and saved data |
| [`$tohannic-catalog`](skills/tohannic-catalog/SKILL.md) | Move editable tuning into validated SQLite data |
| [`$tohannic-sessions`](skills/tohannic-sessions/SKILL.md) | Protect state transitions, timings and fair ranking |
| [`$tohannic-quest`](skills/tohannic-quest/SKILL.md) | Validate the actual Android build and XR lifecycle |
| [`$tohannic-calibration`](skills/tohannic-calibration/SKILL.md) | Verify MRUK alignment and independent marker error |
| [`$tohannic-hands`](skills/tohannic-hands/SKILL.md) | Arbitrate tracked hands, pinch and assisted throw |
| [`$tohannic-items`](skills/tohannic-items/SKILL.md) | Keep grabs, constraints and impact effects coherent |
| [`$tohannic-puzzles`](skills/tohannic-puzzles/SKILL.md) | Keep puzzle prerequisites and reset behavior explicit |
| [`$tohannic-perception`](skills/tohannic-perception/SKILL.md) | Limit AI knowledge to valid sensory observations |
| [`$tohannic-monster`](skills/tohannic-monster/SKILL.md) | Preserve deterministic FSM and interruptible attacks |
| [`$tohannic-navigation`](skills/tohannic-navigation/SKILL.md) | Check adjacency, admissible search and movement |
| [`$tohannic-animation`](skills/tohannic-animation/SKILL.md) | Check retargeting, root motion and action timing |

## Source notes

The project's current files and local instructions govern implementation. The map records the exact baseline. External references support the technical checks and are linked from the relevant guides.

[Codex goals](https://developers.openai.com/cookbook/examples/codex/using_goals_in_codex) · [Unity XR](https://docs.unity3d.com/6000.3/Documentation/Manual/xr-untethered-device-optimization.html) · [Unity UI optimization](https://unity.com/how-to/unity-ui-optimization-tips) · [SQLite PRAGMAs](https://www.sqlite.org/pragma.html)
