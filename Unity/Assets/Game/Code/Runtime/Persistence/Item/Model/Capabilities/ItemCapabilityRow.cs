namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_capabilities relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemCapabilities)]
    public sealed class ItemCapabilityRow : VersionedRow
    {
        /// <summary>Gets or sets the item id.</summary>
        [Column(DatabaseIdentifiers.ColumnItemId)]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the capability id.</summary>
        [Column(DatabaseIdentifiers.ColumnCapabilityId)]
        public string CapabilityId { get; set; }
    }
}
