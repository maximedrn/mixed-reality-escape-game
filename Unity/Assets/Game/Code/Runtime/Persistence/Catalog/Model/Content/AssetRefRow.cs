namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the asset_refs relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableAssetRefs)]
    public sealed class AssetRefRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the unity key.</summary>
        [Column(DatabaseIdentifiers.ColumnUnityKey)]
        public string UnityKey { get; set; }

        /// <summary>Gets or sets the kind.</summary>
        [Column(DatabaseIdentifiers.ColumnKind)]
        public string Kind { get; set; }
    }
}
