namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps the session identity shared by subordinate records.
    /// </summary>
    public abstract class SessionStatisticRow
    {
        /// <summary>Gets or sets the session id.</summary>
        [Column(DatabaseIdentifiers.ColumnSessionId)]
        public string SessionId { get; set; }
    }
}
