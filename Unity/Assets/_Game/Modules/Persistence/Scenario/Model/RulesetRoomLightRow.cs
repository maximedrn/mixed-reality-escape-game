namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the ruleset_room_lights relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRulesetRoomLights)]
    public sealed class RulesetRoomLightRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the light id.</summary>
        [Column(DatabaseIdentifiers.ColumnLightId)]
        public string LightId { get; set; }
    }
}
