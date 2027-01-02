namespace Project.Spatial.Infrastructure
{
    using System;

    /// <summary>File and activity protocol for the room capture app.</summary>
    public static class QuestRoomCaptureProtocol
    {
        public const string Package = "com.tohannic.no_way_out.roomcapture";
        public const string Folder = "RoomCaptures";
        public const string CatalogFile = "Rooms.json";
        public const string Ready = "Ready";
        public const string RequestExtra = "tohannic_room_request";
        public const string ScanExtra = "tohannic_room_scan";
        public const string IdFormat = "N";

        /// <summary>One view of the rooms available on the headset.</summary>
        [Serializable]
        public sealed class Catalog
        {
            public string Request;
            public Room[] Rooms;
        }

        /// <summary>Room identity and latest complete export, if available.</summary>
        [Serializable]
        public sealed class Room
        {
            public string Id;
            public string Capture;
            public long CreatedUtc;
            public bool Active;
        }
    }
}
