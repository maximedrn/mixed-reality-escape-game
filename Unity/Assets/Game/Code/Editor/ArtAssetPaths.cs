namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using UnityEditor;
    using static Project.Editor.Constants.ArtAssetPathsConstants;

    /// <summary>
    /// File layout shared by the room, furniture and grimoire asset generators.
    /// </summary>
    internal static class ArtAssetPaths
    {
        /// <summary>Computes name.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The resulting string.</returns>
        internal static string Name(string value) =>
            string.Concat(
                value
                    .Split(
                        ArtAssetPathsConstants.WordSeparators,
                        StringSplitOptions.RemoveEmptyEntries
                    )
                    .Select(word =>
                        char.ToUpperInvariant(word[0]) + word.Substring(1)
                    )
            );

        /// <summary>Computes furniture name.</summary>
        /// <param name="identity">The identity.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurnitureName(string identity) =>
            identity switch
            {
                ArtAssetPathsConstants.Chair1 =>
                    ArtAssetPathsConstants.WoodenChair,
                ArtAssetPathsConstants.Bookcase2 =>
                    ArtAssetPathsConstants.TallBookcase,
                ArtAssetPathsConstants.TableLarge =>
                    ArtAssetPathsConstants.LargeTable,
                ArtAssetPathsConstants.CrateWooden =>
                    ArtAssetPathsConstants.WoodenCrate,
                ArtAssetPathsConstants.NightstandShelf =>
                    ArtAssetPathsConstants.NightstandShelf2,
                ArtAssetPathsConstants.ShelfArch =>
                    ArtAssetPathsConstants.ArchedShelf,
                ArtAssetPathsConstants.ShelfSimple =>
                    ArtAssetPathsConstants.SimpleShelf,
                _ => identity,
            };

        // The fitted-room names and baked LOD subassets use these existing
        // model IDs.

        /// <summary>Computes furniture identity.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurnitureIdentity(string name) =>
            name switch
            {
                ArtAssetPathsConstants.WoodenChair =>
                    ArtAssetPathsConstants.Chair1,
                ArtAssetPathsConstants.TallBookcase =>
                    ArtAssetPathsConstants.Bookcase2,
                ArtAssetPathsConstants.LargeTable =>
                    ArtAssetPathsConstants.TableLarge,
                ArtAssetPathsConstants.WoodenCrate =>
                    ArtAssetPathsConstants.CrateWooden,
                ArtAssetPathsConstants.NightstandShelf2 =>
                    ArtAssetPathsConstants.NightstandShelf,
                ArtAssetPathsConstants.ArchedShelf =>
                    ArtAssetPathsConstants.ShelfArch,
                ArtAssetPathsConstants.SimpleShelf =>
                    ArtAssetPathsConstants.ShelfSimple,
                _ => name,
            };

        /// <summary>Computes furniture source.</summary>
        /// <param name="identity">The identity.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurnitureSource(string identity)
        {
            string name = FurnitureName(identity);
            return string.Format(
                ArtAssetPathsConstants.FurnitureSourceFormat,
                Art,
                FurnitureGroup(name),
                name
            );
        }

        /// <summary>Computes furniture mesh.</summary>
        /// <param name="identity">The identity.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurnitureMesh(string identity)
        {
            string name = FurnitureName(identity);
            return string.Format(
                ArtAssetPathsConstants.FurnitureMeshFormat,
                Art,
                FurnitureGroup(name),
                name
            );
        }

        /// <summary>Computes furniture prefab.</summary>
        /// <param name="identity">The identity.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurniturePrefab(string identity)
        {
            string name = FurnitureName(identity);
            return string.Format(
                ArtAssetPathsConstants.FurniturePrefabFormat,
                Prefabs,
                FurnitureGroup(name),
                name
            );
        }

        /// <summary>Computes furniture texture prefix.</summary>
        /// <param name="family">The family.</param>
        /// <param name="panel">Whether to use panel.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurnitureTexturePrefix(string family, bool panel)
        {
            string type = panel
                ? ArtAssetPathsConstants.Panel
                : ArtAssetPathsConstants.Trim;
            string material = FurnitureMaterialFamily(family);
            return string.Format(
                ArtAssetPathsConstants.FurnitureTexturePrefixFormat,
                Art,
                type,
                material,
                material,
                type
            );
        }

        /// <summary>Computes furniture material.</summary>
        /// <param name="family">The family.</param>
        /// <param name="panel">Whether to use panel.</param>
        /// <returns>The resulting string.</returns>
        internal static string FurnitureMaterial(string family, bool panel)
        {
            string type = panel
                ? ArtAssetPathsConstants.Panel
                : ArtAssetPathsConstants.Trim;
            string material = FurnitureMaterialFamily(family);
            return string.Format(
                ArtAssetPathsConstants.FurnitureMaterialFormat,
                Art,
                type,
                material,
                type
            );
        }

        /// <summary>Computes room material.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        internal static string RoomMaterial(string name)
        {
            string asset = Name(name);
            string group = asset switch
            {
                ArtAssetPathsConstants.DirtyDriftingMist
                or ArtAssetPathsConstants.SuspendedDustAndAsh
                or ArtAssetPathsConstants.LightAwareRoomFog =>
                    ArtAssetPathsConstants.Atmosphere,
                ArtAssetPathsConstants.EmberFlame =>
                    ArtAssetPathsConstants.Lighting,
                ArtAssetPathsConstants.BlackenedGothicOpening
                or ArtAssetPathsConstants.StoneWindowTrim
                or ArtAssetPathsConstants.OxidizedWroughtIron =>
                    ArtAssetPathsConstants.Architecture,
                _ => ArtAssetPathsConstants.Surfaces,
            };
            return string.Format(
                ArtAssetPathsConstants.RoomMaterialFormat,
                Art,
                group,
                InGroup(asset, ArtAssetGroups.RoomSurfaceGroups)
            );
        }

        /// <summary>Computes room surface.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="channel">The channel.</param>
        /// <returns>The resulting string.</returns>
        internal static string RoomSurface(string name, string channel) =>
            string.Format(
                ArtAssetPathsConstants.RoomSurfaceFormat,
                Art,
                name,
                name,
                channel
            );

        /// <summary>Computes room image.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        internal static string RoomImage(string name)
        {
            string category = name switch
            {
                ArtAssetPathsConstants.BlackenedGothicOpening =>
                    ArtAssetPathsConstants.Architecture,
                ArtAssetPathsConstants.DirtyFogSprite
                or ArtAssetPathsConstants.DustMoteSprite =>
                    ArtAssetPathsConstants.Atmosphere,
                _ => ArtAssetPathsConstants.Lighting,
            };
            return string.Format(
                ArtAssetPathsConstants.RoomImageFormat,
                Art,
                category,
                name
            );
        }

        /// <summary>Computes grimoire mesh.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        internal static string GrimoireMesh(string name) =>
            string.Format(
                ArtAssetPathsConstants.GrimoireMeshFormat,
                Art,
                InGroup(Name(name), ArtAssetGroups.GrimoireMeshGroups)
            );

        /// <summary>Computes grimoire material.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        internal static string GrimoireMaterial(string name) =>
            string.Format(
                ArtAssetPathsConstants.GrimoireMaterialFormat,
                Art,
                InGroup(Name(name), ArtAssetGroups.GrimoireMaterialGroups)
            );

        /// <summary>Computes grimoire texture.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        internal static string GrimoireTexture(string name) =>
            string.Format(
                ArtAssetPathsConstants.GrimoireTextureFormat,
                Art,
                InGroup(Name(name), ArtAssetGroups.GrimoireTextureGroups)
            );

        /// <summary>Ensures parent.</summary>
        /// <param name="path">The file or asset path.</param>
        internal static void EnsureParent(string path)
        {
            string directory = Path.GetDirectoryName(path)
                .Replace(
                    ConfigurationProtocol.WindowsPathSeparator,
                    ConfigurationProtocol.AssetPathSeparator
                );
            if (AssetDatabase.IsValidFolder(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
        }

        /// <summary>Resolves the category of an authored art asset.</summary>
        /// <param name="asset">The basename without extension.</param>
        /// <param name="groups">Known category for each basename.</param>
        /// <returns>The categorized basename.</returns>
        private static string InGroup(
            string asset,
            IReadOnlyDictionary<string, string> groups
        ) =>
            groups.TryGetValue(asset, out string folder)
                ? folder + asset
                : asset;

        /// <summary>Computes furniture group.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting string.</returns>
        private static string FurnitureGroup(string name) =>
            name switch
            {
                ArtAssetPathsConstants.Bench
                or ArtAssetPathsConstants.WoodenChair =>
                    ArtAssetPathsConstants.Seating,
                ArtAssetPathsConstants.LargeTable
                or ArtAssetPathsConstants.Workbench =>
                    ArtAssetPathsConstants.Tables,
                ArtAssetPathsConstants.Cabinet
                or ArtAssetPathsConstants.WoodenCrate =>
                    ArtAssetPathsConstants.StorageContainers,
                _ => ArtAssetPathsConstants.StorageShelving,
            };

        /// <summary>Computes furniture material family.</summary>
        /// <param name="family">The family.</param>
        /// <returns>The resulting string.</returns>
        private static string FurnitureMaterialFamily(string family) =>
            family == ArtAssetPathsConstants.Furniture
                ? ArtAssetPathsConstants.Wood
                : family;
    }
}
