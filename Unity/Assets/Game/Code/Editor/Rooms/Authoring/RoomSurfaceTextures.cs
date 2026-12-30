namespace Project.Editor
{
    using System;
    using System.IO;
    using Project.Editor.Constants;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.RoomSurfaceTexturesConstants;

    /// <summary>Manages room surface textures data and behavior.</summary>
    internal static class RoomSurfaceTextures
    {
        /// <summary>Computes stone.</summary>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        internal static (Texture2D Color, Texture2D Normal) Stone()
        {
            const int cells = StoneCells;
            Vector2[,] sites = new Vector2[cells, cells];
            float[,] shades = new float[cells, cells];
            for (int y = 0; y < cells; y++)
            {
                for (int x = 0; x < cells; x++)
                {
                    float pointY =
                        StoneSitesXY
                        + (
                            (Hash(x, y, StoneSitesXY4) - StoneSitesXY)
                            * StoneSitesXY3
                        );
                    sites[x, y] = new Vector2(
                        StoneSitesXY
                            + (
                                (Hash(x, y, StoneSitesXY2) - StoneSitesXY)
                                * StoneSitesXY3
                            ),
                        pointY
                    );
                    shades[x, y] = Hash(x, y, StoneShadesXY);
                }
            }

            return Surface(
                RoomSurfaceTexturesConstants.Stone,
                StoneSurfaceArgument2,
                StoneSurfaceArgument3,
                (u, v) =>
                {
                    Vector2 p = new(u * cells, v * cells);
                    int x = Mathf.FloorToInt(p.x);
                    int y = Mathf.FloorToInt(p.y);
                    (Vector2 closest, int nearestX, int nearestY) =
                        NearestStoneSite(p, x, y, cells, sites);

                    float edge = StoneEdgeDistance(
                        p,
                        x,
                        y,
                        cells,
                        sites,
                        closest
                    );

                    float chips =
                        (
                            PeriodicNoise(u, v, StoneChips, StoneChips2)
                            - StoneSitesXY
                        ) * StoneChips3;
                    float bevel = Mathf.Clamp01(
                        (edge + chips - StoneBevel) / StoneBevel2
                    );
                    float shade = shades[nearestX, nearestY];
                    Color face = Color.Lerp(
                        new Color(StoneFace, StoneFace2, StoneFace3),
                        new Color(StoneFace4, StoneFace5, StoneFace6),
                        shade
                    );
                    float grain = PeriodicNoise(u, v, StoneGrain, StoneGrain2);
                    float wear =
                        StoneWear
                        + (
                            StoneWear2
                            * PeriodicNoise(u, v, StoneWear3, StoneGrain2)
                        )
                        + (grain * StoneSurfaceArgument3);
                    Color color = Color.Lerp(
                        new Color(StoneColor, StoneColor2, StoneColor3),
                        face * wear,
                        bevel
                    );
                    color *= 1f + (StoneWear2 * Mathf.Sin(bevel * Mathf.PI));
                    float surface =
                        StoneSurface
                        + (
                            StoneSurfaceArgument3
                            * PeriodicNoise(u, v, StoneSurface2, StoneSurface3)
                        )
                        + (StoneSurface4 * grain);
                    return (color, bevel * surface);
                },
                true
            );
        }

        /// <summary>Computes flagstones.</summary>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        internal static (Texture2D Color, Texture2D Normal) Flagstones() =>
            Surface(
                RoomSurfaceTexturesConstants.Flagstones,
                FlagstonesSurfaceArgument2,
                FlagstonesSurfaceArgument3,
                (u, v) =>
                {
                    const int cells = StoneCells;
                    float x =
                        (u * cells)
                        + (StoneChips3 * Mathf.Sin(v * Mathf.PI * FlagstonesX));
                    float y =
                        (v * cells)
                        + (FlagstonesY * Mathf.Sin(u * Mathf.PI * FlagstonesX));
                    int column = Mathf.FloorToInt(x);
                    int row = Mathf.FloorToInt(y);
                    float fx = Mathf.Repeat(x, 1f);
                    float fy = Mathf.Repeat(y, 1f);
                    float edge = Mathf.Min(
                        Mathf.Min(fx, 1f - fx),
                        Mathf.Min(fy, 1f - fy)
                    );
                    edge +=
                        (
                            PeriodicNoise(u, v, FlagstonesEdge, FlagstonesEdge2)
                            - StoneSitesXY
                        ) * FlagstonesEdge3;
                    float bevel = Mathf.Clamp01(
                        (edge - FlagstonesBevel) / FlagstonesBevel2
                    );
                    float tone = Hash(
                        (column + cells) % cells,
                        (row + cells) % cells,
                        FlagstonesTone
                    );
                    Color tile = Color.Lerp(
                        new Color(FlagstonesTile, FlagstonesTile2, StoneFace2),
                        new Color(
                            FlagstonesTile3,
                            FlagstonesTile4,
                            FlagstonesTile5
                        ),
                        tone
                    );
                    float grain = PeriodicNoise(u, v, StoneGrain, StoneWear3);
                    tile *=
                        FlagstonesTile6
                        + (
                            FlagstonesTile7
                            * PeriodicNoise(u, v, StoneWear3, FlagstonesTile8)
                        )
                        + (FlagstonesTile9 * grain);
                    return (
                        Color.Lerp(
                            new Color(
                                FlagstonesLerpArgument1,
                                StoneColor,
                                StoneColor2
                            ),
                            tile,
                            bevel
                        )
                            * (
                                1f
                                + (
                                    FlagstonesLerpArgument1
                                    * Mathf.Sin(bevel * Mathf.PI)
                                )
                            ),
                        bevel
                            * (
                                FlagstonesSurface
                                + (
                                    FlagstonesSurface2
                                    * PeriodicNoise(
                                        u,
                                        v,
                                        FlagstonesPeriodicNoiseArgument3,
                                        FlagstonesPeriodicNoiseArgument4
                                    )
                                )
                                + (FlagstonesSurface3 * grain)
                            )
                    );
                },
                true
            );

        /// <summary>Computes wood.</summary>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        internal static (Texture2D Color, Texture2D Normal) Wood() =>
            Surface(
                RoomSurfaceTexturesConstants.Wood,
                WoodSurfaceArgument2,
                WoodSurfaceArgument3,
                (u, v) =>
                {
                    float grain = Mathf.Sin(
                        (
                            (u * WoodGrain)
                            + (
                                WoodGrain2
                                * Mathf.Sin(v * Mathf.PI * FlagstonesX)
                            )
                            + (
                                WoodGrain3
                                * PeriodicNoise(u, v, WoodGrain4, WoodGrain5)
                            )
                        )
                            * Mathf.PI
                            * WoodGrain6
                    );
                    float plank = Mathf.Repeat(u * FlagstonesX, 1f);
                    float seam = Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.InverseLerp(
                            WoodSeam,
                            StoneSurfaceArgument3,
                            Mathf.Min(plank, 1f - plank)
                        )
                    );
                    float variation = Hash(
                        Mathf.FloorToInt(u * FlagstonesX) % WoodGrain4,
                        0,
                        StoneSitesXY4
                    );
                    Color color = Color.Lerp(
                        new Color(WoodColor, WoodColor2, WoodColor3),
                        new Color(WoodColor4, WoodColor5, WoodColor6),
                        variation
                    );
                    color *=
                        WoodColor7
                        + (grain * StoneColor3)
                        + (
                            WoodColor8
                            * PeriodicNoise(u, v, WoodColor9, WoodColor10)
                        );
                    return (
                        Color.Lerp(
                            new Color(
                                WoodColor8,
                                WoodColor3,
                                WoodLerpArgument3
                            ),
                            color,
                            seam
                        ),
                        seam * (WoodSurface + (WoodSurface2 * grain))
                    );
                }
            );

        /// <summary>Computes fabric.</summary>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        internal static (Texture2D Color, Texture2D Normal) Fabric() =>
            Surface(
                RoomSurfaceTexturesConstants.Fabric,
                FabricSurfaceArgument2,
                FabricSurfaceArgument3,
                (u, v) =>
                {
                    float weave =
                        Mathf.Sin(u * Mathf.PI * FabricWeave)
                        * Mathf.Sin(v * Mathf.PI * FabricWeave);
                    Color color =
                        new Color(FabricColor, StoneFace2, FabricColor2)
                        * (WoodColor7 + (weave * FabricColor3));
                    return (color, StoneSitesXY + (weave * StoneSitesXY));
                }
            );

        /// <summary>Computes timber.</summary>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        internal static (Texture2D Color, Texture2D Normal) Timber() =>
            Surface(
                WeatheredTimber,
                TimberSurfaceArgument2,
                TimberSurfaceArgument3,
                (u, v) =>
                {
                    float warp =
                        (
                            PeriodicNoise(u, v, TimberWarp, TimberWarp2)
                            - StoneSitesXY
                        ) * TimberWarp3;
                    float fibre = Mathf.Sin(
                        (u + warp) * WoodGrain * Mathf.PI * WoodGrain6
                    );
                    float split = Mathf.Pow(Mathf.Max(0f, -fibre), FlagstonesX);
                    float age = PeriodicNoise(
                        u,
                        v,
                        TimberAge,
                        FlagstonesPeriodicNoiseArgument3
                    );
                    Color color = Color.Lerp(
                        new Color(
                            FlagstonesLerpArgument1,
                            StoneColor3,
                            TimberColor
                        ),
                        new Color(
                            TimberColor2,
                            TimberColor3,
                            FlagstonesLerpArgument1
                        ),
                        age
                    );
                    color *=
                        TimberColor4
                        + (fibre * StoneColor)
                        - (split * WoodColor);
                    return (
                        color,
                        StoneSitesXY3
                            + (fibre * TimberSurface)
                            - (split * FlagstonesTile7)
                    );
                }
            );

        /// <summary>Computes dark opening.</summary>
        /// <returns>The resulting texture 2 d.</returns>
        internal static Texture2D DarkOpening() =>
            Image(
                BlackenedGothicOpening,
                DarkOpeningImageArgument2,
                false,
                false,
                (u, v) =>
                {
                    float edge =
                        Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
                    float fog =
                        (
                            PeriodicNoise(u, v, TimberWarp, DarkOpeningFog)
                            * FabricSurfaceArgument2
                        )
                        + (
                            PeriodicNoise(u, v, StoneSitesXY2, DarkOpeningFog2)
                            * DarkOpeningFog3
                        );
                    return Color.Lerp(
                        new Color(
                            DarkOpeningLerpArgument1,
                            FlagstonesBevel,
                            DarkOpeningLerpArgument3
                        ),
                        new Color(
                            DarkOpeningLerpArgument12,
                            DarkOpeningLerpArgument2,
                            WoodColor2
                        ),
                        edge * fog
                    );
                }
            );

        /// <summary>Computes grille cookie.</summary>
        /// <returns>The resulting texture 2 d.</returns>
        internal static Texture2D GrilleCookie() =>
            Image(
                GrilleMoonlightCookie,
                GrilleCookieImageArgument2,
                false,
                true,
                (u, v) =>
                {
                    float border = Mathf.Min(
                        Mathf.Min(u, 1f - u),
                        Mathf.Min(v, 1f - v)
                    );
                    float fade = Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.InverseLerp(0f, GrilleCookieFade, border)
                    );
                    float bar = Mathf.Abs(
                        Mathf.Repeat(u * GrilleCookieBar, 1f) - StoneSitesXY
                    );
                    float transmission = Mathf.SmoothStep(
                        TimberWarp3,
                        WoodColor8,
                        bar
                    );
                    float value =
                        fade
                        * Mathf.Lerp(FlagstonesLerpArgument1, 1f, transmission);
                    return new Color(value, value, value);
                }
            );

        /// <summary>Computes dirty fog.</summary>
        /// <returns>The resulting texture 2 d.</returns>
        internal static Texture2D DirtyFog() =>
            Image(
                DirtyFogSprite,
                DarkOpeningImageArgument2,
                false,
                false,
                (u, v) =>
                {
                    float x = (WoodGrain6 * u) - 1f;
                    float y = (WoodGrain6 * v) - 1f;
                    float edge = Mathf.Clamp01(
                        1f - Mathf.Sqrt((x * x) + (y * y))
                    );
                    float cloud =
                        (
                            FlagstonesTile4
                            * PeriodicNoise(u, v, TimberWarp, StoneChips2)
                        )
                        + (
                            WoodColor
                            * PeriodicNoise(u, v, TimberAge, StoneShadesXY)
                        )
                        + (
                            StoneColor
                            * PeriodicNoise(u, v, DirtyFogCloud, DirtyFogCloud2)
                        );
                    float opacity =
                        Mathf.Pow(edge, DirtyFogOpacity)
                        * Mathf.SmoothStep(WoodColor8, DirtyFogOpacity2, cloud);
                    float colorG =
                        DirtyFogImageArgument2
                        + (cloud * DirtyFogImageArgument22);
                    float colorB =
                        DirtyFogImageArgument3 + (cloud * FabricColor2);
                    return new Color(
                        DirtyFogImageArgument1 + (cloud * FlagstonesTile7),
                        colorG,
                        colorB,
                        opacity
                    );
                }
            );

        /// <summary>Computes dust mote.</summary>
        /// <returns>The resulting texture 2 d.</returns>
        internal static Texture2D DustMote() =>
            Image(
                DustMoteSprite,
                DarkOpeningFog2,
                false,
                false,
                (u, v) =>
                {
                    float x = ((WoodGrain6 * u) - 1f) * DirtyFogOpacity;
                    float y = (WoodGrain6 * v) - 1f;
                    float opacity = Mathf.Clamp01(
                        Mathf.Exp(-((x * x) + (y * y)) * DustMoteOpacity)
                            - DustMoteOpacity2
                    );
                    return new Color(
                        1f,
                        TimberColor4,
                        DirtyFogImageArgument1,
                        opacity
                    );
                }
            );

        // Sixteen stone faces share a single atlas; the joints and bevels are
        // geometry.

        /// <summary>Computes masonry.</summary>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        internal static (Texture2D Color, Texture2D Normal) Masonry() =>
            Surface(
                MasonryFaces,
                FabricSurfaceArgument2,
                WoodSurfaceArgument3,
                (u, v) =>
                {
                    int column = Mathf.Min(
                        MasonryColumn,
                        (int)(u * MasonryColumn2)
                    );
                    int row = Mathf.Min(
                        MasonryColumn,
                        (int)(v * MasonryColumn2)
                    );
                    float x = Mathf.Repeat(u * MasonryColumn2, 1f);
                    float y = Mathf.Repeat(v * MasonryColumn2, 1f);
                    float tone = (column + (row * StoneCells)) / MasonryTone;
                    int seed = column + (row * StoneCells) + FlagstonesTone;
                    float cloud = PeriodicNoise(x, y, TimberWarp, seed);
                    float pits = PeriodicNoise(
                        x,
                        y,
                        StoneChips2,
                        seed + FlagstonesEdge
                    );
                    float grain = PeriodicNoise(
                        x,
                        y,
                        StoneShadesXY,
                        seed + StoneSurface3
                    );
                    Color stone = Color.Lerp(
                        new Color(FlagstonesTile, FlagstonesTile2, WoodColor5),
                        new Color(MasonryStone, MasonryStone2, MasonryStone3),
                        tone
                    );
                    stone *=
                        StoneWear
                        + (MasonryStone4 * cloud)
                        + (WoodGrain2 * pits)
                        + (MasonryStone5 * grain);
                    return (
                        stone,
                        StoneSitesXY
                            + (MasonrySurface * cloud)
                            + (MasonryStone4 * pits)
                            + (WoodGrain2 * grain)
                    );
                }
            );

        /// <summary>Computes detail maps.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>
        /// The resulting (texture 2 d height, texture 2 d occlusion).
        /// </returns>
        internal static (Texture2D Height, Texture2D Occlusion) DetailMaps(
            string name
        ) =>
            (
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    ArtAssetPaths.RoomSurface(name, Height)
                ),
                AssetDatabase.LoadAssetAtPath<Texture2D>(
                    ArtAssetPaths.RoomSurface(name, Occlusion)
                )
            );

        /// <summary>Computes surface.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="period">The period.</param>
        /// <param name="relief">The relief.</param>
        /// <param name="sample">The sample.</param>
        /// <param name="detail">Whether to use detail.</param>
        /// <returns>
        /// The resulting (texture 2 d color, texture 2 d normal).
        /// </returns>
        private static (Texture2D Color, Texture2D Normal) Surface(
            string name,
            float period,
            float relief,
            Func<float, float, (Color Color, float Height)> sample,
            bool detail = false
        )
        {
            string colorPath = ArtAssetPaths.RoomSurface(name, BaseColor);
            string normalPath = ArtAssetPaths.RoomSurface(name, Normal);
            Texture2D existingColor = AssetDatabase.LoadAssetAtPath<Texture2D>(
                colorPath
            );
            Texture2D existingNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(
                normalPath
            );
            string heightPath = ArtAssetPaths.RoomSurface(name, Height);
            string aoPath = ArtAssetPaths.RoomSurface(name, Occlusion);
            if (
                existingColor
                && existingNormal
                && (
                    !detail
                    || (
                        AssetDatabase.LoadAssetAtPath<Texture2D>(heightPath)
                        && AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath)
                    )
                )
            )
            {
                return (existingColor, existingNormal);
            }

            int resolution = detail
                ? SurfaceResolution
                : RoomSurfaceTexturesConstants.Resolution;
            Color32[] colors = new Color32[resolution * resolution];
            float[] heights = new float[colors.Length];
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    (Color color, float height) = sample(
                        (x + StoneSitesXY) / resolution,
                        (y + StoneSitesXY) / resolution
                    );
                    colors[(y * resolution) + x] = color;
                    heights[(y * resolution) + x] = height;
                }
            }

            Color32[] normals = new Color32[colors.Length];
            float strength = relief * resolution / (WoodGrain6 * period);
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float dx =
                        heights[
                            (y * resolution)
                                + ((x + resolution - 1) % resolution)
                        ] - heights[(y * resolution) + ((x + 1) % resolution)];
                    float dy =
                        heights[
                            (((y + resolution - 1) % resolution) * resolution)
                                + x
                        ] - heights[(((y + 1) % resolution) * resolution) + x];
                    Vector3 normal = new Vector3(
                        dx * strength,
                        dy * strength,
                        1f
                    ).normalized;
                    float colorG2 = StoneSitesXY + (normal.y * StoneSitesXY);
                    float colorB2 = StoneSitesXY + (normal.z * StoneSitesXY);
                    normals[(y * resolution) + x] = new Color(
                        StoneSitesXY + (normal.x * StoneSitesXY),
                        colorG2,
                        colorB2
                    );
                }
            }

            if (detail)
            {
                Color32[] heightPixels = new Color32[heights.Length];
                Color32[] occlusionPixels = new Color32[heights.Length];
                for (int index = 0; index < heights.Length; index++)
                {
                    float h = Mathf.Clamp01(heights[index]);
                    float ao = Mathf.Lerp(
                        FabricColor2,
                        1f,
                        Mathf.SmoothStep(0f, 1f, h)
                    );
                    heightPixels[index] = new Color(h, h, h);
                    occlusionPixels[index] = new Color(ao, ao, ao);
                }

                WriteTexture(
                    heightPath,
                    resolution,
                    heightPixels,
                    false,
                    true,
                    true
                );
                WriteTexture(
                    aoPath,
                    resolution,
                    occlusionPixels,
                    false,
                    true,
                    true
                );
            }

            return (
                WriteTexture(colorPath, resolution, colors, false, true, false),
                WriteTexture(normalPath, resolution, normals, true, true, true)
            );
        }

        /// <summary>Computes image.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="resolution">The resolution.</param>
        /// <param name="repeat">Whether to use repeat.</param>
        /// <param name="linear">Whether to use linear.</param>
        /// <param name="sample">The sample.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D Image(
            string name,
            int resolution,
            bool repeat,
            bool linear,
            Func<float, float, Color> sample
        )
        {
            string path = ArtAssetPaths.RoomImage(name);
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing)
            {
                return existing;
            }

            Color32[] colors = new Color32[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    colors[(y * resolution) + x] = sample(
                        (x + StoneSitesXY) / resolution,
                        (y + StoneSitesXY) / resolution
                    );
                }
            }

            return WriteTexture(
                path,
                resolution,
                colors,
                false,
                repeat,
                linear
            );
        }

        /// <summary>Writes texture.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <param name="resolution">The resolution.</param>
        /// <param name="pixels">The pixels.</param>
        /// <param name="normal">Whether to use normal.</param>
        /// <param name="repeat">Whether to use repeat.</param>
        /// <param name="linear">Whether to use linear.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D WriteTexture(
            string path,
            int resolution,
            Color32[] pixels,
            bool normal,
            bool repeat,
            bool linear
        )
        {
            ArtAssetPaths.EnsureParent(path);
            Texture2D texture = new Texture2D(
                resolution,
                resolution,
                TextureFormat.RGBA32,
                false,
                linear
            );
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(
                path,
                ImportAssetOptions.ForceSynchronousImport
            );

            AssetImporter assetImporter = AssetImporter.GetAtPath(path);
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = normal
                ? TextureImporterType.NormalMap
                : TextureImporterType.Default;
            importer.sRGBTexture = !linear && !normal;
            importer.wrapMode = repeat
                ? TextureWrapMode.Repeat
                : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = repeat;
            importer.anisoLevel = repeat ? StoneCells : 1;
            importer.textureCompression =
                TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Computes periodic noise.</summary>
        /// <param name="u">The horizontal parameter.</param>
        /// <param name="v">The vertical parameter.</param>
        /// <param name="cells">The cells.</param>
        /// <param name="seed">The seed.</param>
        /// <returns>The resulting float.</returns>
        private static float PeriodicNoise(
            float u,
            float v,
            int cells,
            int seed
        )
        {
            float x = Mathf.Repeat(u, 1f) * cells;
            float y = Mathf.Repeat(v, 1f) * cells;
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0f, 1f, x - ix);
            float fy = Mathf.SmoothStep(0f, 1f, y - iy);
            int nx = (ix + 1) % cells;
            int ny = (iy + 1) % cells;
            return Mathf.Lerp(
                Mathf.Lerp(Hash(ix, iy, seed), Hash(nx, iy, seed), fx),
                Mathf.Lerp(Hash(ix, ny, seed), Hash(nx, ny, seed), fx),
                fy
            );
        }

        /// <summary>Computes a hash.</summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <param name="seed">The seed.</param>
        /// <returns>The resulting float.</returns>
        private static float Hash(int x, int y, int seed)
        {
            uint hash = unchecked(
                (uint)((x * HashHash) + (y * HashHash2) + (seed * HashHash3))
            );
            hash = unchecked((hash ^ (hash >> StoneSitesXY2)) * HashHash4);
            return ((hash ^ (hash >> WoodColor9)) & HashValue) / HashValue2;
        }

        /// <summary>
        /// Finds the nearest periodic Voronoi generating point.
        /// </summary>
        /// <param name="p">The p.</param>
        /// <param name="x">The x.</param>
        /// <param name="y">The y.</param>
        /// <param name="cells">The cells.</param>
        /// <param name="sites">The sites.</param>
        /// <returns>
        /// The generating point and its periodic cell indices.
        /// </returns>
        private static (
            Vector2 Closest,
            int NearestX,
            int NearestY
        ) NearestStoneSite(Vector2 p, int x, int y, int cells, Vector2[,] sites)
        {
            float nearest = float.PositiveInfinity;
            Vector2 closest = default;
            int nearestX = 0;
            int nearestY = 0;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int sx = (x + dx + cells) % cells;
                    int sy = (y + dy + cells) % cells;
                    Vector2 site = new Vector2(x + dx, y + dy) + sites[sx, sy];
                    float distance = (site - p).sqrMagnitude;
                    if (distance >= nearest)
                    {
                        continue;
                    }

                    nearest = distance;
                    closest = site;
                    nearestX = sx;
                    nearestY = sy;
                }
            }

            return (closest, nearestX, nearestY);
        }

        /// <summary>
        /// Computes the distance to the nearest Voronoi cell boundary.
        /// </summary>
        /// <param name="p">The p.</param>
        /// <param name="x">The x.</param>
        /// <param name="y">The y.</param>
        /// <param name="cells">The cells.</param>
        /// <param name="sites">The sites.</param>
        /// <param name="closest">The closest.</param>
        /// <returns>The distance to the nearest stone boundary.</returns>
        private static float StoneEdgeDistance(
            Vector2 p,
            int x,
            int y,
            int cells,
            Vector2[,] sites,
            Vector2 closest
        )
        {
            float edge = float.PositiveInfinity;
            for (int dy = -StoneDy; dy <= StoneDy; dy++)
            {
                for (int dx = -StoneDy; dx <= StoneDy; dx++)
                {
                    Vector2 site =
                        new Vector2(x + dx, y + dy)
                        + sites[
                            (x + dx + cells) % cells,
                            (y + dy + cells) % cells
                        ];
                    Vector2 delta = site - closest;
                    if (delta.sqrMagnitude < StoneSurfaceArgument4)
                    {
                        continue;
                    }

                    edge = Mathf.Min(
                        edge,
                        Vector2.Dot(
                            ((site + closest) * StoneSitesXY) - p,
                            delta.normalized
                        )
                    );
                }
            }

            return edge;
        }
    }
}
