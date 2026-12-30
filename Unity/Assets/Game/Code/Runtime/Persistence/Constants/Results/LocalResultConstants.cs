namespace Project.Persistence.Constants
{
    /// <summary>Storage identifiers for unranked local playtests.</summary>
    internal static class LocalResultConstants
    {
        /// <summary>Table independent from published scenarios.</summary>
        internal const string Table = "local_playtest_results";

        /// <summary>Local room key column.</summary>
        internal const string RoomKey = "room_key";

        /// <summary>Application build version column.</summary>
        internal const string BuildVersion = "build_version";

        /// <summary>Active run difficulty column.</summary>
        internal const string DifficultyKey = "difficulty";

        /// <summary>Revealed hints column.</summary>
        internal const string HintCount = "hints_used";

        /// <summary>Ignore only a repeated save of the same session.</summary>
        internal const string InsertOnce =
            "INSERT INTO local_playtest_results (id, room_key, build_version, "
            + "difficulty, outcome, started_at_utc_ms, finished_at_utc_ms, "
            + "duration_ms, hints_used) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?) "
            + "ON CONFLICT(id) DO NOTHING;";
    }
}
