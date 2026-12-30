namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_press_settings relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemPressSettings)]
    public sealed class ItemPressSettingRow : VersionedRow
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

        /// <summary>Gets or sets the allow pinch.</summary>
        [Column(DatabaseIdentifiers.ColumnAllowPinch)]
        public long AllowPinch { get; set; }
    }
}
