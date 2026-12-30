namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the monster_navigation_settings relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterNavigationSettings)]
    public sealed class MonsterNavigationSettingRow : VersionedRow
    {
        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the projection tolerance m.</summary>
        [Column(DatabaseIdentifiers.ColumnProjectionToleranceM)]
        public double ProjectionToleranceM { get; set; }

        /// <summary>Gets or sets the adjacency tolerance m.</summary>
        [Column(DatabaseIdentifiers.ColumnAdjacencyToleranceM)]
        public double AdjacencyToleranceM { get; set; }

        /// <summary>Gets or sets the repath interval ms.</summary>
        [Column(DatabaseIdentifiers.ColumnRepathIntervalMs)]
        public long RepathIntervalMs { get; set; }

        /// <summary>Gets or sets the target move threshold m.</summary>
        [Column(DatabaseIdentifiers.ColumnTargetMoveThresholdM)]
        public double TargetMoveThresholdM { get; set; }
    }
}
