---
name: tohannic-audio
description: "Use for Tohannic when changing AudioSource playback, calibration beeps, accessibility cues, spatial sound, pooling or AI hearing."
---

# Audio cues and accessible feedback

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Trace the event

Identify the owner of the accepted calibration, pickup, impact, puzzle completion or monster action. Inspect the clip and `AudioSource` configuration, mixer, listener, distance curve and lifecycle. In `QrRoomCalibration` the acceptance branch calls `_confirmation.Play()`. Verify whether the clip itself contains the documented double beep before scheduling a second playback.

## Apply one semantic trigger

- Emit confirmation once per successful capture. Preserve visible confirmation with muted audio. Avoid restarting playback during repeated tracking updates. A fresh capture can legitimately confirm again. Define cancellation and stale callback handling on reset or scene unload.
- Separate a sound heard by the human from a typed AI noise stimulus. Calibration UI should not alert a monster by accident. Deduplicate multi-contact events by gameplay action and source. Suppress the monster's self-generated hearing loop.
- Choose spatial cues for locatable world events and stable feedback for system acknowledgments. Check occlusion or attenuation across a wall and in front of the player. Keep mix priorities and a bounded voice count. Profile decode, stream or preload behavior for the actual clip duration and reuse.
- If pooling sources, clear clip, pitch, loop, follow target and pending callbacks before reuse. Check for duplicate listeners after scene changes.

## Verify

Compare activation count, audible cue, visible alternative and AI event count across success, retry, reset, paused audio and rapid collisions. Include headset listening and audio-thread evidence where available.
