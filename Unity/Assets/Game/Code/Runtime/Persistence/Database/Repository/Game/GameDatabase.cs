[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace Project.Persistence
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Newtonsoft.Json;
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Persistence.Constants;
    using SQLite;
    using UnityEngine;
    using static Project.Persistence.Constants.GameDatabaseConstants;

    /// <content>
    /// Initializes SQLite and implements the typed game database interface.
    /// </content>
    public sealed partial class GameDatabase : IGameDatabase
    {
        private readonly string _databasePath;
        private readonly ConfigurationDocuments _configuration;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameDatabase"/> class.
        /// </summary>
        /// <param name="databasePath">
        /// The path of an initialized database.
        /// </param>
        /// <param name="configuration">The stored game configuration.</param>
        private GameDatabase(
            string databasePath,
            ConfigurationDocuments configuration
        )
        {
            this._databasePath = databasePath;
            this._configuration = configuration;
        }

        /// <summary>
        /// Gets the database opened during application startup.
        /// </summary>
        public static IGameDatabase LocalDatabase { get; private set; }

        /// <summary>
        /// Opens the game's database in Unity's persistent data directory.
        /// </summary>
        /// <returns>The game database or a database error.</returns>
        public static Task<Result<IGameDatabase, DatabaseError>> OpenAsync()
        {
            return OpenAsync(
                Path.Combine(Application.persistentDataPath, DatabaseFileName),
                true
            );
        }

        /// <summary>
        /// Opens a database file and initializes its catalog on first use.
        /// </summary>
        /// <param name="databasePath">
        /// The path of the writable SQLite file.
        /// </param>
        /// <returns>The game database or a database error.</returns>
        public static Task<Result<IGameDatabase, DatabaseError>> OpenAsync(
            string databasePath
        ) => OpenAsync(databasePath, false);

        /// <summary>Opens async.</summary>
        /// <param name="databasePath">The database path.</param>
        /// <param name="documents">The documents.</param>
        /// <returns>
        /// The resulting task&lt;result&lt;i game database, database
        /// error&gt;&gt;.
        /// </returns>
        internal static Task<Result<IGameDatabase, DatabaseError>> OpenAsync(
            string databasePath,
            ConfigurationDocuments documents
        ) => OpenAsync(databasePath, false, documents);

        /// <summary>Opens async.</summary>
        /// <param name="databasePath">The database path.</param>
        /// <param name="publishSource">Whether to use publish source.</param>
        /// <param name="supplied">The supplied.</param>
        /// <returns>
        /// The resulting task&lt;result&lt;i game database, database
        /// error&gt;&gt;.
        /// </returns>
        private static Task<Result<IGameDatabase, DatabaseError>> OpenAsync(
            string databasePath,
            bool publishSource,
            ConfigurationDocuments supplied = null
        )
        {
            if (string.IsNullOrWhiteSpace(databasePath))
            {
                return FailedAsync<IGameDatabase>(
                    DatabaseErrorCode.InvalidInput,
                    DatabaseErrorMessages.DatabasePathRequired
                );
            }

            // Unity text assets are read on the calling thread before starting
            // the SQLite job.
            DatabaseScripts scripts = new DatabaseScripts
            {
                Schema = LoadSql(SchemaResource),
                Seed = LoadSql(SeedResource),
                Configuration = LoadSql(MigrationResource),
                LocalResults = LoadSql(LocalResultsMigrationResource),
                ActiveLanguage = LoadSql(ActiveLanguageMigrationResource),
            };
            ConfigurationDocuments documents;
            ConfigurationSnapshot snapshot;
            try
            {
                documents = supplied ?? ConfigurationResources.Read();
                snapshot = ConfigurationResources.Parse(documents);
                if (publishSource && !GameConfiguration.DatabaseReady)
                {
                    GameConfiguration.PublishSource(snapshot);
                }
            }
            catch (Exception exception)
                when (exception
                        is FormatException
                            or JsonException
                            or OverflowException
                            or InvalidOperationException
                            or ArgumentException
                            or IOException
                            or UnauthorizedAccessException
                )
            {
                return Task.FromResult(
                    Result<IGameDatabase, DatabaseError>.Fail(
                        new DatabaseError(
                            DatabaseErrorCode.MissingResource,
                            ConfigurationFailureMessage(),
                            exception.Message
                        )
                    )
                );
            }

            return RunAsync(() =>
                OpenDatabase(databasePath, scripts, documents, snapshot)
            );
        }

        /// <summary>Computes configuration failure message.</summary>
        /// <returns>The resulting string.</returns>
        private static string ConfigurationFailureMessage()
        {
            try
            {
                return GameConfiguration.Text(
                    TextId.Database_ConfigurationInvalid
                );
            }
            catch (Exception exception)
                when (exception
                        is FormatException
                            or JsonException
                            or InvalidOperationException
                            or ArgumentException
                            or OverflowException
                )
            {
                return ConfigurationProtocol.InvalidDocument;
            }
        }

        /// <summary>
        /// Prepares the default database when gameplay starts.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad
        )]
        private static void InitializeLocalDatabase()
        {
            LocalDatabase = null;
            _ = ReportInitializationAsync();
        }

        /// <summary>
        /// Reports a failed startup initialization in the Unity log.
        /// </summary>
        /// <returns>The task that observes the initialization.</returns>
        private static async Task ReportInitializationAsync()
        {
            Result<IGameDatabase, DatabaseError> result = await OpenAsync();
            if (result.TryGetError(out DatabaseError error))
            {
                string message = error.Message;
                if (!string.IsNullOrEmpty(error.TechnicalDetails))
                {
                    message += Environment.NewLine + error.TechnicalDetails;
                }

                GameConfiguration.MarkInitializationFailed();
                Debug.LogError(message);
            }
            else if (
                result.TryGetValue(out IGameDatabase database)
                && database is GameDatabase initialized
            )
            {
                LocalDatabase = initialized;
                GameConfiguration.PublishDatabase(
                    ConfigurationResources.Parse(initialized._configuration)
                );
            }
        }

        /// <summary>
        /// Initializes the schema and initial data together when the database
        /// is new.
        /// </summary>
        /// <param name="databasePath">
        /// The path of the writable SQLite file.
        /// </param>
        /// <param name="scripts">
        /// The packaged schema, seed and upgrades.
        /// </param>
        /// <param name="source">
        /// The packaged or overridden configuration documents.
        /// </param>
        /// <param name="snapshot">
        /// The validated configuration snapshot to persist.
        /// </param>
        /// <returns>The initialized database or a storage error.</returns>
        private static Result<IGameDatabase, DatabaseError> OpenDatabase(
            string databasePath,
            DatabaseScripts scripts,
            ConfigurationDocuments source,
            ConfigurationSnapshot snapshot
        )
        {
            string fullPath = Path.GetFullPath(databasePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            using SQLiteConnection connection = new SQLiteConnection(fullPath);
            connection.Execute(ForeignKeysPragma);
            int version = connection.ExecuteScalar<int>(SchemaVersionPragma);
            if (version < 0 || version > SupportedSchemaVersion)
            {
                return UnsupportedDatabase(version);
            }

            // Recheck under the write lock in case another connection
            // initialized the file.
            connection.Execute(GameDatabaseConstants.BeginTransaction);
            try
            {
                version = connection.ExecuteScalar<int>(SchemaVersionPragma);
                if (version < 0 || version > SupportedSchemaVersion)
                {
                    connection.Execute(GameDatabaseConstants.CommitTransaction);
                    return UnsupportedDatabase(version);
                }

                if (SchemaResourcesMissing(version, scripts))
                {
                    connection.Execute(
                        GameDatabaseConstants.RollbackTransaction
                    );
                    return Failure<IGameDatabase>(
                        DatabaseErrorCode.MissingResource,
                        DatabaseErrorMessages.SchemaResourcesMissing
                    );
                }

                if (version == 0)
                {
                    connection.ExecuteScript(scripts.Schema);
                    connection.ExecuteScript(scripts.Seed);
                }

                if (version < ConfigurationSchemaVersion)
                {
                    connection.ExecuteScript(scripts.Configuration);
                }

                if (version < LocalResultsSchemaVersion)
                {
                    connection.ExecuteScript(scripts.LocalResults);
                }

                if (version < SupportedSchemaVersion)
                {
                    connection.ExecuteScript(scripts.ActiveLanguage);
                }

                ConfigurationDocuments loaded = new ConfigurationDocuments(
                    SynchronizeDocument(
                        connection,
                        ConfigurationProtocol.SettingsKind,
                        source.Settings,
                        out _
                    ),
                    SynchronizeDocument(
                        connection,
                        ConfigurationProtocol.LanguageKind,
                        source.Language,
                        out bool languageChanged
                    ),
                    source.Locale
                );
                if (languageChanged)
                {
                    SynchronizeCatalogLabels(connection, snapshot);
                }

                connection.Execute(GameDatabaseConstants.CommitTransaction);
                return Result<IGameDatabase, DatabaseError>.Ok(
                    new GameDatabase(fullPath, loaded)
                );
            }
            catch
            {
                try
                {
                    connection.Execute(
                        GameDatabaseConstants.RollbackTransaction
                    );
                }
                catch (SQLiteException)
                {
                    // SQLite may have already aborted the transaction. Disposal
                    // closes the connection while preserving the original
                    // error.
                }

                throw;
            }
        }

        /// <summary>
        /// Checks for scripts required to upgrade the current schema.
        /// </summary>
        /// <param name="version">The schema version read from SQLite.</param>
        /// <param name="scripts">
        /// The packaged schema, seed and upgrades.
        /// </param>
        /// <returns>Whether a required script was unavailable.</returns>
        private static bool SchemaResourcesMissing(
            int version,
            DatabaseScripts scripts
        ) =>
            (version == 0 && (scripts.Schema == null || scripts.Seed == null))
            || (
                version < ConfigurationSchemaVersion
                && scripts.Configuration == null
            )
            || (
                version < LocalResultsSchemaVersion
                && scripts.LocalResults == null
            )
            || (
                version < SupportedSchemaVersion
                && scripts.ActiveLanguage == null
            );

        /// <summary>
        /// Rejects database versions that this build cannot migrate.
        /// </summary>
        /// <param name="version">The schema version read from SQLite.</param>
        /// <returns>The schema version error.</returns>
        private static Result<IGameDatabase, DatabaseError> UnsupportedDatabase(
            int version
        ) =>
            Failure<IGameDatabase>(
                DatabaseErrorCode.UnsupportedSchema,
                DatabaseErrorMessages.UnsupportedSchema(version)
            );

        /// <summary>Computes synchronize document.</summary>
        /// <param name="connection">The connection.</param>
        /// <param name="kind">The kind.</param>
        /// <param name="content">The content.</param>
        /// <param name="changed">Receives the changed.</param>
        /// <returns>The resulting string.</returns>
        private static string SynchronizeDocument(
            SQLiteConnection connection,
            string kind,
            string content,
            out bool changed
        )
        {
            string hash = ConfigurationDocuments.Hash(content);
            string active = connection.ExecuteScalar<string>(
                GameDatabaseConstants.SelectActiveDocumentHash,
                kind
            );
            changed = !string.Equals(active, hash, StringComparison.Ordinal);
            if (changed)
            {
                connection.Execute(
                    GameDatabaseConstants.InsertConfigurationDocument,
                    kind,
                    hash,
                    content
                );
                connection.Execute(
                    GameDatabaseConstants.ActivateConfigurationDocument,
                    kind,
                    hash
                );
            }

            string stored = connection.ExecuteScalar<string>(
                GameDatabaseConstants.ReadActiveConfigurationDocument,
                kind
            );
            if (stored == null || ConfigurationDocuments.Hash(stored) != hash)
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            return stored;
        }

        /// <summary>Computes synchronize catalog labels.</summary>
        /// <param name="connection">The connection.</param>
        /// <param name="snapshot">
        /// The captured state used by the operation.
        /// </param>
        private static void SynchronizeCatalogLabels(
            SQLiteConnection connection,
            ConfigurationSnapshot snapshot
        )
        {
            connection.Execute(
                CatalogLabelConstants.UpdateVersion,
                snapshot.Text(TextId.Catalog_ContentVersions_Documentation001),
                CatalogLabelConstants.CatalogVersion
            );
            UpdateCatalogLabels(
                connection,
                snapshot,
                CatalogLabelConstants.UpdateDifficulties,
                CatalogLabelConstants.Difficulties
            );
            UpdateCatalogLabels(
                connection,
                snapshot,
                CatalogLabelConstants.UpdateItems,
                CatalogLabelConstants.Items
            );
            UpdateCatalogLabels(
                connection,
                snapshot,
                CatalogLabelConstants.UpdatePuzzles,
                CatalogLabelConstants.Puzzles
            );
            UpdateCatalogLabels(
                connection,
                snapshot,
                CatalogLabelConstants.UpdateMonsters,
                CatalogLabelConstants.Monsters
            );
        }

        /// <summary>Updates catalog labels.</summary>
        /// <param name="connection">The connection.</param>
        /// <param name="snapshot">
        /// The captured state used by the operation.
        /// </param>
        /// <param name="update">The update.</param>
        /// <param name="labels">The labels.</param>
        private static void UpdateCatalogLabels(
            SQLiteConnection connection,
            ConfigurationSnapshot snapshot,
            string update,
            (TextId Text, string Id)[] labels
        )
        {
            foreach ((TextId Text, string Id) label in labels)
            {
                connection.Execute(
                    update,
                    snapshot.Text(label.Text),
                    CatalogLabelConstants.CatalogVersion,
                    label.Id
                );
            }
        }

        /// <summary>
        /// Reads a SQL script packaged as a Unity text asset.
        /// </summary>
        /// <param name="resourcePath">
        /// The path relative to a Resources folder.
        /// </param>
        /// <returns>The script text, if present.</returns>
        private static string LoadSql(string resourcePath)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            return asset == null ? null : asset.text;
        }

        /// <summary>
        /// Runs SQLite work off the Unity thread and observes its completion.
        /// </summary>
        /// <typeparam name="T">The successful value type.</typeparam>
        /// <param name="operation">The database work to schedule.</param>
        /// <returns>A task producing a typed result.</returns>
        private static Task<Result<T, DatabaseError>> RunAsync<T>(
            Func<Result<T, DatabaseError>> operation
        )
        {
            return Task.Run(operation)
                .ContinueWith(
                    CompleteOperation<T>,
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default
                )
                .Unwrap();
        }

        /// <summary>
        /// Converts a failed SQLite-net task into the project's result type.
        /// </summary>
        /// <typeparam name="T">The successful value type.</typeparam>
        /// <param name="operation">The completed database task.</param>
        /// <returns>The database result.</returns>
        private static Task<Result<T, DatabaseError>> CompleteOperation<T>(
            Task<Result<T, DatabaseError>> operation
        )
        {
            if (operation.IsCompletedSuccessfully)
            {
                return operation;
            }

            Exception exception = operation.Exception?.GetBaseException();
            DatabaseErrorCode code = DatabaseErrorCode.Storage;
            if (exception is SQLiteException sqlite)
            {
                code = sqlite.Result switch
                {
                    SQLite3.Result.Constraint => DatabaseErrorCode.Constraint,
                    SQLite3.Result.Busy or SQLite3.Result.Locked =>
                        DatabaseErrorCode.Busy,
                    _ => DatabaseErrorCode.Storage,
                };
            }
            else if (exception is ArgumentException)
            {
                code = DatabaseErrorCode.InvalidInput;
            }

            return Task.FromResult(
                Result<T, DatabaseError>.Fail(
                    new DatabaseError(
                        code,
                        DatabaseErrorMessages.ForOperationFailure(code),
                        exception?.Message
                    )
                )
            );
        }

        /// <summary>Produces a failed database result.</summary>
        /// <typeparam name="T">The successful value type.</typeparam>
        /// <param name="code">The kind of database failure.</param>
        /// <param name="message">The reason for the failure.</param>
        /// <returns>The failed result.</returns>
        private static Result<T, DatabaseError> Failure<T>(
            DatabaseErrorCode code,
            string message
        )
        {
            return Result<T, DatabaseError>.Fail(
                new DatabaseError(code, message)
            );
        }

        /// <summary>
        /// Produces an already completed task containing a database error.
        /// </summary>
        /// <typeparam name="T">The successful value type.</typeparam>
        /// <param name="code">The kind of database failure.</param>
        /// <param name="message">The reason for the failure.</param>
        /// <returns>The completed failed result.</returns>
        private static Task<Result<T, DatabaseError>> FailedAsync<T>(
            DatabaseErrorCode code,
            string message
        )
        {
            return Task.FromResult(Failure<T>(code, message));
        }

        /// <summary>
        /// Runs a typed operation on a connection owned by the worker.
        /// </summary>
        /// <typeparam name="T">The successful value type.</typeparam>
        /// <param name="operation">
        /// The operation using the open SQLite connection.
        /// </param>
        /// <returns>The asynchronous result of the operation.</returns>
        private Task<Result<T, DatabaseError>> WithConnectionAsync<T>(
            Func<SQLiteConnection, Result<T, DatabaseError>> operation
        )
        {
            return RunAsync(() =>
            {
                using SQLiteConnection connection = new SQLiteConnection(
                    this._databasePath,
                    SQLiteOpenFlags.ReadWrite
                );
                connection.Execute(ForeignKeysPragma);
                return operation(connection);
            });
        }

        /// <summary>
        /// Runs an ORM query and returns its value on success.
        /// </summary>
        /// <typeparam name="T">The successful value type.</typeparam>
        /// <param name="query">
        /// The query using the open SQLite connection.
        /// </param>
        /// <returns>The asynchronous result of the query.</returns>
        private Task<Result<T, DatabaseError>> QueryAsync<T>(
            Func<SQLiteConnection, T> query
        )
        {
            return this.WithConnectionAsync(connection =>
                Result<T, DatabaseError>.Ok(query(connection))
            );
        }
    }
}
