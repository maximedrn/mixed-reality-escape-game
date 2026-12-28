namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the ruleset_items relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRulesetItems)]
    public sealed class RulesetItemRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the scenario id.</summary>
        [Column(DatabaseIdentifiers.ColumnScenarioId)]
        public string ScenarioId { get; set; }

        /// <summary>Gets or sets the placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlacementId)]
        public string PlacementId { get; set; }

        /// <summary>Gets or sets the spawn on start.</summary>
        [Column(DatabaseIdentifiers.ColumnSpawnOnStart)]
        public long SpawnOnStart { get; set; }
    }
}
