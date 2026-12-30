namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the room_calibration_settings relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRoomCalibrationSettings)]
    public sealed class RoomCalibrationSettingRow : VersionedRow
    {
        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the min fixed markers.</summary>
        [Column(DatabaseIdentifiers.ColumnMinFixedMarkers)]
        public long MinFixedMarkers { get; set; }

        /// <summary>Gets or sets the position tolerance m.</summary>
        [Column(DatabaseIdentifiers.ColumnPositionToleranceM)]
        public double PositionToleranceM { get; set; }

        /// <summary>Gets or sets the rotation tolerance deg.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationToleranceDeg)]
        public double RotationToleranceDeg { get; set; }

        /// <summary>Gets or sets the detection timeout ms.</summary>
        [Column(DatabaseIdentifiers.ColumnDetectionTimeoutMs)]
        public long DetectionTimeoutMs { get; set; }
    }
}
