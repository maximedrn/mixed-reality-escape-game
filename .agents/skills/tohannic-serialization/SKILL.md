---
name: tohannic-serialization
description: "Use for Tohannic when moving Unity folders, scripts, classes, packages, namespaces or serialized fields, or changing scenes, prefabs or importers."
---

# Unity asset and prefab integrity

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Trace the asset contract

Find the file and folder `.meta` GUIDs, MonoScript type, scene or prefab file IDs, nested overrides, UnityEvents, Animator bindings, animation property curves, Resources keys, shader property names and any managed references. Search the owning project for consumers. C# symbol references alone miss serialized data. Identify LFS pointers and encrypted files without opening secrets.

## Change with migration in mind

1. Prefer the Editor asset APIs or project workflow. For a filesystem move, carry the original asset and matching `.meta` together, including folder metadata for moved folders. Never duplicate a GUID, rewrite unrelated YAML or generate new metadata for an existing identity. Avoid saving an entire scene to reorder files.
2. Keep the script and MonoBehaviour class discoverable. Consider `FormerlySerializedAs` for field renames with compatible serialized shapes. For assembly or type changes check `MovedFrom` support and actual serialized references. For incompatible shapes use a tested staged migration with a rollback fixture. An attribute alone cannot repair UnityEvent methods or missing assets.
3. Check `QrCalibration.unity` bindings to tracker, viewpoint, room root, readout, confirmation and both marker centers. Inspect prefab variants and inactive children. Do not replace inspector-authored values by defaults in `Awake`.
4. Reimport selectively, reopen, inspect missing scripts and broken overrides, run the scene, then inspect the diff. Confirm references survive Editor restart or clean import when possible.

## Stop condition

If Unity is unavailable, preserve serialized surfaces and prefer safe changes behind existing components. Report which bindings are statically traced and which require the Editor.
