# Review and measurement sheet

Use the smallest subset relevant to the task. Keep notes in the session unless an artifact is requested. Preserve evidence across context changes. Record comparisons only when conditions match.

## Coverage ledger

| Scope | Observable risk | Evidence before | Decision or change | Verification and result | Remaining dependency |
| --- | --- | --- | --- | --- | --- |
| Module, scene, shader, SQL, package or tool | Concrete failure | Path, line, test or capture | Fixed, reviewed unchanged, future scope or blocked | Command or observation | Exact missing capability |

## Performance capture

Record the branch and commit, local diff, editor and player build type, headset model and OS, API, quality and XR settings, actual refresh, capture tool and sample duration. Identify scene, route, visible objects and input sequence. Use repeated comparable captures. Separate transient loading from sustained performance. Keep player identities and room scans out of shared reports.

| Measurement | Before | After | Evidence location |
| --- | --- | --- | --- |
| CPU main and render thread p50/p95/p99 in ms | | | |
| App GPU p50/p95/p99 in ms | | | |
| Frame intervals, measured misses, reprojection and thermal state | | | |
| GC allocation, retained objects, peak memory and texture residency | | | |
| Draw calls, material switches, relevant passes and variant counts | | | |
| HUD visibility, input latency, audio, stereo and spatial residuals | | | |

Do not fill unavailable cells with zero. Use measured, estimated, not run or not applicable. A metric without a comparable baseline is an observation. A visually unacceptable speedup fails the review.

## Final handoff

1. State the branch, SHA and scope covered. List touched files grouped by behavior. Explain high-risk no-change decisions.
2. Summarize confirmation or rejection of the resource-key discrepancy, module dependencies, configuration ownership, serialization impact and migration safety.
3. Give executed checks, failures, skips, discovered test counts and evidence. Name checks that need Unity or a headset and the smallest reproducible next step.
4. Report material before/after differences and limitations. Include a focused rollback strategy that preserves user edits and existing databases. Avoid a blanket branch reset.
