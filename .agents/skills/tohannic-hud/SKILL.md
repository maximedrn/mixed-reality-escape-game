---
name: tohannic-hud
description: "Use for Tohannic when working on HUD layout, world-space Canvas, uGUI Text, TextMeshPro, diagnostics, legibility or accessibility in XR."
---

# World-space HUD and feedback

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Inspect the real view

Open `QrCalibration.unity` and `QrRoomCalibration.UpdateReadout`. The existing `QR Calibration Readout` uses world-space uGUI and `UnityEngine.UI.Text`. Trace the font, glyphs, distance, scaling, layers, camera, occlusion, interaction raycasters and status updates. Do not introduce a TextMeshPro migration just for consistency.

## Extract display decisions

- Build the minimal presentation state from permission, capture, tracking, stable count, measured width, control availability and error classification. Keep pose acquisition and persistence outside the view. Preserve French copy, accents, check mark and comparison glyphs. Derive the target label from the same threshold as the unrounded comparison.
- Maintain permission guidance, waiting, progress, success, optional B residual and A/X and B/Y instructions. An absent control is unavailable, never zero error. Reset must clear stale data. Reacquisition should not replay confirmation on every sample.
- Update only on a visible state change. Compare displayed units and classification before formatting strings. Preserve sampling and input cadence. Profile layout and graphic rebuilds before splitting frequently changing text from static UI. Remove unused raycast targets only where no interaction depends on them.
- Evaluate angular size and readability in both eyes under the intended lighting, head motion, IPD and normal stance. Keep text away from clipping planes, depth conflicts, important clues and sight lines. Use stable placement and redundant text, shape and audio cues. Avoid flashing or forced camera movement.

## Verify

Exercise permission denial, partial progress, reset, acceptance, optional B near each side of the threshold, loss and reacquisition. Measure text assignments, GC, canvas rebuilds and overdraw. Keep the existing status path usable throughout refactoring.
