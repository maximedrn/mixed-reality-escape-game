---
name: tohannic-literals
description: "Use for Tohannic when reviewing magic strings, numeric thresholds, units, labels, shader IDs, serialized IDs, resource keys or duplicate constants."
---

# Magic numbers and string contracts

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Build a review queue

Run `python3 .agents/skills/tohannic-literals/scripts/literal_review.py Unity/Assets/_Game/Modules/Spatial`. Repeat for affected modules. Add `--include-declarations` to review existing constants. This lexical list skips comments and simple identities, redacts strings, and can miss nested interpolation, multi-line declarations or preprocessor branches. Inspect the original code. Use the Roslyn-based TOH001 lint gate in `cmake/Tasks.cmake` for enforcement. The heuristic queue remains available for review.

## Choose the owner

| Meaning | Prefer | Example |
| --- | --- | --- |
| Local mathematical identity or obvious indexing | Inline expression | First array index, unit vector, interpolation endpoints |
| Stable invariant or conversion | Named constant in the owning module’s `Constants` folder, with units | `MillimetersPerMeter`, SQL schema version |
| Measured device or room setting | Validated calibration profile or scene binding | Physical marker center, measured edge |
| Editable rule that should survive a restart and avoid rebuilding | Versioned typed SQLite configuration | Gesture threshold or difficulty tuning |
| Display message or feedback style | `fr.jsonc` in Persistence configuration resources | Permission prompt, completion color, instruction text |
| Unity or persistence protocol | Single typed boundary with compatibility checks | QR payload, SQL column, scene key, Animator parameter |

- Distinguish zero as a valid domain limit from zero as an identity. Name tolerances by quantity and unit. Record how a threshold was obtained. Do not combine independent numbers that currently agree.
- Prefer serialized references to object-name lookup. Cache `Animator.StringToHash` and `Shader.PropertyToID` per runtime when the API supports them. Persist stable keys only. Keep explicit enum values where serialized. Use `nameof` only when the consumer follows a C# rename.
- In `UpdateReadout` the text for ten millimeters can drift from `ValidationTargetMeters`. Derive label and comparison from one limit. Preserve French copy and glyphs. Do not let rounding change pass/fail.
- Avoid a global Constants bucket and a generic SQL key-value bag. See [configuration ownership](../tohannic-catalog/SKILL.md).

## Mandatory C# rules

- Place technical strings and numbers in the owning module’s `Constants` directory. Only mathematical identities and necessary zero-based indexing may be inline.
- Put all authored player messages, errors and logs in `fr.jsonc`. Runtime tuning belongs in `game-settings.jsonc`. Both documents are synchronized into SQLite by SHA-256 at startup; runtime reads an immutable snapshot.
- Run `cmake -DTASK=check -P cmake/Tasks.cmake` from the repository root before handoff. TOH001 checks literal ownership in authored production and editor code, and CSharpier checks formatting.

## Check

Review exact boundary values, units, stale external names and missing resources. Record intentional literals left in place and the domain reason for each nontrivial extraction.
