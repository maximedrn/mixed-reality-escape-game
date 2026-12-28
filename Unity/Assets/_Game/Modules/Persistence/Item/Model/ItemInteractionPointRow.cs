namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_interaction_points relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemInteractionPoints)]
    public sealed class ItemInteractionPointRow : VersionedRow
    {
        /// <summary>Gets or sets the item id.</summary>
        [Column(DatabaseIdentifiers.ColumnItemId)]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the kind id.</summary>
        [Column(DatabaseIdentifiers.ColumnKindId)]
        public string KindId { get; set; }

        /// <summary>Gets or sets the prefab binding.</summary>
        [Column(DatabaseIdentifiers.ColumnPrefabBinding)]
        public string PrefabBinding { get; set; }

        /// <summary>Gets or sets the proximity m.</summary>
        [Column(DatabaseIdentifiers.ColumnProximityM)]
        public double? ProximityM { get; set; }
    }
}
