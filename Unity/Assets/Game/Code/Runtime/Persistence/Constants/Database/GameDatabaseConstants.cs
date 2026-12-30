namespace Project.Persistence.Constants
{
    /// <summary>Technical literals owned by GameDatabase.</summary>
    internal static class GameDatabaseConstants
    {
        /// <summary>
        /// Value used by GameDatabase.SupportedSchemaVersion.
        /// </summary>
        internal const int SupportedSchemaVersion = 4;

        /// <summary>
        /// First version containing the local results history.
        /// </summary>
        internal const int LocalResultsSchemaVersion = 3;

        /// <summary>First version containing configuration documents.</summary>
        internal const int ConfigurationSchemaVersion = 2;

        /// <summary>Value used by GameDatabase.SchemaVersionPragma.</summary>
        internal const string SchemaVersionPragma = "PRAGMA user_version;";

        /// <summary>Value used by GameDatabase.ForeignKeysPragma.</summary>
        internal const string ForeignKeysPragma = "PRAGMA foreign_keys = ON;";

        /// <summary>Value used by GameDatabase.DatabaseFileName.</summary>
        internal const string DatabaseFileName = "tohannic.db";

        /// <summary>Value used by GameDatabase.SchemaResource.</summary>
        internal const string SchemaResource = "Database/schema.sql";

        /// <summary>Value used by GameDatabase.SeedResource.</summary>
        internal const string SeedResource = "Database/seed.sql";

        /// <summary>Value used by GameDatabase.MigrationResource.</summary>
        internal const string MigrationResource =
            "Database/RuntimeConfigurationMigration.sql";

        /// <summary>Additive migration for the local results history.</summary>
        internal const string LocalResultsMigrationResource =
            "Database/LocalResultsMigration.sql";

        /// <summary>
        /// Migration to a language-neutral active revision slot.
        /// </summary>
        internal const string ActiveLanguageMigrationResource =
            "Database/ActiveLanguageMigration.sql";

        /// <summary>Value used by GameDatabase.OpenDatabase.</summary>
        internal const string BeginTransaction = "BEGIN IMMEDIATE;";

        /// <summary>Value used by GameDatabase.OpenDatabase.</summary>
        internal const string CommitTransaction = "COMMIT;";

        /// <summary>Value used by GameDatabase.OpenDatabase.</summary>
        internal const string RollbackTransaction = "ROLLBACK;";

        /// <summary>Value used by GameDatabase.SynchronizeDocument.</summary>
        internal const string SelectActiveDocumentHash =
            "SELECT source_hash FROM runtime_configuration_active WHERE "
            + "document_kind = ?;";

        /// <summary>Value used by GameDatabase.SynchronizeDocument.</summary>
        internal const string InsertConfigurationDocument =
            "INSERT OR IGNORE INTO "
            + "runtime_configuration_documents(document_kind, source_hash, "
            + "payload) VALUES (?, ?, ?);";

        /// <summary>Value used by GameDatabase.SynchronizeDocument.</summary>
        internal const string ActivateConfigurationDocument =
            "INSERT INTO runtime_configuration_active(document_kind, "
            + "source_hash) VALUES (?, ?) ON CONFLICT(document_kind) DO "
            + "UPDATE SET source_hash = excluded.source_hash;";

        /// <summary>Value used by GameDatabase.SynchronizeDocument.</summary>
        internal const string ReadActiveConfigurationDocument =
            "SELECT d.payload FROM runtime_configuration_documents d JOIN "
            + "runtime_configuration_active a ON a.document_kind = "
            + "d.document_kind AND a.source_hash = d.source_hash WHERE "
            + "d.document_kind = ?;";

        /// <summary>
        /// Value used by GameDatabase.Queries.AddPlayerAsync.
        /// </summary>
        internal const string D = "D";
    }
}
