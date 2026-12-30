namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the interaction_profiles relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableInteractionProfiles)]
    public sealed class InteractionProfileRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the grab distance m.</summary>
        [Column(DatabaseIdentifiers.ColumnGrabDistanceM)]
        public double GrabDistanceM { get; set; }

        /// <summary>Gets or sets the pinch distance m.</summary>
        [Column(DatabaseIdentifiers.ColumnPinchDistanceM)]
        public double PinchDistanceM { get; set; }

        /// <summary>Gets or sets the press distance m.</summary>
        [Column(DatabaseIdentifiers.ColumnPressDistanceM)]
        public double PressDistanceM { get; set; }

        /// <summary>Gets or sets the open hand confidence.</summary>
        [Column(DatabaseIdentifiers.ColumnOpenHandConfidence)]
        public double OpenHandConfidence { get; set; }

        /// <summary>Gets or sets the closed hand confidence.</summary>
        [Column(DatabaseIdentifiers.ColumnClosedHandConfidence)]
        public double ClosedHandConfidence { get; set; }

        /// <summary>Gets or sets the pinch confidence.</summary>
        [Column(DatabaseIdentifiers.ColumnPinchConfidence)]
        public double PinchConfidence { get; set; }

        /// <summary>Gets or sets the point confidence.</summary>
        [Column(DatabaseIdentifiers.ColumnPointConfidence)]
        public double PointConfidence { get; set; }

        /// <summary>Gets or sets the gesture stabilization ms.</summary>
        [Column(DatabaseIdentifiers.ColumnGestureStabilizationMs)]
        public long GestureStabilizationMs { get; set; }

        /// <summary>Gets or sets the max charge ms.</summary>
        [Column(DatabaseIdentifiers.ColumnMaxChargeMs)]
        public long MaxChargeMs { get; set; }

        /// <summary>
        /// Gets or sets the maximum assisted launch speed in metres per second.
        /// </summary>
        [Column(DatabaseIdentifiers.ColumnMaxThrowSpeedMps)]
        public double MaxThrowSpeedMps { get; set; }

        /// <summary>Gets or sets the aim smoothing ms.</summary>
        [Column(DatabaseIdentifiers.ColumnAimSmoothingMs)]
        public long AimSmoothingMs { get; set; }
    }
}
