namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the ranked_layout_furniture relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRankedLayoutFurniture)]
    public sealed class RankedLayoutFurnitureRow : VersionedRow
    {
        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the layout id.</summary>
        [Column(DatabaseIdentifiers.ColumnLayoutId)]
        public string LayoutId { get; set; }

        /// <summary>Gets or sets the furniture id.</summary>
        [Column(DatabaseIdentifiers.ColumnFurnitureId)]
        public string FurnitureId { get; set; }

        /// <summary>Gets or sets the expected anchor id.</summary>
        [Column(DatabaseIdentifiers.ColumnExpectedAnchorId)]
        public string ExpectedAnchorId { get; set; }
    }
}
