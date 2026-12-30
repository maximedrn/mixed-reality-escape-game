namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the impact_effect_kinds relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableImpactEffectKinds)]
    public sealed class ImpactEffectKindRow
    {
        /// <summary>Gets or sets the id.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }
    }
}
