namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the session_furniture_poses relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableSessionFurniturePoses)]
    public sealed class SessionFurniturePoseRow : SessionStatisticRow
    {
        /// <summary>Gets or sets the content version id.</summary>
        [Column(DatabaseIdentifiers.ColumnContentVersionId)]
        public string ContentVersionId { get; set; }

        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the furniture id.</summary>
        [Column(DatabaseIdentifiers.ColumnFurnitureId)]
        public string FurnitureId { get; set; }

        /// <summary>Gets or sets the position x m.</summary>
        [Column(DatabaseIdentifiers.ColumnPositionXM)]
        public double PositionXM { get; set; }

        /// <summary>Gets or sets the position y m.</summary>
        [Column(DatabaseIdentifiers.ColumnPositionYM)]
        public double PositionYM { get; set; }

        /// <summary>Gets or sets the position z m.</summary>
        [Column(DatabaseIdentifiers.ColumnPositionZM)]
        public double PositionZM { get; set; }

        /// <summary>Gets or sets the rotation x.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationX)]
        public double RotationX { get; set; }

        /// <summary>Gets or sets the rotation y.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationY)]
        public double RotationY { get; set; }

        /// <summary>Gets or sets the rotation z.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationZ)]
        public double RotationZ { get; set; }

        /// <summary>Gets or sets the rotation w.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationW)]
        public double RotationW { get; set; }
    }
}
