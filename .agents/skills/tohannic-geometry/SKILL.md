---
name: tohannic-geometry
description: "Use for Tohannic when processing ScanSpace or Blender geometry, optimizing LODs, bounds, meshes, colliders, occlusion, skinning or draw calls."
---

# Scans, meshes and LODs

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Preserve the physical contract

Review `docs/architecture.md`, `docs/environment/assets.md` and the importer. Record real dimensions, origin, handedness, forward and up axes, scale, pivots, door clearances and reference points. Keep fixed walls, floor and structural openings separate from movable tables and virtual clues. Do not decimate the sole registration reference or silently rescale the room to hide an error.

## Reduce cost by role

1. For a scan, keep a reversible source. Compare visual meshes, collision proxies and navigation geometry independently. Retain wall continuity, stairs or ledges if present, apertures and reachable surfaces. Check thin surfaces, normals, backfaces, duplicate faces and non-manifold scan artifacts.
2. Profile visible triangles, batches, material slots, vertices split by normals or UVs, skinned bones and bounds. Combine repeated pieces only where culling and material reuse benefit. Prefer room-local groups to merging a whole environment. Inspect duplicated memory from static batching.
3. Size LODs by screen coverage in stereo. Check transitions and depth silhouettes from typical head positions. Keep essential handles and clues legible. Test conservative occlusion with moving doors and a relocated room. A visual LOD must not change the authoritative hit surface.
4. Use collision primitives or simplified static proxies as appropriate. For moving bodies verify supported collider shapes, layers and tunneling. Check mesh readability requirements before disabling CPU copies for runtime mesh or NavMesh builds.

## Verify

