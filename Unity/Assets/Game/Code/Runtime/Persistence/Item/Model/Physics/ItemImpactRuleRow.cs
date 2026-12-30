namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the item_impact_rules relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableItemImpactRules)]
    public sealed class ItemImpactRuleRow : VersionedRow
    {
        /// <summary>Gets or sets the item id.</summary>
        [Column(DatabaseIdentifiers.ColumnItemId)]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the effect id.</summary>
        [Column(DatabaseIdentifiers.ColumnEffectId)]
        public string EffectId { get; set; }

        /// <summary>Gets or sets the min strength kg mps.</summary>
        [Column(DatabaseIdentifiers.ColumnMinStrengthKgMps)]
        public double MinStrengthKgMps { get; set; }

        /// <summary>Gets or sets the base duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnBaseDurationMs)]
        public long? BaseDurationMs { get; set; }
    }
}
