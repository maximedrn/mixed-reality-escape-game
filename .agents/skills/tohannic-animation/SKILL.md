---
name: tohannic-animation
description: "Use for Tohannic when modifying FreeMoCap, Blender, GLB rigs, motion JSON, humanoid import, Animator clips, foot sliding or animation events."
---

# Monster rig and motion

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Preserve the performance

Read `docs/monster/animations.md`, `docs/monster/ai/animation_integration.md`, `blender/README.md` and `tools/motion/README.md`. Confirm which source, importer and clip format are actually used. The design calls for an exhausted, roughly three-meter hunched humanoid with long arms and an asymmetric limp. It walks even in pursuit. Preserve the silhouette and timing.

## Inspect the pipeline

- Retain the source rig, bind matrices, hierarchy, skin weights, materials, texture links and rest pose. Check joint naming, retarget map, coordinate conversion, mirror errors, ground plane, sample rate and clip start/end. Apply unit and axis conversions exactly once. Bake constraints before export when required.
- Choose one locomotion owner. For an in-place clip driven by navigation, remove net travel from the motion root while preserving pelvis bob, asymmetry and planted phases. Verify yaw ownership and loop seams. Measure contact drift and actual displacement rather than normalizing away the limp.
- Check `walk_start`, `limp_walk`, `walk_stop` and turns against realized speed and direction. Verify door ducking or under-table inspection against real clearances and bounds where present. Keep the camera independent of monster animation.
- For `arm_attack`, `hit_reaction`, `stunned` and `stun_recovery` verify event windows, transitions, interruptions, culling and layer weights. Route hit signals to the [action owner](../tohannic-monster/SKILL.md). An animation event cannot decide a hit on its own.

## Check

Run the locked motion tooling where applicable. Compare the original with an imported loop and interrupted action. Inspect foot contact, orientation, bounds, visible skinning artifacts, overdraw and deformation cost. Avoid committing regenerated binary assets unless explicitly in scope.
