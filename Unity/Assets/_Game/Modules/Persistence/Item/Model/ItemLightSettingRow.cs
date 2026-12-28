namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_light_settings relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemLightSettings)]
    public sealed class ItemLightSettingRow : VersionedRow
    {
        /// <summary>Gets or sets the item id.</summary>
        [Column(DatabaseIdentifiers.ColumnItemId)]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the intensity.</summary>
        [Column(DatabaseIdentifiers.ColumnIntensity)]
        public double Intensity { get; set; }

        /// <summary>Gets or sets the range m.</summary>
        [Column(DatabaseIdentifiers.ColumnRangeM)]
        public double RangeM { get; set; }

        /// <summary>Gets or sets the red.</summary>
        [Column(DatabaseIdentifiers.ColumnRed)]
        public double Red { get; set; }

        /// <summary>Gets or sets the green.</summary>
        [Column(DatabaseIdentifiers.ColumnGreen)]
        public double Green { get; set; }

        /// <summary>Gets or sets the blue.</summary>
        [Column(DatabaseIdentifiers.ColumnBlue)]
        public double Blue { get; set; }

        /// <summary>Gets or sets the initially on.</summary>
        [Column(DatabaseIdentifiers.ColumnInitiallyOn)]
        public long InitiallyOn { get; set; }
    }
}
