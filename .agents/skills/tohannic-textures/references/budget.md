# Texture memory worksheet

Run from the repository root using the actual texture dimensions after import. The calculator estimates a single resource's raw payload, including complete levels only when `--mips` is supplied. It performs no asset conversion.

```sh
python3 .agents/skills/tohannic-textures/scripts/texture_budget.py astc-6x6 2048 2048 --mips
python3 .agents/skills/tohannic-textures/scripts/texture_budget.py rgba32 256 256 --layers 16 --mips
python3 .agents/skills/tohannic-textures/scripts/texture_budget.py r8 128 128 --depth 128 --mips
```

| Example | Base level | Full chain behavior |
| --- | --- | --- |
| 2048² ASTC 6×6 | 342 × 342 blocks × 16 bytes = 1,871,424 bytes | Round up incomplete blocks at every level |
| 256² RGBA32 array, 16 layers | 4 MiB | Width and height halve, layer count stays fixed |
| 128³ R8 volume | 2 MiB | Width, height and depth halve, total 2,396,745 bytes |
| 128³ RGBA32 volume | 8 MiB | Four times the corresponding single-channel data |

An uncompressed level uses width × height × depth × layers × bytes per texel. For a block format, round the number of blocks up along each supported dimension. The helper handles square 2D ASTC blocks, ETC2 RGBA8 and selected uncompressed formats. It deliberately rejects compressed volumes. Verify actual platform support, compression fallback and hardware filtering before selecting any format.

Budget CPU-readable copies, staging and decompression memory, array or atlas duplication, upload spikes, driver padding, mip residency and format fallback from real captures. A streaming resource may retain fewer levels. Do not infer measured memory or FPS from these estimates.

For each proposed change record the asset and consumer, original platform override, actual runtime format, loaded dimensions, data semantics, expected savings, observed peak and visual acceptance at normal and close-up distances.

References • [Texture importer](https://docs.unity3d.com/6000.3/Documentation/Manual/class-TextureImporter.html) · [Compression formats](https://docs.unity3d.com/6000.3/Documentation/Manual/texture-compression-formats.html) · [Volume preview](https://docs.unity.com/en-us/engine/6000.3/manual/materials-and-shaders/textures/class-texture3d/preview)
