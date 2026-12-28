---
name: tohannic-navigation
description: "Use for Tohannic when building or debugging navigation surfaces, triangulation, A*, portals, path smoothing, door clearance or replanning."
---

# NavMesh and custom A*

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Respect the navigation design

Read `docs/monster/ai/navigation.md`. The planned pipeline uses Unity to obtain a navigable surface and game-owned A* to choose a route. Inspect what is implemented before applying it. Keep navigation inputs restricted to the calibrated room, the current static furniture layout and an estimated destination. Never direct the player by moving the tracked camera.

## Validate each boundary

1. Build after room alignment and table placement. Check agent radius, height, step, slope, layers, door clearances and walkable areas. Track a layout version. Rebuild only for a meaningful layout change. Verify the scene contains only intended surfaces when using `NavMesh.CalculateTriangulation`.
2. Reject degenerate triangles. Construct shared-edge adjacency with a bounded coordinate tolerance and actual traversability checks. Avoid joining through walls, across floors or at a single corner. Keep portal endpoints and direction. Project endpoints to valid surfaces with bounded distance and a failure result.
3. Use centroid-distance edge cost and Euclidean centroid distance to the goal triangle for the documented graph. Maintain best known cost and predecessor, deterministic tie-breaking and stale queue rejection. Re-evaluate admissibility if adding discounted links. Return explicit unreachable outcomes.
4. Reconstruct the triangle corridor and validate every smoothed segment for clearance. Invalidate outdated paths when layout or intent changes. Avoid per-frame rebuilds and repeated allocation. Reconcile turning, limping and door posture with actual displacement.

## Verify

Compare small graphs to Dijkstra for cost. Include same-triangle, disconnected room, narrow doorway and a moved table where relevant. Report graph size, build time, search expansions, replan frequency and traversal evidence. Graph optimality alone cannot prove physical clearance.
