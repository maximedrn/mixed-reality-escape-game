---
name: tohannic-monster
description: "Use for Tohannic when working on MonsterState, combat arbitration, alert priorities, stun, recovery, difficulty or animation-driven hit windows."
---

# Monster decision and attack rules

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Reconcile code and design

Read `MonsterState.cs` plus `docs/monster/ai/behavior.md`, `difficulty.md`, `item_reactions.md` and `animation_integration.md`. At the pinned revision the enum has `Patrolling`, `Chasing`, `Searching` and `Returning`. The planned flat FSM has Patrol, Alert, Investigate, Search, Chase, Attack, TargetLost, HitReaction, Stunned and Recover. Do not mass-rename, serialize new ordinals or implement roadmap states during an unrelated cleanup.

## For in-scope behavior

1. Keep one state transition authority. Consume bounded [observations](../tohannic-perception/SKILL.md), elapsed time, allowed effects and action progress. Define priorities for simultaneous stimuli using the behavior spec. Emit movement, action or animation requests after resolving transitions. Make ordering deterministic across frames.
2. Keep Peaceful free of a monster. Use the same rules across profiles with validated tuning. The limping monster never runs and has no mortal health mechanic. Model slow as a timed modifier. Define stacking or refresh behavior explicitly. Stun interrupts locomotion and eligible attacks, then recovers.
3. Give each attack an identity and cancellation state. At `OnAttackHit`, consume the window at most once and recheck actual reach, occlusion, current session and validity. Distinguish the detection band `attack_distance_m` from physical `attack_range_m`. Discard hit or completion callbacks from a canceled or previous action. Preserve a hit already applied.
4. Keep Animator and navigation as executors. Avoid adding a second behavioral FSM inside Animator transitions.

## Verify

Use a fake clock and exact event order for stun just before impact, duplicate callback, target leaving reach, loss and reacquisition, and recovery with a new lead. Validate only scenarios implicated by the change. Inspect a compact trace of cause, state, action and next intent.
