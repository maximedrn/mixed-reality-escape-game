namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the monster_profile_abilities relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterProfileAbilities)]
    public sealed class MonsterProfileAbilityRow : VersionedRow
    {
        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the difficulty id.</summary>
        [Column(DatabaseIdentifiers.ColumnDifficultyId)]
        public string DifficultyId { get; set; }

        /// <summary>Gets or sets the ability id.</summary>
        [Column(DatabaseIdentifiers.ColumnAbilityId)]
        public string AbilityId { get; set; }
    }
}
