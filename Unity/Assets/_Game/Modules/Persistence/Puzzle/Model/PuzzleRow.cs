namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the puzzles relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzles)]
    public sealed class PuzzleRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        [Column(DatabaseIdentifiers.ColumnTitle)]
        public string Title { get; set; }

        /// <summary>Gets or sets the technical difficulty.</summary>
        [Column(DatabaseIdentifiers.ColumnTechnicalDifficulty)]
        public string TechnicalDifficulty { get; set; }
    }
}
