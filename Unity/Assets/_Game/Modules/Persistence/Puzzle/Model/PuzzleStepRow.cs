namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the puzzle_steps relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleSteps)]
    public sealed class PuzzleStepRow : VersionedRow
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

        /// <summary>Gets or sets the label.</summary>
        [Column(DatabaseIdentifiers.ColumnLabel)]
        public string Label { get; set; }

        /// <summary>Gets or sets the instruction.</summary>
        [Column(DatabaseIdentifiers.ColumnInstruction)]
        public string Instruction { get; set; }
    }
}
