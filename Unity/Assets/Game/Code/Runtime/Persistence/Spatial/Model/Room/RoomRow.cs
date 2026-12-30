namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the rooms relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRooms)]
    public sealed class RoomRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the label.</summary>
        [Column(DatabaseIdentifiers.ColumnLabel)]
        public string Label { get; set; }

        /// <summary>Gets or sets the scene asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnSceneAssetId)]
        public string SceneAssetId { get; set; }

        /// <summary>Gets or sets the visible asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnVisibleAssetId)]
        public string VisibleAssetId { get; set; }

        /// <summary>Gets or sets the collision asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnCollisionAssetId)]
        public string CollisionAssetId { get; set; }

        /// <summary>Gets or sets the ambience audio asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnAmbienceAudioAssetId)]
        public string AmbienceAudioAssetId { get; set; }

        /// <summary>Gets or sets the ambience volume.</summary>
        [Column(DatabaseIdentifiers.ColumnAmbienceVolume)]
        public double? AmbienceVolume { get; set; }
    }
}
