namespace Project.Persistence
{
    using Project.Core.Configuration;

    /// <summary>
    /// Contains the messages returned by the database interface.
    /// </summary>
    internal static class DatabaseErrorMessages
    {
        /// <summary>Gets message for an empty database path.</summary>
        internal static string DatabasePathRequired =>
            GameConfiguration.Text(TextId.Database_DatabasePathRequired);

        /// <summary>Gets message for missing initialization scripts.</summary>
        internal static string SchemaResourcesMissing =>
            GameConfiguration.Text(TextId.Database_SchemaResourcesMissing);

        /// <summary>Gets message for an empty player name.</summary>
        internal static string PlayerNameRequired =>
            GameConfiguration.Text(TextId.Database_PlayerNameRequired);

        /// <summary>Gets message for an empty player identifier.</summary>
        internal static string PlayerIdRequired =>
            GameConfiguration.Text(TextId.Database_PlayerIdRequired);

        /// <summary>
        /// Gets message for an incomplete request to rename a player.
        /// </summary>
        internal static string PlayerIdAndNameRequired =>
            GameConfiguration.Text(TextId.Database_PlayerIdAndNameRequired);

        /// <summary>
        /// Gets message for invalid leaderboard filters or limits.
        /// </summary>
        internal static string InvalidLeaderboardRequest =>
            GameConfiguration.Text(TextId.Database_InvalidLeaderboardRequest);

        /// <summary>
        /// Gets message for an empty catalog version identifier.
        /// </summary>
        internal static string CatalogVersionRequired =>
            GameConfiguration.Text(TextId.Database_CatalogVersionRequired);

        /// <summary>
        /// Gets message for the absence of an active catalog.
        /// </summary>
        internal static string ActiveCatalogNotFound =>
            GameConfiguration.Text(TextId.Database_ActiveCatalogNotFound);

        /// <summary>Gets message for an empty session identifier.</summary>
        internal static string SessionIdRequired =>
            GameConfiguration.Text(TextId.Database_SessionIdRequired);

        /// <summary>
        /// Gets message for a missing session or session identifier on save.
        /// </summary>
        internal static string FinishedSessionRequired =>
            GameConfiguration.Text(TextId.Database_FinishedSessionRequired);

        /// <summary>
        /// Gets message for measurements referring to a different session.
        /// </summary>
        internal static string MeasurementsMismatch =>
            GameConfiguration.Text(TextId.Database_MeasurementsMismatch);

        /// <summary>
        /// Formats the message for an unsupported schema version.
        /// </summary>
        /// <param name="version">The stored schema version.</param>
        /// <returns>The error message.</returns>
        internal static string UnsupportedSchema(int version)
        {
            return GameConfiguration.Format(
                TextId.Database_UnsupportedSchema,
                version
            );
        }

        /// <summary>Formats the message for a missing player.</summary>
        /// <param name="playerId">The requested player identifier.</param>
        /// <returns>The error message.</returns>
        internal static string PlayerNotFound(string playerId)
        {
            return GameConfiguration.Format(
                TextId.Database_PlayerNotFound,
                playerId
            );
        }

        /// <summary>
        /// Formats the message for a missing catalog version.
        /// </summary>
        /// <param name="versionId">
        /// The requested catalog version identifier.
        /// </param>
        /// <returns>The error message.</returns>
        internal static string CatalogVersionNotFound(string versionId)
        {
            return GameConfiguration.Format(
                TextId.Database_CatalogVersionNotFound,
                versionId
            );
        }

        /// <summary>Formats the message for a missing session.</summary>
        /// <param name="sessionId">The requested session identifier.</param>
        /// <returns>The error message.</returns>
        internal static string SessionNotFound(string sessionId)
        {
            return GameConfiguration.Format(
                TextId.Database_SessionNotFound,
                sessionId
            );
        }

        /// <summary>
        /// Selects a message for a failed SQLite or file system operation.
        /// </summary>
        /// <param name="code">
        /// The error code determined from the failure.
        /// </param>
        /// <returns>The error message.</returns>
        internal static string ForOperationFailure(DatabaseErrorCode code)
        {
            return code switch
            {
                DatabaseErrorCode.InvalidInput => GameConfiguration.Text(
                    TextId.Database_InvalidArgument
                ),
                DatabaseErrorCode.Busy => GameConfiguration.Text(
                    TextId.Database_Busy
                ),
                DatabaseErrorCode.Constraint => GameConfiguration.Text(
                    TextId.Database_Rejected
                ),
                _ => GameConfiguration.Text(TextId.Database_OperationFailed),
            };
        }
    }
}
