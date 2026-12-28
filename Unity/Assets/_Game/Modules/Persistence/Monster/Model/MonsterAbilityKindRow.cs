namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the monster_ability_kinds relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterAbilityKinds)]
    public sealed class MonsterAbilityKindRow
    {
        /// <summary>Gets or sets the id.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }
    }
}
