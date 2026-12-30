namespace Project.Persistence
{
    /// <summary>
    /// Bundled SQL copied before the SQLite work leaves Unity.
    /// </summary>
    internal sealed class DatabaseScripts
    {
        /// <summary>Gets or sets the baseline schema.</summary>
        internal string Schema { get; set; }

        /// <summary>Gets or sets the baseline catalog.</summary>
        internal string Seed { get; set; }

        /// <summary>Gets or sets the configuration migration.</summary>
        internal string Configuration { get; set; }

        /// <summary>Gets or sets the local results migration.</summary>
        internal string LocalResults { get; set; }

        /// <summary>Gets or sets the active language migration.</summary>
        internal string ActiveLanguage { get; set; }
    }
}
