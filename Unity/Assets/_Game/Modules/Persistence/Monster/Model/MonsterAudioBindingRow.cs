namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the monster_audio_bindings relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterAudioBindings)]
    public sealed class MonsterAudioBindingRow : VersionedRow
    {
        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        [Column(DatabaseIdentifiers.ColumnEvent)]
        public string Event { get; set; }

        /// <summary>Gets or sets the slot.</summary>
        [Column(DatabaseIdentifiers.ColumnSlot)]
        public long Slot { get; set; }

        /// <summary>Gets or sets the audio asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnAudioAssetId)]
        public string AudioAssetId { get; set; }

        /// <summary>Gets or sets the volume.</summary>
        [Column(DatabaseIdentifiers.ColumnVolume)]
        public double Volume { get; set; }
    }
}
