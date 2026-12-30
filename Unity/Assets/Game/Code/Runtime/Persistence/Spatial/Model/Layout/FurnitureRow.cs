namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the furniture relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableFurniture)]
    public sealed class FurnitureRow : VersionedRow
    {
        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the label.</summary>
        [Column(DatabaseIdentifiers.ColumnLabel)]
        public string Label { get; set; }

        /// <summary>Gets or sets the width m.</summary>
        [Column(DatabaseIdentifiers.ColumnWidthM)]
        public double WidthM { get; set; }

        /// <summary>Gets or sets the height m.</summary>
        [Column(DatabaseIdentifiers.ColumnHeightM)]
        public double HeightM { get; set; }

        /// <summary>Gets or sets the depth m.</summary>
        [Column(DatabaseIdentifiers.ColumnDepthM)]
        public double DepthM { get; set; }

        /// <summary>Gets or sets the visible prefab asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnVisiblePrefabAssetId)]
        public string VisiblePrefabAssetId { get; set; }

        /// <summary>Gets or sets the collision prefab asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnCollisionPrefabAssetId)]
        public string CollisionPrefabAssetId { get; set; }

        /// <summary>Gets or sets the required for calibration.</summary>
        [Column(DatabaseIdentifiers.ColumnRequiredForCalibration)]
        public long RequiredForCalibration { get; set; }
    }
}
