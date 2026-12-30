namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the interaction_kinds relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableInteractionKinds)]
    public sealed class InteractionKindRow
    {
        /// <summary>Gets or sets the id.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }
    }
}
