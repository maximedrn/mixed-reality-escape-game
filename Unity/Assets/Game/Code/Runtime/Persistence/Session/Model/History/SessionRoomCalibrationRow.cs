namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the session_room_calibrations relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableSessionRoomCalibrations)]
    public sealed class SessionRoomCalibrationRow : SessionStatisticRow
    {
        /// <summary>Gets or sets the duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnDurationMs)]
        public long DurationMs { get; set; }

        /// <summary>Gets or sets the fixed markers seen.</summary>
        [Column(DatabaseIdentifiers.ColumnFixedMarkersSeen)]
        public long FixedMarkersSeen { get; set; }

        /// <summary>Gets or sets the position error m.</summary>
        [Column(DatabaseIdentifiers.ColumnPositionErrorM)]
        public double? PositionErrorM { get; set; }

        /// <summary>Gets or sets the rotation error deg.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationErrorDeg)]
        public double? RotationErrorDeg { get; set; }
    }
}
