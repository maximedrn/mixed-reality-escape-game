---
name: tohannic-shaders
description: "Use for Tohannic when optimizing HLSL, ShaderLab, Shader Graph, XR eye rendering, overdraw, material passes, SRP Batcher or variant stripping."
---

# URP shaders and XR rendering

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Identify what renders

Start at the active scene renderer, material GUID, shader or graph, keywords, pass and actual draw call. Inspect the effective renderer and authored shaders under `Unity/Assets/_Game/Art/Shaders`. Follow [the shader audit](references/pass-audit.md).

## Inspect performance and correctness

1. Use Frame Debugger or a compatible GPU capture. Count pass invocations, covered pixels, expensive samples, interpolators, branches, transparency layers and shadow casters. Isolate geometry, fragment cost and bandwidth by controlled comparisons.
2. Verify instancing and stereo macros at each relevant vertex and fragment boundary. Test both eyes, multiview or single-pass mode actually in use, depth and screen-space texture indexing. Preserve fog, normals, lighting, shadow bias and alpha. Check target graphics API compiler output.
3. Remove repeated work only with visual parity. Consider cheaper precision for proven-safe color intermediates. Keep position, UV or depth math precise where required. Compare unlit, baked or vertex alternatives on appropriate surfaces. Do not strip required shadows or change every material for a benchmark.
4. Inventory effective keyword combinations. Prefer local material features when appropriate. Keep dynamically enabled states, fallbacks and relevant profiles reachable in player builds. Verify SRP Batcher constant buffer layout and distinguish it from GPU instancing. Avoid material cloning in interaction loops.
5. Evaluate first-use compilation, variant count, build size and runtime GPU cost separately. Verify a cold build on the target before accepting stripping or prewarming changes.

## Exit

Provide the actual affected material and pass, before/after timings or a clearly labeled hypothesis, and visual checks for both eyes. Leave speculative shader rewrites unimplemented.
