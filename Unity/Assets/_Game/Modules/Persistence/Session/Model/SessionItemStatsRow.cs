namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the session_item_stats relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableSessionItemStats)]
    public sealed class SessionItemStatsRow : RulesetStatisticRow
    {
        /// <summary>Gets or sets the placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlacementId)]
        public string PlacementId { get; set; }

        /// <summary>Gets or sets the grabs.</summary>
        [Column(DatabaseIdentifiers.ColumnGrabs)]
        public long Grabs { get; set; }

        /// <summary>Gets or sets the throws.</summary>
        [Column(DatabaseIdentifiers.ColumnThrows)]
        public long Throws { get; set; }

        /// <summary>Gets or sets the activations.</summary>
        [Column(DatabaseIdentifiers.ColumnActivations)]
        public long Activations { get; set; }

        /// <summary>Gets or sets the breaks.</summary>
        [Column(DatabaseIdentifiers.ColumnBreaks)]
        public long Breaks { get; set; }
    }
}
