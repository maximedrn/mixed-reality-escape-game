namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the physics_profiles relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePhysicsProfiles)]
    public sealed class PhysicsProfileRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the min impact speed mps.</summary>
        [Column(DatabaseIdentifiers.ColumnMinImpactSpeedMps)]
        public double MinImpactSpeedMps { get; set; }

        /// <summary>Gets or sets the noise per mps.</summary>
        [Column(DatabaseIdentifiers.ColumnNoisePerMps)]
        public double NoisePerMps { get; set; }
    }
}
