namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the puzzle_audio_actions relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleAudioActions)]
    public sealed class PuzzleAudioActionRow : VersionedRow
    {
        /// <summary>Gets or sets the scenario id.</summary>
        [Column(DatabaseIdentifiers.ColumnScenarioId)]
        public string ScenarioId { get; set; }

        /// <summary>Gets or sets the variant id.</summary>
        [Column(DatabaseIdentifiers.ColumnVariantId)]
        public string VariantId { get; set; }

        /// <summary>Gets or sets the step number.</summary>
        [Column(DatabaseIdentifiers.ColumnStepNumber)]
        public long StepNumber { get; set; }

        /// <summary>Gets or sets the action number.</summary>
        [Column(DatabaseIdentifiers.ColumnActionNumber)]
        public long ActionNumber { get; set; }

        /// <summary>Gets or sets the kind.</summary>
        [Column(DatabaseIdentifiers.ColumnKind)]
        public string Kind { get; set; }

        /// <summary>Gets or sets the audio asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnAudioAssetId)]
        public string AudioAssetId { get; set; }

        /// <summary>Gets or sets the volume.</summary>
        [Column(DatabaseIdentifiers.ColumnVolume)]
        public double Volume { get; set; }

        /// <summary>Gets or sets the source placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnSourcePlacementId)]
        public string SourcePlacementId { get; set; }
    }
}
