namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps the content version shared by catalog rows.</summary>
    public abstract class VersionedRow
    {
        /// <summary>Gets or sets the content version id.</summary>
        [Column(DatabaseIdentifiers.ColumnContentVersionId)]
        public string ContentVersionId { get; set; }
    }
}
