namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the monster_profiles relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterProfiles)]
    public sealed class MonsterProfileRow : VersionedRow
    {
        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the difficulty id.</summary>
        [Column(DatabaseIdentifiers.ColumnDifficultyId)]
        public string DifficultyId { get; set; }

        /// <summary>Gets or sets the allows monster.</summary>
        [Column(DatabaseIdentifiers.ColumnAllowsMonster)]
        public long AllowsMonster { get; set; }

        /// <summary>Gets or sets the vision fov deg.</summary>
        [Column(DatabaseIdentifiers.ColumnVisionFovDeg)]
        public double VisionFovDeg { get; set; }

        /// <summary>Gets or sets the investigate distance m.</summary>
        [Column(DatabaseIdentifiers.ColumnInvestigateDistanceM)]
        public double InvestigateDistanceM { get; set; }

        /// <summary>Gets or sets the chase distance m.</summary>
        [Column(DatabaseIdentifiers.ColumnChaseDistanceM)]
        public double ChaseDistanceM { get; set; }

        /// <summary>Gets or sets the attack distance m.</summary>
        [Column(DatabaseIdentifiers.ColumnAttackDistanceM)]
        public double AttackDistanceM { get; set; }

        /// <summary>Gets or sets the vision acquire ms.</summary>
        [Column(DatabaseIdentifiers.ColumnVisionAcquireMs)]
        public long VisionAcquireMs { get; set; }

        /// <summary>Gets or sets the vision lose ms.</summary>
        [Column(DatabaseIdentifiers.ColumnVisionLoseMs)]
        public long VisionLoseMs { get; set; }

        /// <summary>Gets or sets the hearing range m.</summary>
        [Column(DatabaseIdentifiers.ColumnHearingRangeM)]
        public double HearingRangeM { get; set; }

        /// <summary>Gets or sets the hearing threshold.</summary>
        [Column(DatabaseIdentifiers.ColumnHearingThreshold)]
        public double HearingThreshold { get; set; }

        /// <summary>Gets or sets the visual memory ms.</summary>
        [Column(DatabaseIdentifiers.ColumnVisualMemoryMs)]
        public long VisualMemoryMs { get; set; }

        /// <summary>Gets or sets the noise memory ms.</summary>
        [Column(DatabaseIdentifiers.ColumnNoiseMemoryMs)]
        public long NoiseMemoryMs { get; set; }

        /// <summary>Gets or sets the investigate duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnInvestigateDurationMs)]
        public long InvestigateDurationMs { get; set; }

        /// <summary>Gets or sets the investigate distance estimate m.</summary>
        [Column(DatabaseIdentifiers.ColumnInvestigateDistanceEstimateM)]
        public double InvestigateDistanceEstimateM { get; set; }

        /// <summary>Gets or sets the search duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnSearchDurationMs)]
        public long SearchDurationMs { get; set; }

        /// <summary>Gets or sets the search radius m.</summary>
        [Column(DatabaseIdentifiers.ColumnSearchRadiusM)]
        public double SearchRadiusM { get; set; }

        /// <summary>Gets or sets the chase persistence ms.</summary>
        [Column(DatabaseIdentifiers.ColumnChasePersistenceMs)]
        public long ChasePersistenceMs { get; set; }

        /// <summary>Gets or sets the patrol speed mps.</summary>
        [Column(DatabaseIdentifiers.ColumnPatrolSpeedMps)]
        public double PatrolSpeedMps { get; set; }

        /// <summary>Gets or sets the investigate speed mps.</summary>
        [Column(DatabaseIdentifiers.ColumnInvestigateSpeedMps)]
        public double InvestigateSpeedMps { get; set; }

        /// <summary>Gets or sets the search speed mps.</summary>
        [Column(DatabaseIdentifiers.ColumnSearchSpeedMps)]
        public double SearchSpeedMps { get; set; }

        /// <summary>Gets or sets the chase speed mps.</summary>
        [Column(DatabaseIdentifiers.ColumnChaseSpeedMps)]
        public double ChaseSpeedMps { get; set; }

        /// <summary>Gets or sets the attack cooldown ms.</summary>
        [Column(DatabaseIdentifiers.ColumnAttackCooldownMs)]
        public long AttackCooldownMs { get; set; }

        /// <summary>Gets or sets the recovery duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnRecoveryDurationMs)]
        public long RecoveryDurationMs { get; set; }

        /// <summary>Gets or sets the impact threshold multiplier.</summary>
        [Column(DatabaseIdentifiers.ColumnImpactThresholdMultiplier)]
        public double ImpactThresholdMultiplier { get; set; }

        /// <summary>Gets or sets the slow speed multiplier.</summary>
        [Column(DatabaseIdentifiers.ColumnSlowSpeedMultiplier)]
        public double SlowSpeedMultiplier { get; set; }

        /// <summary>Gets or sets the slow duration multiplier.</summary>
        [Column(DatabaseIdentifiers.ColumnSlowDurationMultiplier)]
        public double SlowDurationMultiplier { get; set; }

        /// <summary>Gets or sets the stun duration multiplier.</summary>
        [Column(DatabaseIdentifiers.ColumnStunDurationMultiplier)]
        public double StunDurationMultiplier { get; set; }
    }
}
