---
name: tohannic-calibration
description: "Use for Tohannic when changing QrRoomCalibration, MRUK observations, QR payloads, marker dimensions, room transforms, calibration HUD or reset controls."
---

# QR room calibration

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Establish coordinates

Read `docs/environment/multi-qr-test.md`, `assets/markers/config.calibration.toml`, `QrRoomCalibration.cs` and serialized values in `QrCalibration.unity`. Verify `qr:test:a` and `qr:test:b` using ordinal comparison. Measure the actual detected symbol width, excluding any border the tracker does not include. The 180 mm artwork setting and roughly 0.130345 m serialized measured edge describe different extents. Verify printed scale and centers before changing values.

## Preserve the algorithm

- Use tracked A with a valid positive plane width on a vertical wall. Reject malformed or non-finite observations. Orient a horizontal normal toward the room using gravity and viewpoint. Confirm coordinate spaces, units, root parent and unit scale. For a rigid frame, `worldFromRoom = worldFromA × inverse(roomFromA)`. Apply the result to the room root once per accepted capture.
- The snapshot samples every 0.16 unscaled seconds, with six stable samples, 0.02 m positional and 2° angular tolerances relative to the first sample. Verify outlier restart, reference loss and quaternion averaging. Do not confuse stability tolerances with the independent 0.01 m validation target.
- Keep A/X recapture and B/Y reset distinct. Reset hides the room and clears the old fit. Check input edges on intervening frames. Emit the success feedback once. Never incorporate marker B when fitting. Its residual is the distance from predicted to observed center in one common space.
- Keep mobile furniture registration separate. Recheck spatial validity after tracking discontinuities and suspend unsafe interactions until recovered. Do not make routine disappearance of A after a successful fit cause a continuous snap.

## Evidence

Test A alone, B alone, intermittent A, an outlier near completion, accepted A with two B positions, reset and a rotated origin. Compare synthetic transforms first. Report measured residuals and repeated physical observations separately. A configured target cannot guarantee measured accuracy.
