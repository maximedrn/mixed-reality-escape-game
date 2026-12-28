---
name: tohannic-items
description: "Use for Tohannic when changing item flags, manipulation constraints, interaction feedback, collisions, throw physics, breakage or impact signals."
---

# Item capabilities and physics

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Resolve the contract

Read `docs/gameplay/items/specifications.md`, `player_interactions.md`, `environment_interactions.md` and the catalog. Check concrete components before implementing any design. Model `Grabbable`, `Manipulable` and `Activatable` as composable capabilities. Treat `Breakable` independently. A specific handle can have a different role than the enclosing item. Use explicit constraints such as `Free`, `Rotate`, `Slide` and `Press` where supported. Avoid one component with unrelated nullable settings.

## Preserve interaction and simulation

- Make ownership exclusive across hands, constraints and physics. Resolve pivot and limits in the intended local frame. Clamp travel and rotation, define a release threshold for repeated presses and keep the original collision settings recoverable.
- Buffer intentional release once, apply it through the appropriate physics step and bound speed using the active profile. Handle hand loss without launching an item. Verify wall penetration, throw path, collision layers and continuous detection only where needed.
- Map capability combinations to the authored glow palette and keep a distinct blue interaction point when specified. Use shape or icon feedback too. Avoid instantiating materials for each hover. Protect shared materials from global state changes.
- Reduce contacts into semantic impacts. Keep a direct `ImpactEvent` separate from audible `NoiseEvent`. Capture source, session, strength, location and action identity. Prevent repeated callbacks amplifying a single collision, while allowing a legitimate second impact. Preserve breakage and puzzle progression exactly once.

## Check

Validate one combined item, a non-grabbable control, a disabled item mid-grab, and a bounce with multiple contacts when those cases exist. Inspect physics cost and feedback independently of FSM decisions.
