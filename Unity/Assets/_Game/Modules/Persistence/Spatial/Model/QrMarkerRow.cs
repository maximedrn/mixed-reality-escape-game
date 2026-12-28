namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the qr_markers relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableQrMarkers)]
    public sealed class QrMarkerRow : VersionedRow
    {
        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the payload.</summary>
        [Column(DatabaseIdentifiers.ColumnPayload)]
        public string Payload { get; set; }

        /// <summary>Gets or sets the furniture id.</summary>
        [Column(DatabaseIdentifiers.ColumnFurnitureId)]
        public string FurnitureId { get; set; }

        /// <summary>Gets or sets the edge size m.</summary>
        [Column(DatabaseIdentifiers.ColumnEdgeSizeM)]
        public double EdgeSizeM { get; set; }

        /// <summary>Gets or sets the local position x m.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalPositionXM)]
        public double LocalPositionXM { get; set; }

        /// <summary>Gets or sets the local position y m.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalPositionYM)]
        public double LocalPositionYM { get; set; }

        /// <summary>Gets or sets the local position z m.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalPositionZM)]
        public double LocalPositionZM { get; set; }

        /// <summary>Gets or sets the local rotation x.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalRotationX)]
        public double LocalRotationX { get; set; }

        /// <summary>Gets or sets the local rotation y.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalRotationY)]
        public double LocalRotationY { get; set; }

        /// <summary>Gets or sets the local rotation z.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalRotationZ)]
        public double LocalRotationZ { get; set; }

        /// <summary>Gets or sets the local rotation w.</summary>
        [Column(DatabaseIdentifiers.ColumnLocalRotationW)]
        public double LocalRotationW { get; set; }
    }
}
