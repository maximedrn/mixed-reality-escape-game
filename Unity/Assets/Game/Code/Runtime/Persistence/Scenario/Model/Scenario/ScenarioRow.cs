namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the scenarios relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableScenarios)]
    public sealed class ScenarioRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the label.</summary>
        [Column(DatabaseIdentifiers.ColumnLabel)]
        public string Label { get; set; }

        /// <summary>Gets or sets the player spawn anchor id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlayerSpawnAnchorId)]
        public string PlayerSpawnAnchorId { get; set; }

        /// <summary>Gets or sets the exit anchor id.</summary>
        [Column(DatabaseIdentifiers.ColumnExitAnchorId)]
        public string ExitAnchorId { get; set; }

        /// <summary>Gets or sets the interaction profile id.</summary>
        [Column(DatabaseIdentifiers.ColumnInteractionProfileId)]
        public string InteractionProfileId { get; set; }

        /// <summary>Gets or sets the physics profile id.</summary>
        [Column(DatabaseIdentifiers.ColumnPhysicsProfileId)]
        public string PhysicsProfileId { get; set; }
    }
}
