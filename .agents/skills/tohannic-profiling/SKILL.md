---
name: tohannic-profiling
description: "Use for Tohannic when investigating dropped frames, performance budgets, memory, thermal drift or comparing Unity and Quest captures."
---

# Quest frame and memory profiling

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Design a comparable capture

Read [the evidence sheet](../tohannic-refactor/references/evidence.md). Record device, build revision, scene, quality and graphics API, stereo path, render scale, refresh rate, capture tool and its overhead. Capture cold initialization separately from a repeatable warmed path and a longer run for thermal drift. Keep identical inputs, lighting, viewpoint, table arrangement and tracking conditions where possible. Record variability across repeated runs.

## Interpret the frame

1. Compute `1000 / measured Hz` in milliseconds. Examples at 72, 90 and 120 Hz are 13.89, 11.11 and 8.33 ms. Use these as sample intervals and keep the configured refresh rate unchanged during comparisons. Allow runtime and compositor headroom.
2. Use Unity Profiler Timeline and allocation call stacks on representative instrumented players. Confirm results with a release-like build and headset telemetry. Separate app CPU main thread, render thread, GPU, present wait, compositor and reprojection. Do not sum overlapping stages. A wait marker by itself does not identify a bottleneck.
3. For CPU pressure inspect sampling, physics, layout, path rebuilding and database startup. For GPU pressure compare an isolated render-scale change, overdraw, fragment work, shadow passes and bandwidth. For rising memory repeat scene entry and reset and compare snapshots.
4. Change one variable, repeat the same route and review appearance, timing, comfort and failure paths. Revert your own experiment if ineffective.

## Optional calculation

Normalize a copy of the export to one row per sampled frame with `frame_ms` and optional `cpu_ms,gpu_ms,gc_bytes`. Use paired measurements in milliseconds and bytes. Omit unavailable columns. Run `python3 .agents/skills/tohannic-profiling/scripts/frame_stats.py capture.csv --hz 90` with the actual rate. Report sample size and nearest-rank p50, p95, p99, max and budget exceedances. Frame interval exceedances are a proxy. Use device counters for actual missed frames. The script cannot identify throttling or stale compositor frames.
