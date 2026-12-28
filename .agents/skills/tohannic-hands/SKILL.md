---
name: tohannic-hands
description: "Use for Tohannic when implementing or reviewing hand confidence, pose classification, simultaneous selection, gesture edges, grab, pinch, poke or assisted throwing."
---

# Hand tracking and gestures

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Check implementation first

Read `docs/gameplay/items/player_interactions.md` and inspect `Project.Interactions`. The pinned module is mostly scaffolding. Apply these rules to existing interaction work or an explicitly requested implementation. Preserve the A/X and B/Y diagnostic buttons in Spatial.

## Separate input from intent

1. Convert SDK samples into a timestamped per-hand observation with identity, confidence, pose and tracking validity. Use one coordinate space and scale. Resolve tracking loss before normal release logic. Keep real joint sources outside the pure decision code.
2. Distinguish enter, hold and exit. Use validated thresholds, stability windows and hysteresis from the selected profile. Prioritize a specific compatible control over whole-body grab. Resolve competing hands deterministically and require explicit transfer.
3. Preserve `Pinch` for precise interaction and `ClosedHand` for global grab. Route `Point` on a compatible target to a press. While holding a throwable, `ClosedHand → Point` starts assisted aim, `OpenHand` releases and returning to `ClosedHand` cancels preparation. Prevent the same edge from pressing and throwing.
4. Handle confidence loss, occlusion, pause, item disable and scene reset without leaving a stale owner or applying a phantom impulse. Never interpret a lost signal as an intentional throw. Restore valid physics ownership once.
5. Keep recognition separate from highlights, audio and physics. Consult the installed project Meta operator guidance when available. Do not assume a simulator provides the same tracking behavior as a real headset.

## Verify

Replay a short deterministic sample sequence for conflicting targets, jitter and lost tracking. Verify in-headset reachability and hand occlusion for the affected interaction before claiming real-world success.
