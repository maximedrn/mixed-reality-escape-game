namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps the ruleset identity of session statistics.</summary>
    public abstract class RulesetStatisticRow : SessionStatisticRow
    {
        /// <summary>Gets or sets the content version id.</summary>
        [Column(DatabaseIdentifiers.ColumnContentVersionId)]
        public string ContentVersionId { get; set; }

        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }
    }
}
