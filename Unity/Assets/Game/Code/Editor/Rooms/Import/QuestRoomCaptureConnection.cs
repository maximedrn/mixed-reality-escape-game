namespace Project.Editor
{
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEditor;
    using UnityEngine;
    using static Project.Spatial.Infrastructure.QuestRoomCaptureProtocol;

    /// <summary>Exchanges room captures with the independent Quest app.</summary>
    internal sealed class QuestRoomCaptureConnection
    {
        internal const string LocalFolder = "../artifacts/room-appearance";
        internal const string LastExport = "Tohannic.LastMrukRoomExport";
        private const string RemoteRoot =
            "/sdcard/Android/data/" + Package + "/files/" + Folder;
        private const string Apk = LocalFolder + "/TohannicRoomCapture.apk";
        private const string Product = "Tohannic Room Capture";
        private const string InstalledBuild = "Tohannic.CaptureBuild.";
        private const string ExportFolder = RoomContentPaths.Mruk;
        private const string StagingFolder = "Temp/RoomCapture";

        private readonly QuestDeviceBridge _device;
        private readonly string _serial;
        private readonly string _request;

        private QuestRoomCaptureConnection(
            QuestDeviceBridge device,
            string serial,
            string request
        )
        {
            this._device = device;
            this._serial = serial;
            this._request = request;
        }

        /// <summary>Builds and launches the capture app on its own package.</summary>
        internal static async Task<QuestRoomCaptureConnection> Launch(bool scan)
        {
            QuestRoomCaptureConnection connection = null;
            await QuestGameCommands.RunDelivery(
                async (device, serial) =>
                {
                    string request = Guid.NewGuid().ToString(IdFormat);
                    bool needsBuild = !File.Exists(Apk);
                    if (needsBuild)
                    {
                        RoomAppearanceScene.BuildQuestScene(
                            Constants.RoomAppearanceSceneConstants.ScenePath,
                            Apk,
                            Package,
                            Product
                        );
                    }

                    string buildKey = InstalledBuild + serial;
                    string stamp = File.GetLastWriteTimeUtc(Apk).ToString("O");
                    bool install =
                        SessionState.GetString(buildKey, string.Empty) != stamp
                        || !await device.IsInstalled(serial, Package);
                    await device.LaunchCapture(
                        serial,
                        install ? Apk : null,
                        Package,
                        request,
                        scan
                    );
                    SessionState.SetString(buildKey, stamp);
                    connection = new QuestRoomCaptureConnection(
                        device,
                        serial,
                        request
                    );
                },
                save: false,
                finished: TextId.Workspace_RoomCapture_Started
            );
            return connection;
        }

        /// <summary>Reads the index for this launch of the capture app.</summary>
        internal async Task<Room[]> ReadRooms()
        {
            string json = await this._device.ReadFile(
                this._serial,
                $"{RemoteRoot}/{CatalogFile}"
            );
            Catalog catalog = JsonUtility.FromJson<Catalog>(json);
            return catalog?.Request == this._request ? catalog.Rooms : null;
        }

        /// <summary>Copies the capture pair to an immutable local folder.</summary>
        internal async Task<string> Export(Room room)
        {
            if (
                !Guid.TryParseExact(room.Id, IdFormat, out _)
                || !Guid.TryParseExact(room.Capture, IdFormat, out _)
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Workspace_RoomCapture_NotReady
                    )
                );
            }

            string parent = Path.Combine(ExportFolder, room.Id);
            string destination = Path.Combine(parent, room.Capture);
            const string Snapshot = RoomSnapshotFileConstants.FileName;
            const string Anchors = RoomSnapshotFileConstants.ScanFileName;
            string snapshot = Path.GetFullPath(
                Path.Combine(destination, Snapshot)
            );
            if (!File.Exists(snapshot))
            {
                string staging = Path.Combine(
                    StagingFolder,
                    Guid.NewGuid().ToString(IdFormat)
                );
                string remote = $"{RemoteRoot}/{room.Id}/{room.Capture}";
                Directory.CreateDirectory(staging);
                try
                {
                    await this._device.PullFile(
                        this._serial,
                        $"{remote}/{Snapshot}",
                        Path.Combine(staging, Snapshot)
                    );
                    await this._device.PullFile(
                        this._serial,
                        $"{remote}/{Anchors}",
                        Path.Combine(staging, Anchors)
                    );
                    Directory.CreateDirectory(parent);
                    Directory.Move(staging, destination);
                    AssetDatabase.Refresh();
                }
                finally
                {
                    if (Directory.Exists(staging))
                    {
                        File.Delete(Path.Combine(staging, Snapshot));
                        File.Delete(Path.Combine(staging, Anchors));
                        Directory.Delete(staging);
                    }
                }
            }

            EditorPrefs.SetString(LastExport, snapshot);
            return snapshot;
        }
    }
}
