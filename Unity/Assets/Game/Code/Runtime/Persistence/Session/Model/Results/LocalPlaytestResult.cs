namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;
    using static Project.Persistence.Constants.LocalResultConstants;

    /// <summary>A completed run in a locally calibrated room.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(Table)]
    public sealed class LocalPlaytestResult
    {
        /// <summary>Gets or sets the stable session identifier.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the local room identity.</summary>
        [Column(RoomKey)]
        public string Room { get; set; }

        /// <summary>Gets or sets the build used for the run.</summary>
        [Column(BuildVersion)]
        public string Version { get; set; }

        /// <summary>Gets or sets the difficulty at the start.</summary>
        [Column(DifficultyKey)]
        public string Difficulty { get; set; }

        /// <summary>Gets or sets whether the player won or lost.</summary>
        [Column(DatabaseIdentifiers.ColumnOutcome)]
        public string Outcome { get; set; }

        /// <summary>Gets or sets the UTC start in Unix milliseconds.</summary>
        [Column(DatabaseIdentifiers.ColumnStartedAtUtcMs)]
        public long StartedAtUtcMs { get; set; }

        /// <summary>Gets or sets the UTC finish in Unix milliseconds.</summary>
        [Column(DatabaseIdentifiers.ColumnFinishedAtUtcMs)]
        public long FinishedAtUtcMs { get; set; }

        /// <summary>Gets or sets playing time with pauses excluded.</summary>
        [Column(DatabaseIdentifiers.ColumnDurationMs)]
        public long DurationMs { get; set; }

        /// <summary>Gets or sets the number of revealed hints.</summary>
        [Column(HintCount)]
        public int HintsUsed { get; set; }
    }
}
