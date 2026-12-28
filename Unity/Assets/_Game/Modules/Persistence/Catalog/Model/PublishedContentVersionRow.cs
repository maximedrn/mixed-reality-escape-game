namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the published_content_versions relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePublishedContentVersions)]
    public sealed class PublishedContentVersionRow
    {
        /// <summary>Gets or sets the content version id.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnContentVersionId)]
        public string ContentVersionId { get; set; }

        /// <summary>Gets or sets the published at utc ms.</summary>
        [Column(DatabaseIdentifiers.ColumnPublishedAtUtcMs)]
        public long PublishedAtUtcMs { get; set; }
    }
}
