---
name: tohannic-perception
description: "Use for Tohannic when working on monster sensors, hearing, sight, memory, sound source filtering, alert events or distractions."
---

# Monster perception and memory

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Establish the boundary

Check `Project.Monster` and `docs/monster/ai/perception.md`, `memory.md` and `item_reactions.md`. Apply the design to existing code or a requested feature. Keep the sole authority for actual player transforms in sensing and physical hit validation. Expose a limited observation to the decision layer. A shared event bus carrying a live Transform leaks exact location.

## Turn signals into evidence

- For sight, use facing, the configured cone, occlusion mask and ordered distance bands. Verify `0 < attackDistance <= chaseDistance <= investigateDistance` against the selected profile. Keep the actual target position inside the sensor. Record observer origin, direction, time and the appropriate band or estimate. A torch light alone is not the MVP visual target.
- For hearing, exclude self-generated sounds, filter by threshold and range and carry an estimated source area. An impact elsewhere can distract without revealing the thrower. Direct-hit effects travel independently. Keep separate identifiers for source, session and occurrence.
- For memory, expire old leads on a controlled clock, bound the collection and define deterministic tie-breaking. Reject stale session events. Keep an estimate fixed or degrade confidence after occlusion. Do not refresh it by polling a hidden player.
- Subscribe and unsubscribe with lifecycle. Drain a bounded event queue at a known step. Avoid reentrant FSM transitions from physics or audio callbacks. Tune sensing frequency separately from visual frame rate.

## Verify

Replay a player vanishing behind a wall and moving silently, a distant object impact, monster footsteps, a stale event and a fresh observation. Compare the decision trace for identical evidence under different hidden player positions. After losing sight, both traces should agree.
