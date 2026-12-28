---
name: tohannic-lighting
description: "Use for Tohannic when changing render scale, MSAA, light limits, baking, probes, shadows, depth textures, renderer features or mobile URP settings."
---

# Lighting and render pipeline

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Trace the effective profile

Resolve Build Profiles, GraphicsSettings, QualitySettings, the relevant URP asset, renderer and camera overrides. In the reference `Unity` project the Android quality entry and Quest entry reference `Mobile_RPAsset`. Its serialized defaults include render scale 0.8, MSAA 4, main shadow atlas 1024, one cascade, shadow distance 50, disabled additional-light shadows, no requested opaque or depth texture and enabled SRP Batcher. Confirm actual camera passes and overrides before drawing conclusions.

## Run one controlled experiment

- For stationary room geometry compare baked lighting, probes for movable objects and a limited dynamic key light. Keep room alignment and lighting coordinates consistent when moving a calibrated root. Inspect lightmap memory and seams. Do not bake movable table shadows into an invariant floor.
- For a short indoor view measure useful caster distance and resolution. Tune caster layers and bias with test views at the marker, under tables and around door frames. Preserve readable interaction highlights and depth cues in both eyes.
- Check additional lights per object, duplicate cameras, full-screen features, post-processing, intermediate color, depth copies, opaque copies, alpha layers and MSAA resolves. Trace actual consumers before switching features off. A renderer feature may require a texture even when the asset toggle is off.
- Compare a single change at fixed refresh, eye buffer, tracking and quality. Review shimmering, legibility, contrast and frametime. Avoid lowering global resolution to conceal a local shader bottleneck.

## Output

Name the profile, setting, current effective value, evidence and reversal path. Reopen the calibration scene and check [HUD](../tohannic-hud/SKILL.md) and [shader](../tohannic-shaders/SKILL.md) regressions.
