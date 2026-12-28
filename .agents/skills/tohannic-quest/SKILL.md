---
name: tohannic-quest
description: "Use for Tohannic when touching Meta Quest 3, OpenXR, Meta XR SDK, MRUK, Android, IL2CPP, package compatibility, permissions or player startup."
---

# Quest 3 player and OpenXR

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Verify the target

Review `Unity/ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `packages-lock.json`, XR loader settings per target, `Assets/Settings/Build Profiles/Meta Quest.asset`, global scene list and the Android player settings. Check the installed editor, Android module, ABI, graphics APIs, backend, stripping and required native libraries. Confirm the effective build configuration. Keep existing pinned packages unless the task specifically warrants a migration.

## Trace startup and recovery

1. At the reference commit `QrCalibration.unity` is enabled and `SampleScene.unity` disabled. Check for scene list overrides. Trace `BeforeSceneLoad` database initialization independently of the visible scene. Do not require a published gameplay catalog to run calibration diagnostics.
2. Check exactly one active rig, camera, tracking origin, loader, event routing and audio listener. Inspect the MRUK tracker, serialized dependencies and permission callbacks. Preserve existing Meta controller inputs in the calibration utility. Keep product hand-tracking goals distinct from diagnostic controls.
3. Exercise first launch, spatial permission denial, grant after denial, focus loss, headset removal, resume and tracking recovery. Gate any spatially dependent action until alignment is valid. Avoid moving the user's tracked camera to fake registration.
4. Inspect the Android build log for native SQLite, managed stripping and shader variants. Add precise preservation rules only for reproduced stripping issues. Respect user data, device authorization and signing boundaries. Do not install, uninstall, clear app data or publish by default.

## Evidence

Report target and profile, compilation outcome, actual device checks and pending steps. An Editor simulation cannot establish physical alignment, stereo correctness or device performance. Consult the existing `Unity/.codex/skills/meta-xr-operator*` instructions when that tooling is available and appropriate.
