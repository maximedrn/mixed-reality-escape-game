namespace Project.Interface
{
    using System.Threading.Tasks;
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Persistence;
    using UnityEngine;

    /// <summary>Keeps persistence outside the session transition.</summary>
    internal static class LocalRunRecorder
    {
        /// <summary>Write a finished run without blocking the game.</summary>
        /// <param name="result">
        /// Snapshot captured before leaving the result.
        /// </param>
        /// <returns>Task for reporting persistence status.</returns>
        internal static async Task SaveAsync(LocalPlaytestResult result)
        {
            if (Application.isBatchMode)
            {
                return;
            }

            IGameDatabase database = GameDatabase.LocalDatabase;
            if (database == null)
            {
                Result<IGameDatabase, DatabaseError> opened =
                    await GameDatabase.OpenAsync();
                if (!opened.TryGetValue(out database))
                {
                    Debug.LogWarning(
                        GameConfiguration.Text(TextId.Result_LocalSaveFailed)
                    );
                    return;
                }
            }

            Result<Unit, DatabaseError> saved =
                await database.SaveLocalResultAsync(result);
            if (saved.TryGetError(out _))
            {
                Debug.LogWarning(
                    GameConfiguration.Text(TextId.Result_LocalSaveFailed)
                );
                return;
            }

            Debug.Log(GameConfiguration.Text(TextId.Result_LocalSaved));
        }
    }
}
