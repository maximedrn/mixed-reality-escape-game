---
name: tohannic-sessions
description: "Use for Tohannic when modifying GameFlow, session transitions, pause policy, clocks, outcomes, player statistics, leaderboard ranking or save retries."
---

# Game flow and leaderboard

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Reconstruct the current lifecycle

Read `GameState`, `GameSession`, `SessionId`, `SessionService`, `SessionServiceTests` and the database views. The reference transitions are `Ready → Playing → Won` or `Lost` from `Playing`. Both outcomes are terminal. Preserve invalid-ID and invalid-transition results. Treat loading, calibration and permission as prerequisites or presentation state unless an explicit domain change is requested.

## Keep a single owner

- Start elapsed time on entry to Playing after calibration. Use a monotonic clock for duration and Unix UTC milliseconds for persisted timestamps. Decide pause behavior from current requirements. Make time injectable where it enables a deterministic test.
- Bind player, room, version, ruleset and layout once. Resolve competing win and loss signals by the specified precedence. If precedence is undecided, preserve current ordering and raise the product question separately. Reject late events from a prior session.
- Use one final snapshot for `SaveSessionAsync`. Keep pending, committed and failed saves distinguishable from gameplay results. On retry reconcile by stable session ID. Never double-count a completed session or overwrite a different one.
- Review `leaderboard_entries` and `player_ruleset_stats` before changing queries. Preserve eligibility and best qualifying win per player within the leaderboard scope. Apply duration, finish time and ID tie-breaking consistently. Keep losses in overall stats. Respect display limits after ranking.

## Verify

Cover an illegal transition, a valid completion, delayed duplicate callback and one relevant query edge such as a tie or ineligible layout. Reopen using a fresh connection to verify durability. Do not build a new high-score UI as a side effect of refactoring state.
