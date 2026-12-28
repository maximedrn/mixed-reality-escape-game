namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the monsters relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsters)]
    public sealed class MonsterRow : VersionedRow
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

        /// <summary>Gets or sets the animator asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnAnimatorAssetId)]
        public string AnimatorAssetId { get; set; }

        /// <summary>Gets or sets the attack range m.</summary>
        [Column(DatabaseIdentifiers.ColumnAttackRangeM)]
        public double? AttackRangeM { get; set; }

        /// <summary>Gets or sets the nav agent radius m.</summary>
        [Column(DatabaseIdentifiers.ColumnNavAgentRadiusM)]
        public double? NavAgentRadiusM { get; set; }

        /// <summary>Gets or sets the nav agent height m.</summary>
        [Column(DatabaseIdentifiers.ColumnNavAgentHeightM)]
        public double? NavAgentHeightM { get; set; }
    }
}
