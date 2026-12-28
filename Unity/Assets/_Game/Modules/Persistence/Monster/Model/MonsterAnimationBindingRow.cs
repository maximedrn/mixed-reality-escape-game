namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the monster_animation_bindings relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterAnimationBindings)]
    public sealed class MonsterAnimationBindingRow : VersionedRow
    {
        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the action.</summary>
        [Column(DatabaseIdentifiers.ColumnAction)]
        public string Action { get; set; }

        /// <summary>Gets or sets the slot.</summary>
        [Column(DatabaseIdentifiers.ColumnSlot)]
        public long Slot { get; set; }

        /// <summary>Gets or sets the clip id.</summary>
        [Column(DatabaseIdentifiers.ColumnClipId)]
        public string ClipId { get; set; }

        /// <summary>Gets or sets the playback speed.</summary>
        [Column(DatabaseIdentifiers.ColumnPlaybackSpeed)]
        public double PlaybackSpeed { get; set; }

        /// <summary>Gets or sets the finish timeout ms.</summary>
        [Column(DatabaseIdentifiers.ColumnFinishTimeoutMs)]
        public long? FinishTimeoutMs { get; set; }
    }
}
