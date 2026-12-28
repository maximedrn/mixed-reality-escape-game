---
name: tohannic-textures
description: "Use for Tohannic when changing texture import settings, PBR maps, atlas layouts, ASTC compression, mipmaps, Texture2DArray or Texture3D volumes."
---

# 3D textures and material maps

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Identify the resource

Distinguish a 2D texture sampled on a 3D model, a cubemap, an array of independent slices and a true `Texture3D`. List the shader sampler, channel semantics, source dimensions, platform override, actual runtime format and residency. No volume is required merely because the game is 3D.

## Optimize for the viewed surface

- Inspect the scanned wall at eye distance and small puzzle markings at intended reading distance. Set max size and texel density per use. Validate mesh UV seams, tangent space, normal orientation, tiling and atlas gutter bleed through lower mips.
- Import color data with the appropriate sRGB interpretation. Treat masks, packed material channels, heights, density and LUT data as data. Check normal-map importer and channel swizzles against the real shader. Pack only maps with compatible resolutions, UVs and sampling.
- Compare Android formats and fallback behavior on the installed player. Test ASTC block sizes on real gradients, glyph edges and stone. Use mipmaps for receding surfaces when appropriate. Verify anisotropy at shallow angles, alpha halos and texture streaming behavior. Keep CPU read/write only for demonstrated consumers.
- For a volume confirm size limits, format and filtering support, axis order, wrap/clamp and depth interpolation. A lookup table can require exact texel centers and no mips. For ray marching, bound samples, early-out where appropriate and inspect per-eye artifacts. A 2D array does not interpolate between layers automatically.
- Measure imported GPU memory, CPU copies, transient uploads, sampling cost and peak residency separately. Source image size and APK compression cannot establish those values.

## Budget

Use [the texture worksheet](references/budget.md) and its read-only calculator. Validate any saving using runtime memory and visual comparison at equivalent viewpoints. Never reimport every texture with one preset.
