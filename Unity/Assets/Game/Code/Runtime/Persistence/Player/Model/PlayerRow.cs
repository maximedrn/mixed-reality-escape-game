namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a local player to the players table.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(PlayerRowConstants.TablePlayers)]
    public sealed class PlayerRow
    {
        /// <summary>Gets or sets the stable player identifier.</summary>
        [PrimaryKey]
        [Column(PlayerRowConstants.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the name displayed in the game.</summary>
        [Column(PlayerRowConstants.ColumnDisplayName)]
        public string DisplayName { get; set; }

        /// <summary>
        /// Gets or sets the creation timestamp in Unix milliseconds.
        /// </summary>
        [Column(PlayerRowConstants.ColumnCreatedAtUtcMs)]
        public long CreatedAtUtcMs { get; set; }
    }
}
