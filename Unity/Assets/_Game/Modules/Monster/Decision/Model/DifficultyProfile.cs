namespace Project.Monster
{
    using System;
    using Project.Core.Configuration;
    using Project.Monster.Constants;

    /// <summary>
    /// Immutable tuning for one monster session, independent of Unity.
    /// </summary>
    public sealed class DifficultyProfile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DifficultyProfile"/>
        /// class.
        /// </summary>
        private DifficultyProfile()
        {
            this.AttackRange = GameConfiguration.Float(
                SettingId.Monster_Combat_AttackRange
            );
        }

        /// <summary>Gets the visual cone opening in degrees.</summary>
        public float VisionFov { get; private set; }

        /// <summary>
        /// Gets the maximum visual investigation distance in metres.
        /// </summary>
        public float InvestigateDistance { get; private set; }

        /// <summary>Gets the visual pursuit distance in metres.</summary>
        public float ChaseDistance { get; private set; }

        /// <summary>
        /// Gets the visual attack detection distance in metres.
        /// </summary>
        public float AttackDistance { get; private set; }

        /// <summary>
        /// Gets the time required to confirm vision in seconds.
        /// </summary>
        public float VisionAcquireDelay { get; private set; }

        /// <summary>Gets the contact-loss tolerance in seconds.</summary>
        public float VisionLoseDelay { get; private set; }

        /// <summary>Gets the hearing range in metres.</summary>
        public float HearingRange { get; private set; }

        /// <summary>Gets the minimum audible stimulus intensity.</summary>
        public float HearingThreshold { get; private set; }

        /// <summary>Gets the visual memory lifetime in seconds.</summary>
        public float VisualMemoryDuration { get; private set; }

        /// <summary>Gets the sound memory lifetime in seconds.</summary>
        public float NoiseMemoryDuration { get; private set; }

        /// <summary>Gets the investigation time budget in seconds.</summary>
        public float InvestigateDuration { get; private set; }

        /// <summary>
        /// Gets the estimated distance along a noise direction in metres.
        /// </summary>
        public float NoiseEstimate { get; private set; }

        /// <summary>Gets the search duration in seconds.</summary>
        public float SearchDuration { get; private set; }

        /// <summary>Gets the search radius in metres.</summary>
        public float SearchRadius { get; private set; }

        /// <summary>
        /// Gets the pursuit persistence after contact loss in seconds.
        /// </summary>
        public float ChasePersistence { get; private set; }

        /// <summary>Gets the patrol speed in metres per second.</summary>
        public float PatrolSpeed { get; private set; }

        /// <summary>
        /// Gets the investigation speed in metres per second.
        /// </summary>
        public float InvestigateSpeed { get; private set; }

        /// <summary>Gets the search speed in metres per second.</summary>
        public float SearchSpeed { get; private set; }

        /// <summary>Gets the pursuit speed in metres per second.</summary>
        public float ChaseSpeed { get; private set; }

        /// <summary>Gets the time between attacks in seconds.</summary>
        public float AttackCooldown { get; private set; }

        /// <summary>Gets the impact resistance multiplier.</summary>
        public float ImpactThresholdMultiplier { get; private set; }

        /// <summary>
        /// Gets the movement-speed multiplier during slow effects.
        /// </summary>
        public float SlowSpeedMultiplier { get; private set; }

        /// <summary>Gets the slow-duration multiplier.</summary>
        public float SlowDurationMultiplier { get; private set; }

        /// <summary>Gets the stun-duration multiplier.</summary>
        public float StunDurationMultiplier { get; private set; }

        /// <summary>Gets the physical reach of an attack in metres.</summary>
        public float AttackRange { get; }

        /// <summary>
        /// Determines whether the selected difficulty enables the monster.
        /// </summary>
        /// <param name="difficulty">The selected difficulty.</param>
        /// <returns>
        /// Whether the monster is enabled by the configured rules.
        /// </returns>
        public static bool AllowsMonster(int difficulty) =>
            difficulty switch
            {
                DifficultyLevelConstants.Peaceful => GameConfiguration.Integer(
                    SettingId.Difficulty_Peaceful_MonsterEnabled
                ) != 0,
                DifficultyLevelConstants.Easy => GameConfiguration.Integer(
                    SettingId.Difficulty_Easy_MonsterEnabled
                ) != 0,
                DifficultyLevelConstants.Normal => GameConfiguration.Integer(
                    SettingId.Difficulty_Normal_MonsterEnabled
                ) != 0,
                DifficultyLevelConstants.Hard => GameConfiguration.Integer(
                    SettingId.Difficulty_Hard_MonsterEnabled
                ) != 0,
                DifficultyLevelConstants.Hardcore => GameConfiguration.Integer(
                    SettingId.Difficulty_Hardcore_MonsterEnabled
                ) != 0,
                _ => false,
            };

        /// <summary>
        /// Loads the authored settings for the selected monster difficulty.
        /// </summary>
        /// <param name="difficulty">The selected level.</param>
        /// <returns>A new immutable monster profile.</returns>
        public static DifficultyProfile Create(int difficulty)
        {
            int level = Math.Clamp(
                difficulty,
                DifficultyLevelConstants.Peaceful,
                DifficultyLevelConstants.Hardcore
            );
            return level switch
            {
                DifficultyLevelConstants.Peaceful => new DifficultyProfile
                {
                    VisionFov = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_VisionFov
                    ),
                    InvestigateDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_InvestigateDistance
                    ),
                    ChaseDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_ChaseDistance
                    ),
                    AttackDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_AttackDistance
                    ),
                    VisionAcquireDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_VisionAcquireDelay
                    ),
                    VisionLoseDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_VisionLoseDelay
                    ),
                    HearingRange = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_HearingRange
                    ),
                    HearingThreshold = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_HearingThreshold
                    ),
                    VisualMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_VisualMemoryDuration
                    ),
                    NoiseMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_NoiseMemoryDuration
                    ),
                    InvestigateDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_InvestigateDuration
                    ),
                    NoiseEstimate = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_NoiseEstimate
                    ),
                    SearchDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_SearchDuration
                    ),
                    SearchRadius = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_SearchRadius
                    ),
                    ChasePersistence = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_ChasePersistence
                    ),
                    PatrolSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_PatrolSpeed
                    ),
                    InvestigateSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_InvestigateSpeed
                    ),
                    SearchSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_SearchSpeed
                    ),
                    ChaseSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_ChaseSpeed
                    ),
                    AttackCooldown = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_AttackCooldown
                    ),
                    ImpactThresholdMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_ImpactThresholdMultiplier
                    ),
                    SlowSpeedMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_SlowSpeedMultiplier
                    ),
                    SlowDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_SlowDurationMultiplier
                    ),
                    StunDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Peaceful_StunDurationMultiplier
                    ),
                },
                DifficultyLevelConstants.Easy => new DifficultyProfile
                {
                    VisionFov = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_VisionFov
                    ),
                    InvestigateDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_InvestigateDistance
                    ),
                    ChaseDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_ChaseDistance
                    ),
                    AttackDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_AttackDistance
                    ),
                    VisionAcquireDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_VisionAcquireDelay
                    ),
                    VisionLoseDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_VisionLoseDelay
                    ),
                    HearingRange = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_HearingRange
                    ),
                    HearingThreshold = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_HearingThreshold
                    ),
                    VisualMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_VisualMemoryDuration
                    ),
                    NoiseMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_NoiseMemoryDuration
                    ),
                    InvestigateDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_InvestigateDuration
                    ),
                    NoiseEstimate = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_NoiseEstimate
                    ),
                    SearchDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_SearchDuration
                    ),
                    SearchRadius = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_SearchRadius
                    ),
                    ChasePersistence = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_ChasePersistence
                    ),
                    PatrolSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_PatrolSpeed
                    ),
                    InvestigateSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_InvestigateSpeed
                    ),
                    SearchSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_SearchSpeed
                    ),
                    ChaseSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_ChaseSpeed
                    ),
                    AttackCooldown = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_AttackCooldown
                    ),
                    ImpactThresholdMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_ImpactThresholdMultiplier
                    ),
                    SlowSpeedMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_SlowSpeedMultiplier
                    ),
                    SlowDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_SlowDurationMultiplier
                    ),
                    StunDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Easy_StunDurationMultiplier
                    ),
                },
                DifficultyLevelConstants.Normal => new DifficultyProfile
                {
                    VisionFov = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_VisionFov
                    ),
                    InvestigateDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_InvestigateDistance
                    ),
                    ChaseDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_ChaseDistance
                    ),
                    AttackDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_AttackDistance
                    ),
                    VisionAcquireDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_VisionAcquireDelay
                    ),
                    VisionLoseDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_VisionLoseDelay
                    ),
                    HearingRange = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_HearingRange
                    ),
                    HearingThreshold = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_HearingThreshold
                    ),
                    VisualMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_VisualMemoryDuration
                    ),
                    NoiseMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_NoiseMemoryDuration
                    ),
                    InvestigateDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_InvestigateDuration
                    ),
                    NoiseEstimate = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_NoiseEstimate
                    ),
                    SearchDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_SearchDuration
                    ),
                    SearchRadius = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_SearchRadius
                    ),
                    ChasePersistence = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_ChasePersistence
                    ),
                    PatrolSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_PatrolSpeed
                    ),
                    InvestigateSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_InvestigateSpeed
                    ),
                    SearchSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_SearchSpeed
                    ),
                    ChaseSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_ChaseSpeed
                    ),
                    AttackCooldown = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_AttackCooldown
                    ),
                    ImpactThresholdMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_ImpactThresholdMultiplier
                    ),
                    SlowSpeedMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_SlowSpeedMultiplier
                    ),
                    SlowDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_SlowDurationMultiplier
                    ),
                    StunDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Normal_StunDurationMultiplier
                    ),
                },
                DifficultyLevelConstants.Hard => new DifficultyProfile
                {
                    VisionFov = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_VisionFov
                    ),
                    InvestigateDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_InvestigateDistance
                    ),
                    ChaseDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_ChaseDistance
                    ),
                    AttackDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_AttackDistance
                    ),
                    VisionAcquireDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_VisionAcquireDelay
                    ),
                    VisionLoseDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_VisionLoseDelay
                    ),
                    HearingRange = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_HearingRange
                    ),
                    HearingThreshold = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_HearingThreshold
                    ),
                    VisualMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_VisualMemoryDuration
                    ),
                    NoiseMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_NoiseMemoryDuration
                    ),
                    InvestigateDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_InvestigateDuration
                    ),
                    NoiseEstimate = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_NoiseEstimate
                    ),
                    SearchDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_SearchDuration
                    ),
                    SearchRadius = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_SearchRadius
                    ),
                    ChasePersistence = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_ChasePersistence
                    ),
                    PatrolSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_PatrolSpeed
                    ),
                    InvestigateSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_InvestigateSpeed
                    ),
                    SearchSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_SearchSpeed
                    ),
                    ChaseSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_ChaseSpeed
                    ),
                    AttackCooldown = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_AttackCooldown
                    ),
                    ImpactThresholdMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_ImpactThresholdMultiplier
                    ),
                    SlowSpeedMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_SlowSpeedMultiplier
                    ),
                    SlowDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_SlowDurationMultiplier
                    ),
                    StunDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hard_StunDurationMultiplier
                    ),
                },
                _ => new DifficultyProfile
                {
                    VisionFov = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_VisionFov
                    ),
                    InvestigateDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_InvestigateDistance
                    ),
                    ChaseDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_ChaseDistance
                    ),
                    AttackDistance = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_AttackDistance
                    ),
                    VisionAcquireDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_VisionAcquireDelay
                    ),
                    VisionLoseDelay = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_VisionLoseDelay
                    ),
                    HearingRange = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_HearingRange
                    ),
                    HearingThreshold = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_HearingThreshold
                    ),
                    VisualMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_VisualMemoryDuration
                    ),
                    NoiseMemoryDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_NoiseMemoryDuration
                    ),
                    InvestigateDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_InvestigateDuration
                    ),
                    NoiseEstimate = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_NoiseEstimate
                    ),
                    SearchDuration = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_SearchDuration
                    ),
                    SearchRadius = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_SearchRadius
                    ),
                    ChasePersistence = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_ChasePersistence
                    ),
                    PatrolSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_PatrolSpeed
                    ),
                    InvestigateSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_InvestigateSpeed
                    ),
                    SearchSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_SearchSpeed
                    ),
                    ChaseSpeed = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_ChaseSpeed
                    ),
                    AttackCooldown = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_AttackCooldown
                    ),
                    ImpactThresholdMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_ImpactThresholdMultiplier
                    ),
                    SlowSpeedMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_SlowSpeedMultiplier
                    ),
                    SlowDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_SlowDurationMultiplier
                    ),
                    StunDurationMultiplier = GameConfiguration.Float(
                        SettingId.Difficulty_Hardcore_StunDurationMultiplier
                    ),
                },
            };
        }
    }
}
