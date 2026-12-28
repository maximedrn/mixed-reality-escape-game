namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_capability_kinds relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemCapabilityKinds)]
    public sealed class ItemCapabilityKindRow
    {
        /// <summary>Gets or sets the id.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }
    }
}
