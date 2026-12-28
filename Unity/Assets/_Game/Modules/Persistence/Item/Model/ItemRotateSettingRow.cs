namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_rotate_settings relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemRotateSettings)]
    public sealed class ItemRotateSettingRow : VersionedRow
    {
        /// <summary>Gets or sets the item id.</summary>
        [Column(DatabaseIdentifiers.ColumnItemId)]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the point id.</summary>
        [Column(DatabaseIdentifiers.ColumnPointId)]
        public string PointId { get; set; }

        /// <summary>Gets or sets the kind id.</summary>
        [Column(DatabaseIdentifiers.ColumnKindId)]
        public string KindId { get; set; }

        /// <summary>Gets or sets the axis x.</summary>
        [Column(DatabaseIdentifiers.ColumnAxisX)]
        public double AxisX { get; set; }

        /// <summary>Gets or sets the axis y.</summary>
        [Column(DatabaseIdentifiers.ColumnAxisY)]
        public double AxisY { get; set; }

        /// <summary>Gets or sets the axis z.</summary>
        [Column(DatabaseIdentifiers.ColumnAxisZ)]
        public double AxisZ { get; set; }

        /// <summary>Gets or sets the min angle deg.</summary>
        [Column(DatabaseIdentifiers.ColumnMinAngleDeg)]
        public double MinAngleDeg { get; set; }

        /// <summary>Gets or sets the max angle deg.</summary>
        [Column(DatabaseIdentifiers.ColumnMaxAngleDeg)]
        public double MaxAngleDeg { get; set; }
    }
}
