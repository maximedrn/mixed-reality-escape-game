---
name: tohannic-runtime
description: "Use for Tohannic when optimizing C# Update loops, allocations, collections, async jobs, cancellation, lifecycle, pooling or native memory."
---

# C# runtime and memory

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Follow one frame

Use [profiling](../tohannic-profiling/SKILL.md) to select a marker and scenario. Trace `Awake`, enable, `Update`, physics, `LateUpdate`, callbacks, async completion and teardown. Attribute self time, call count, GC allocation and object retention separately. Keep fast input edges separate from slower sampling.

## Target the measured cause

- `QrRoomCalibration.LateUpdate` polls buttons before an unscaled sampling gate. Moving the input check behind that gate can lose brief button presses. The MRUK list is already reused. Verify the SDK fill/clear contract before changing list ownership. Measure string formatting in `UpdateReadout` at sample cadence.
- Cache stable components or indexes with invalidation on rebind. Replace LINQ, boxing, closures, repeated interpolation, repeated scene searches or material instances in high-frequency code only after attributing cost. Check collection growth and worst-case overflow in non-allocating physics queries.
- Pool frequently churned objects only with reset rules for listeners, transforms, velocities, owner IDs, colliders and visual state. Cap retained objects and measure peak memory. Release native buffers, runtime meshes, materials and temporary render targets at the correct lifecycle point.
- Pair subscribe/unsubscribe and start/stop once per owner. Cancel or invalidate stale work on reset, scene unload and re-entry. Observe exceptions. Snapshot Unity values on the main thread, run only safe data work elsewhere and revalidate the session before applying results on the main thread.
- Introduce jobs, Burst or a custom scheduler only if data layout, measured throughput and current packages justify them.

## Evidence

Compare identical captures and repeated reset cycles. Report allocation per event and per steady-state frame, tail timings, retained objects, and interaction latency. Preserve behavior if device evidence is unavailable.
