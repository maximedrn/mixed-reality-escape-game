# Test selection and execution

Choose rows with a realistic failure risk. Reuse coverage. Each additional test needs a unique observation.

| Trigger | Cheapest reliable check | Failing observation |
| --- | --- | --- |
| Change to the session guard | EditMode with invalid ID or repeated terminal transition | New state or second completion accepted |
| Resource path or startup | GameDatabaseTests on an isolated fresh file, then Android fresh fixture | Missing TextAsset or partial bootstrap |
| Migration or save | Real SQLite integration with a failing child insert and reopen | Parent row remains, history changes or upgrade re-seeds |
| Pose math | Synthetic rigid transform with nonzero origin and rotation | Known center maps to the wrong place |
| Playback or reset | PlayMode with enable/disable and one accepted capture | Duplicate sound, stale B error or hidden valid room |
| Renderer or HUD | Same two-eye viewpoint on Quest before and after | Missing eye, unreadable line, flicker, bad occlusion |
| Monster event ordering, if implemented | Fake time and an interrupted action | Stale strike or leaked player position |
| Profiling | Identical workload repeated across builds | Worse tails or a visual regression hidden by average FPS |

## Unity command examples

Run from the root with a matching licensed editor. Set `UNITY_EDITOR` to the actual executable and `RESULTS_DIR` to a fresh absolute scratch directory outside Assets. Use a clean project instance. Never close another user's Editor. Prefer the already open Test Runner when appropriate. For a POSIX shell, run one command at a time.

```sh
"${UNITY_EDITOR:?}" -batchmode -projectPath "$PWD/Unity" -runTests -testPlatform EditMode -testResults "${RESULTS_DIR:?}/edit.xml" -logFile "$RESULTS_DIR/edit.log"
"${UNITY_EDITOR:?}" -batchmode -projectPath "$PWD/Unity" -runTests -testPlatform PlayMode -testResults "${RESULTS_DIR:?}/play.xml" -logFile "$RESULTS_DIR/play.log"
```

Use a targeted `-testFilter` when useful. Verify XML exists for this run, inspect discovered, failed, inconclusive, skipped and passed counts and read the log for compile or import failures. Never use a graphics-disabled run to prove rendering or XR behavior.

## Quest acceptance route

1. Use an authorized test build and isolated data. Start with an uncalibrated room. Verify a meaningful response with spatial access denied, then with tracking enabled. Keep play suspended while alignment is invalid.
2. Show B alone and confirm it cannot align the room. Present A, interrupt the stable sequence, then acquire A alone. Check one acceptance cue, stable room placement and understandable progress in each eye.
3. Present B and inspect the residual. Moving B must not move the fitted room. Compare a known placement and a deliberate offset. Record measured readings without treating the target as achieved by default.
4. Check A/X reacquisition, B/Y reset, loss and recovery of tracking and focus, and re-entry. Confirm no duplicate listeners or growing memory.
5. Where a real playable flow exists, complete a supported outcome and reopen the saved data. Never invent a gameplay pass from calibration success.

Reference • [Unity 6.3 command-line test runner](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/test-framework-introduction/reference-command-line)
