namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the items relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItems)]
    public sealed class ItemRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the label.</summary>
        [Column(DatabaseIdentifiers.ColumnLabel)]
        public string Label { get; set; }

        /// <summary>Gets or sets the prefab asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnPrefabAssetId)]
        public string PrefabAssetId { get; set; }

        /// <summary>Gets or sets the mass kg.</summary>
        [Column(DatabaseIdentifiers.ColumnMassKg)]
        public double? MassKg { get; set; }

        /// <summary>Gets or sets the break speed mps.</summary>
        [Column(DatabaseIdentifiers.ColumnBreakSpeedMps)]
        public double? BreakSpeedMps { get; set; }

        /// <summary>Gets or sets the impact audio asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnImpactAudioAssetId)]
        public string ImpactAudioAssetId { get; set; }

        /// <summary>Gets or sets the break audio asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnBreakAudioAssetId)]
        public string BreakAudioAssetId { get; set; }
    }
}
