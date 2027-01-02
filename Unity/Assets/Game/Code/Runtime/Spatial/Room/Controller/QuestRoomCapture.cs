namespace Project.Spatial.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Meta.XR.MRUtilityKit;
    using Project.Spatial.Constants;
    using UnityEngine;
    using static QuestRoomCaptureProtocol;

    /// <summary>Publishes snapshots only after MRUK localizes their room.</summary>
    internal sealed partial class QuestRoomCapture
    {
        private readonly Dictionary<string, Room> _archives = new();
        private readonly string _root;
        private string _request = string.Empty;
        private string _active;
        private int _roomCount = -1;
        private bool _refresh = true;
        private bool _scanPending;
        private bool _scanning;
        private bool _captureAgain;

        internal QuestRoomCapture(MRUK mruk)
        {
            this._root = Path.Combine(Application.persistentDataPath, Folder);
            this.ReadIntent(mruk);
            if (Directory.Exists(this._root))
            {
                this.ReadArchives();
            }
        }

        /// <summary>Writes the room index and services a pending system scan.</summary>
        internal void Update(MRUK mruk, MRUKRoom current)
        {
            this.CheckScan(mruk);
            if (this._scanning)
            {
                return;
            }

            string active = current ? RoomId(current) : null;
            if (
                !this._refresh
                && this._active == active
                && this._roomCount == mruk.Rooms.Count
            )
            {
                return;
            }

            this._active = active;
            this._roomCount = mruk.Rooms.Count;
            this._refresh = false;
            Dictionary<string, Room> rooms = new(this._archives);
            foreach (MRUKRoom room in mruk.Rooms)
            {
                string id = RoomId(room);
                if (!rooms.ContainsKey(id))
                {
                    rooms[id] = new Room { Id = id };
                }
            }

            foreach (Room room in rooms.Values)
            {
                room.Active = active == room.Id;
            }

            Catalog index = new()
            {
                Request = this._request,
                Rooms = rooms
                    .Values.OrderByDescending(room => room.Active)
                    .ThenByDescending(room => room.CreatedUtc)
                    .ThenBy(room => room.Id, StringComparer.Ordinal)
                    .ToArray(),
            };
            Directory.CreateDirectory(this._root);
            string path = Path.Combine(this._root, CatalogFile);
            string staging = path + ".tmp";
            File.WriteAllText(staging, JsonUtility.ToJson(index));
            if (File.Exists(path))
            {
                File.Replace(staging, path, null);
            }
            else
            {
                File.Move(staging, path);
            }
        }

        /// <summary>Archives a matched pair from the currently tracked room.</summary>
        internal void Archive(
            MRUKRoom room,
            Func<string, bool> write,
            bool force
        )
        {
            if (this._scanning)
            {
                return;
            }

            string id = RoomId(room);
            if (!force && !this._captureAgain && this._archives.ContainsKey(id))
            {
                return;
            }

            string capture = Guid.NewGuid().ToString(IdFormat);
            string path = Path.Combine(this._root, id, capture);
            Directory.CreateDirectory(path);
            if (!write(path) || !HasPair(path))
            {
                return;
            }

            File.WriteAllText(Path.Combine(path, Ready), string.Empty);
            this._archives[id] = Entry(id, path);
            this._captureAgain = false;
            this._refresh = true;
        }

        /// <summary>Allows a new snapshot after a revised MRUK room is dressed.</summary>
        internal void OnRoomUpdated()
        {
            this._captureAgain = true;
            this._refresh = true;
        }

        internal bool CanCapture => !this._scanPending && !this._scanning;

        private void ReadArchives()
        {
            foreach (string room in Directory.EnumerateDirectories(this._root))
            {
                string id = Path.GetFileName(room);
                if (!Guid.TryParseExact(id, IdFormat, out _))
                {
                    continue;
                }

                Room latest = Directory
                    .EnumerateDirectories(room)
                    .Where(path =>
                        Guid.TryParseExact(
                            Path.GetFileName(path),
                            IdFormat,
                            out _
                        )
                        && File.Exists(Path.Combine(path, Ready))
                        && HasPair(path)
                    )
                    .Select(path => Entry(id, path))
                    .OrderByDescending(entry => entry.CreatedUtc)
                    .FirstOrDefault();
                if (latest != null)
                {
                    this._archives.Add(id, latest);
                }
            }
        }

        private static bool HasPair(string folder) =>
            File.Exists(
                Path.Combine(folder, RoomSnapshotFileConstants.FileName)
            )
            && File.Exists(
                Path.Combine(folder, RoomSnapshotFileConstants.ScanFileName)
            );

        private static Room Entry(string id, string path) =>
            new()
            {
                Id = id,
                Capture = Path.GetFileName(path),
                CreatedUtc = File.GetLastWriteTimeUtc(
                    Path.Combine(path, Ready)
                ).Ticks,
            };

        private static string RoomId(MRUKRoom room) =>
            room.Anchor.Uuid.ToString(IdFormat);
    }
}
