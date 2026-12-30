namespace Project.Persistence
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Project.Core;
    using Project.Persistence.Constants;

    public sealed partial class GameDatabase
    {
        /// <summary>Save exactly one snapshot for a local session ID.</summary>
        /// <param name="result">Completed run captured by gameplay.</param>
        /// <returns>Result of recording the run.</returns>
        public Task<Result<Unit, DatabaseError>> SaveLocalResultAsync(
            LocalPlaytestResult result
        )
        {
            if (result == null || string.IsNullOrWhiteSpace(result.Id))
            {
                return FailedAsync<Unit>(
                    DatabaseErrorCode.InvalidInput,
                    DatabaseErrorMessages.FinishedSessionRequired
                );
            }

            return this.InTransactionAsync(connection =>
            {
                connection.Execute(
                    LocalResultConstants.InsertOnce,
                    result.Id,
                    result.Room,
                    result.Version,
                    result.Difficulty,
                    result.Outcome,
                    result.StartedAtUtcMs,
                    result.FinishedAtUtcMs,
                    result.DurationMs,
                    result.HintsUsed
                );
                return Result<Unit, DatabaseError>.Ok(Unit.Value);
            });
        }

        /// <summary>Read the local playtest history in finish order.</summary>
        /// <returns>The stored results with the latest run first.</returns>
        public Task<
            Result<IReadOnlyList<LocalPlaytestResult>, DatabaseError>
        > ReadLocalResultsAsync() =>
            this.QueryAsync<IReadOnlyList<LocalPlaytestResult>>(connection =>
                connection
                    .Table<LocalPlaytestResult>()
                    .OrderByDescending(row => row.FinishedAtUtcMs)
                    .ThenBy(row => row.Id)
                    .ToList()
            );
    }
}
