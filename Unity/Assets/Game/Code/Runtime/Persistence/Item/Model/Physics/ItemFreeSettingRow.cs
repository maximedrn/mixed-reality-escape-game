namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_free_settings relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemFreeSettings)]
    public sealed class ItemFreeSettingRow : VersionedRow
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

        /// <summary>Gets or sets the max translation m.</summary>
        [Column(DatabaseIdentifiers.ColumnMaxTranslationM)]
        public double? MaxTranslationM { get; set; }

        /// <summary>Gets or sets the max rotation deg.</summary>
        [Column(DatabaseIdentifiers.ColumnMaxRotationDeg)]
        public double? MaxRotationDeg { get; set; }
    }
}
