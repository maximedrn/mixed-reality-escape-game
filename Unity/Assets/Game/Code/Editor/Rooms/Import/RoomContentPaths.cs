namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using Project.Spatial.Constants;

    /// <summary>Storage and discovery for generated rooms and their scans.</summary>
    internal static class RoomContentPaths
    {
        private const string Content = "Assets/Game/Content";
        internal const string Scenes = Content + "/Scenes/Rooms";
        internal const string ScanSpace = Content + "/ScanSpace";
        internal const string Mruk = Content + "/MRUK";
        internal const string MrukImports = Mruk + "/Imports";
        private const string LegacyRooms = "Assets/_LocalRoomPreview";
        private const string LegacyScene = "Salon.unity";
        private const string RoomPrefix = "Room";
        private const string DateFormat = "yyyyMMdd_HHmm";
        private const string SceneExtension = ".unity";

        /// <summary>Reserves a distinct name if two rooms use the same minute.</summary>
        internal static string NewGameScene(DateTime time)
        {
            string name = Name(time);
            string scene = $"{Scenes}/{name}{SceneExtension}";
            int suffix = 2;
            while (
                File.Exists(scene)
                || File.Exists(scene + ".meta")
                || Directory.Exists(MrukFolder(scene))
                || Directory.Exists(ScanSpaceFolder(scene))
            )
            {
                scene = $"{Scenes}/{name}_{suffix}{SceneExtension}";
                suffix++;
            }

            return scene;
        }

        /// <summary>Formats the room's creation time for asset names.</summary>
        internal static string Name(DateTime time) =>
            RoomPrefix
            + time.ToString(DateFormat, CultureInfo.InvariantCulture);

        /// <summary>Resolves metadata and meshes without sharing folders between rooms.</summary>
        internal static string ScanSpaceFolder(string scene) =>
            DataFolder(scene, ScanSpace);

        /// <summary>Resolves the native scan and structural room meshes.</summary>
        internal static string MrukFolder(string scene) =>
            DataFolder(scene, Mruk);

        /// <summary>Finds the MRUK export paired with an imported or combined scene.</summary>
        internal static string MrukFile(string scene) =>
            Path.Combine(
                MrukFolder(scene),
                RoomSnapshotFileConstants.ScanFileName
            );

        /// <summary>Recognizes combined rooms and existing local preview scenes.</summary>
        internal static bool IsGameScene(string path) =>
            !string.IsNullOrEmpty(path)
            && File.Exists(path)
            && File.Exists(
                Path.Combine(
                    ScanSpaceFolder(path),
                    Constants
                        .ScanSpaceSceneBuilderConstants
                        .ScanSpaceAlignmentJson
                )
            );

        /// <summary>Returns the newest combined scene, including legacy previews.</summary>
        internal static string LatestGameScene() =>
            GameScenePaths()
                .Where(IsGameScene)
                .OrderByDescending(RoomDate)
                .ThenByDescending(File.GetCreationTimeUtc)
                .Select(Normalize)
                .FirstOrDefault();

        /// <summary>Returns the latest raw MRUK export saved in the project.</summary>
        internal static string LatestSnapshot() =>
            Files(
                    Mruk,
                    RoomSnapshotFileConstants.FileName,
                    SearchOption.AllDirectories
                )
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Select(Normalize)
                .FirstOrDefault();

        /// <summary>Checks whether a snapshot is already stored in the project.</summary>
        internal static bool IsStoredMrukSnapshot(string path) =>
            Normalize(Path.GetFullPath(path))
                .StartsWith(
                    Normalize(Path.GetFullPath(Mruk)) + "/",
                    StringComparison.OrdinalIgnoreCase
                );

        /// <summary>Finds the newest imported room if no combined scene exists yet.</summary>
        internal static string LatestImportedScene() =>
            Files(MrukImports, LegacyScene, SearchOption.AllDirectories)
                .Concat(
                    Files(LegacyRooms, LegacyScene, SearchOption.AllDirectories)
                )
                .Where(path => File.Exists(MrukFile(path)))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Select(Normalize)
                .FirstOrDefault();

        private static string DataFolder(string scene, string root)
        {
            string folder = Normalize(Path.GetDirectoryName(scene));
            return folder == Scenes
                ? $"{root}/{Path.GetFileNameWithoutExtension(scene)}"
                : folder;
        }

        private static string[] Files(
            string root,
            string name,
            SearchOption scope
        ) =>
            Directory.Exists(root)
                ? Directory.GetFiles(root, name, scope)
                : Array.Empty<string>();

        private static IEnumerable<string> GameScenePaths() =>
            Files(
                    Scenes,
                    RoomPrefix + "*" + SceneExtension,
                    SearchOption.TopDirectoryOnly
                )
                .Concat(
                    Files(LegacyRooms, LegacyScene, SearchOption.AllDirectories)
                );

        private static DateTime RoomDate(string scene)
        {
            string name = Path.GetFileNameWithoutExtension(scene);
            int length = RoomPrefix.Length + DateFormat.Length;
            return
                name.Length >= length
                && DateTime.TryParseExact(
                    name.Substring(RoomPrefix.Length, DateFormat.Length),
                    DateFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime time
                )
                ? time
                : File.GetLastWriteTime(scene);
        }

        private static string Normalize(string path) =>
            path?.Replace('\\', '/');
    }
}
