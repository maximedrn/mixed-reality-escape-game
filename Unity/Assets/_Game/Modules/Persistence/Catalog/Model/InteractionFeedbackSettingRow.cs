namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the interaction_feedback_settings relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableInteractionFeedbackSettings)]
    public sealed class InteractionFeedbackSettingRow : VersionedRow
    {
        /// <summary>Gets or sets the interaction profile id.</summary>
        [Column(DatabaseIdentifiers.ColumnInteractionProfileId)]
        public string InteractionProfileId { get; set; }

        /// <summary>Gets or sets the target kind.</summary>
        [Column(DatabaseIdentifiers.ColumnTargetKind)]
        public string TargetKind { get; set; }

        /// <summary>Gets or sets the red.</summary>
        [Column(DatabaseIdentifiers.ColumnRed)]
        public double Red { get; set; }

        /// <summary>Gets or sets the green.</summary>
        [Column(DatabaseIdentifiers.ColumnGreen)]
        public double Green { get; set; }

        /// <summary>Gets or sets the blue.</summary>
        [Column(DatabaseIdentifiers.ColumnBlue)]
        public double Blue { get; set; }

        /// <summary>Gets or sets the intensity.</summary>
        [Column(DatabaseIdentifiers.ColumnIntensity)]
        public double Intensity { get; set; }
    }
}
