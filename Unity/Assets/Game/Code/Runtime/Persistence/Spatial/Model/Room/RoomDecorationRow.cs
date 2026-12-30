namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the room_decorations relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRoomDecorations)]
    public sealed class RoomDecorationRow : VersionedRow
    {
        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the anchor id.</summary>
        [Column(DatabaseIdentifiers.ColumnAnchorId)]
        public string AnchorId { get; set; }

        /// <summary>Gets or sets the prefab asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnPrefabAssetId)]
        public string PrefabAssetId { get; set; }
    }
}
