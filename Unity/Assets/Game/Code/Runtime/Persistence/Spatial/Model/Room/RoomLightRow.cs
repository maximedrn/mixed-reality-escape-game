namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the room_lights relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRoomLights)]
    public sealed class RoomLightRow : VersionedRow
    {
        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the anchor id.</summary>
        [Column(DatabaseIdentifiers.ColumnAnchorId)]
        public string AnchorId { get; set; }

        /// <summary>Gets or sets the intensity.</summary>
        [Column(DatabaseIdentifiers.ColumnIntensity)]
        public double Intensity { get; set; }

        /// <summary>Gets or sets the range m.</summary>
        [Column(DatabaseIdentifiers.ColumnRangeM)]
        public double RangeM { get; set; }

        /// <summary>Gets or sets the red.</summary>
        [Column(DatabaseIdentifiers.ColumnRed)]
        public double Red { get; set; }

        /// <summary>Gets or sets the green.</summary>
        [Column(DatabaseIdentifiers.ColumnGreen)]
        public double Green { get; set; }

        /// <summary>Gets or sets the blue.</summary>
        [Column(DatabaseIdentifiers.ColumnBlue)]
        public double Blue { get; set; }
    }
}
