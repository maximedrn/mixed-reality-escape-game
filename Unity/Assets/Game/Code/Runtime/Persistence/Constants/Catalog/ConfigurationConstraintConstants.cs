namespace Project.Persistence.Constants
{
    using Project.Core.Configuration;

    /// <summary>
    /// Domain constraints for critical editable gameplay values.
    /// </summary>
    internal static class ConfigurationConstraintConstants
    {
        /// <summary>One complete revolution in degrees.</summary>
        internal const float FullCircleDegrees = 360f;

        /// <summary>
        /// Largest rune index accepted by a four-position wheel.
        /// </summary>
        internal const int HighestPuzzleRune = 3;

        /// <summary>Maximum travel of the lantern pivot in degrees.</summary>
        internal const float LanternTravel = 180f;

        /// <summary>
        /// Maximum tolerance before adjacent rune positions overlap.
        /// </summary>
        internal const float PuzzleRuneHalfStep = 45f;

        /// <summary>
        /// All configured rune codes, ordered by puzzle and dial.
        /// </summary>
        internal static readonly SettingId[] PuzzleRunes =
        {
            SettingId.Puzzle_ValveLeft,
            SettingId.Puzzle_ValveMiddle,
            SettingId.Puzzle_ValveRight,
            SettingId.Puzzle_ChestLeft,
            SettingId.Puzzle_ChestMiddle,
            SettingId.Puzzle_ChestRight,
            SettingId.Puzzle_SealOuter,
            SettingId.Puzzle_SealInner,
        };

        /// <summary>Settings with the positive value constraint.</summary>
        internal static readonly SettingId[] Positive =
        {
            SettingId.Ui_Injury_BloodBpm,
            SettingId.Ui_Injury_CriticalBpm,
            SettingId.Monster_Sound_BreathGapMin,
            SettingId.Monster_Sound_BreathGapMax,
            SettingId.Monster_Sound_TableContactDistance,
            SettingId.Desktop_Speed,
            SettingId.Desktop_MouseLook,
            SettingId.Desktop_Reach,
            SettingId.Desktop_DepthStep,
            SettingId.Desktop_EyeHeight,
            SettingId.Desktop_CrouchHeight,
            SettingId.Puzzle_SnapDistance,
            SettingId.Puzzle_SnapSpeed,
            SettingId.Puzzle_AngleTolerance,
            SettingId.Puzzle_DialRadius,
            SettingId.Puzzle_RecoveryRadius,
            SettingId.Puzzle_RecoveryDrop,
            SettingId.Puzzle_LongArm,
            SettingId.Puzzle_ShortArm,
            SettingId.Puzzle_LightMass,
            SettingId.Puzzle_BalanceTolerance,
            SettingId.Puzzle_NeedleAngle,
            SettingId.Puzzle_PullFraction,
            SettingId.Difficulty_Peaceful_AttackCooldown,
            SettingId.Monster_Combat_AttackRange,
            SettingId.Monster_Combat_HitsToKill,
            SettingId.Escape_CapAssistStart,
            SettingId.Escape_CapAssistDelay,
            SettingId.Escape_CapAssistSpeed,
            SettingId.Monster_ProximityCue_Enter,
            SettingId.Monster_ProximityCue_Exit,
            SettingId.Monster_ProximityCue_SampleInterval,
            SettingId.Monster_Navigation_Radius,
            SettingId.Monster_Navigation_Height,
            SettingId.Room_Lod_Interval,
            SettingId.Room_Lod_MinDistance,
            SettingId.Ui_Death_Duration,
            SettingId.Ui_PauseZone_Radius,
            SettingId.Room_Fog_UiLightMinRadius,
            SettingId.Room_Fog_RoomLightMinRadius,
            SettingId.Room_Fog_UiLightIntensity,
            SettingId.Room_Fog_PointLightIntensity,
            SettingId.Room_Fog_SpotLightIntensity,
            SettingId.Room_Fog_SpotFalloff,
            SettingId.Difficulty_Easy_AttackCooldown,
            SettingId.Difficulty_Normal_AttackCooldown,
            SettingId.Difficulty_Hard_AttackCooldown,
            SettingId.Difficulty_Hardcore_AttackCooldown,
        };

        /// <summary>Settings with the nonnegative value constraint.</summary>
        internal static readonly SettingId[] Nonnegative =
        {
            SettingId.Monster_ProximityCue_Cooldown,
            SettingId.Difficulty_Peaceful_VisionFov,
            SettingId.Difficulty_Peaceful_InvestigateDistance,
            SettingId.Difficulty_Peaceful_ChaseDistance,
            SettingId.Difficulty_Peaceful_AttackDistance,
            SettingId.Difficulty_Peaceful_VisionAcquireDelay,
            SettingId.Difficulty_Peaceful_VisionLoseDelay,
            SettingId.Difficulty_Peaceful_HearingRange,
            SettingId.Difficulty_Peaceful_HearingThreshold,
            SettingId.Difficulty_Peaceful_VisualMemoryDuration,
            SettingId.Difficulty_Peaceful_NoiseMemoryDuration,
            SettingId.Difficulty_Peaceful_InvestigateDuration,
            SettingId.Difficulty_Peaceful_NoiseEstimate,
            SettingId.Difficulty_Peaceful_SearchDuration,
            SettingId.Difficulty_Peaceful_SearchRadius,
            SettingId.Difficulty_Peaceful_ChasePersistence,
            SettingId.Difficulty_Peaceful_PatrolSpeed,
            SettingId.Difficulty_Peaceful_InvestigateSpeed,
            SettingId.Difficulty_Peaceful_SearchSpeed,
            SettingId.Difficulty_Peaceful_ChaseSpeed,
            SettingId.Difficulty_Peaceful_AttackCooldown,
            SettingId.Difficulty_Peaceful_ImpactThresholdMultiplier,
            SettingId.Difficulty_Peaceful_SlowSpeedMultiplier,
            SettingId.Difficulty_Peaceful_SlowDurationMultiplier,
            SettingId.Difficulty_Peaceful_StunDurationMultiplier,
            SettingId.Room_Fog_Density,
            SettingId.Room_Fog_ClearDistance,
            SettingId.Room_Fog_LitDensity,
            SettingId.Room_Fog_Scattering,
            SettingId.Room_Appearance_MinWindows,
            SettingId.Items_Impact_MinSpeed,
            SettingId.Items_Impact_Noise,
            SettingId.Items_Impact_BreakSpeed,
            SettingId.Ui_Death_FadeOutStart,
            SettingId.Ui_Death_TitleFadeStart,
            SettingId.Ui_Death_TitleFadeEnd,
            SettingId.Room_Alignment_MaxRms,
            SettingId.Difficulty_Easy_VisionFov,
            SettingId.Difficulty_Easy_InvestigateDistance,
            SettingId.Difficulty_Easy_ChaseDistance,
            SettingId.Difficulty_Easy_AttackDistance,
            SettingId.Difficulty_Easy_VisionAcquireDelay,
            SettingId.Difficulty_Easy_VisionLoseDelay,
            SettingId.Difficulty_Easy_HearingRange,
            SettingId.Difficulty_Easy_HearingThreshold,
            SettingId.Difficulty_Easy_VisualMemoryDuration,
            SettingId.Difficulty_Easy_NoiseMemoryDuration,
            SettingId.Difficulty_Easy_InvestigateDuration,
            SettingId.Difficulty_Easy_NoiseEstimate,
            SettingId.Difficulty_Easy_SearchDuration,
            SettingId.Difficulty_Easy_SearchRadius,
            SettingId.Difficulty_Easy_ChasePersistence,
            SettingId.Difficulty_Easy_PatrolSpeed,
            SettingId.Difficulty_Easy_InvestigateSpeed,
            SettingId.Difficulty_Easy_SearchSpeed,
            SettingId.Difficulty_Easy_ChaseSpeed,
            SettingId.Difficulty_Easy_AttackCooldown,
            SettingId.Difficulty_Easy_ImpactThresholdMultiplier,
            SettingId.Difficulty_Easy_SlowSpeedMultiplier,
            SettingId.Difficulty_Easy_SlowDurationMultiplier,
            SettingId.Difficulty_Easy_StunDurationMultiplier,
            SettingId.Difficulty_Normal_VisionFov,
            SettingId.Difficulty_Normal_InvestigateDistance,
            SettingId.Difficulty_Normal_ChaseDistance,
            SettingId.Difficulty_Normal_AttackDistance,
            SettingId.Difficulty_Normal_VisionAcquireDelay,
            SettingId.Difficulty_Normal_VisionLoseDelay,
            SettingId.Difficulty_Normal_HearingRange,
            SettingId.Difficulty_Normal_HearingThreshold,
            SettingId.Difficulty_Normal_VisualMemoryDuration,
            SettingId.Difficulty_Normal_NoiseMemoryDuration,
            SettingId.Difficulty_Normal_InvestigateDuration,
            SettingId.Difficulty_Normal_NoiseEstimate,
            SettingId.Difficulty_Normal_SearchDuration,
            SettingId.Difficulty_Normal_SearchRadius,
            SettingId.Difficulty_Normal_ChasePersistence,
            SettingId.Difficulty_Normal_PatrolSpeed,
            SettingId.Difficulty_Normal_InvestigateSpeed,
            SettingId.Difficulty_Normal_SearchSpeed,
            SettingId.Difficulty_Normal_ChaseSpeed,
            SettingId.Difficulty_Normal_AttackCooldown,
            SettingId.Difficulty_Normal_ImpactThresholdMultiplier,
            SettingId.Difficulty_Normal_SlowSpeedMultiplier,
            SettingId.Difficulty_Normal_SlowDurationMultiplier,
            SettingId.Difficulty_Normal_StunDurationMultiplier,
            SettingId.Difficulty_Hard_VisionFov,
            SettingId.Difficulty_Hard_InvestigateDistance,
            SettingId.Difficulty_Hard_ChaseDistance,
            SettingId.Difficulty_Hard_AttackDistance,
            SettingId.Difficulty_Hard_VisionAcquireDelay,
            SettingId.Difficulty_Hard_VisionLoseDelay,
            SettingId.Difficulty_Hard_HearingRange,
            SettingId.Difficulty_Hard_HearingThreshold,
            SettingId.Difficulty_Hard_VisualMemoryDuration,
            SettingId.Difficulty_Hard_NoiseMemoryDuration,
            SettingId.Difficulty_Hard_InvestigateDuration,
            SettingId.Difficulty_Hard_NoiseEstimate,
            SettingId.Difficulty_Hard_SearchDuration,
            SettingId.Difficulty_Hard_SearchRadius,
            SettingId.Difficulty_Hard_ChasePersistence,
            SettingId.Difficulty_Hard_PatrolSpeed,
            SettingId.Difficulty_Hard_InvestigateSpeed,
            SettingId.Difficulty_Hard_SearchSpeed,
            SettingId.Difficulty_Hard_ChaseSpeed,
            SettingId.Difficulty_Hard_AttackCooldown,
            SettingId.Difficulty_Hard_ImpactThresholdMultiplier,
            SettingId.Difficulty_Hard_SlowSpeedMultiplier,
            SettingId.Difficulty_Hard_SlowDurationMultiplier,
            SettingId.Difficulty_Hard_StunDurationMultiplier,
            SettingId.Difficulty_Hardcore_VisionFov,
            SettingId.Difficulty_Hardcore_InvestigateDistance,
            SettingId.Difficulty_Hardcore_ChaseDistance,
            SettingId.Difficulty_Hardcore_AttackDistance,
            SettingId.Difficulty_Hardcore_VisionAcquireDelay,
            SettingId.Difficulty_Hardcore_VisionLoseDelay,
            SettingId.Difficulty_Hardcore_HearingRange,
            SettingId.Difficulty_Hardcore_HearingThreshold,
            SettingId.Difficulty_Hardcore_VisualMemoryDuration,
            SettingId.Difficulty_Hardcore_NoiseMemoryDuration,
            SettingId.Difficulty_Hardcore_InvestigateDuration,
            SettingId.Difficulty_Hardcore_NoiseEstimate,
            SettingId.Difficulty_Hardcore_SearchDuration,
            SettingId.Difficulty_Hardcore_SearchRadius,
            SettingId.Difficulty_Hardcore_ChasePersistence,
            SettingId.Difficulty_Hardcore_PatrolSpeed,
            SettingId.Difficulty_Hardcore_InvestigateSpeed,
            SettingId.Difficulty_Hardcore_SearchSpeed,
            SettingId.Difficulty_Hardcore_ChaseSpeed,
            SettingId.Difficulty_Hardcore_AttackCooldown,
            SettingId.Difficulty_Hardcore_ImpactThresholdMultiplier,
            SettingId.Difficulty_Hardcore_SlowSpeedMultiplier,
            SettingId.Difficulty_Hardcore_SlowDurationMultiplier,
            SettingId.Difficulty_Hardcore_StunDurationMultiplier,
        };

        /// <summary>Settings with the fractions value constraint.</summary>
        internal static readonly SettingId[] Fractions =
        {
            SettingId.Puzzle_PullFraction,
            SettingId.Difficulty_Peaceful_MonsterEnabled,
            SettingId.Difficulty_Easy_MonsterEnabled,
            SettingId.Difficulty_Normal_MonsterEnabled,
            SettingId.Difficulty_Hard_MonsterEnabled,
            SettingId.Difficulty_Hardcore_MonsterEnabled,
            SettingId.Difficulty_Peaceful_SlowSpeedMultiplier,
            SettingId.Monster_ProximityCue_Volume,
            SettingId.Ui_Injury_BloodOpacity,
            SettingId.Ui_Injury_CriticalBloodOpacity,
            SettingId.Ui_Injury_CriticalExposure,
            SettingId.Ui_Injury_CriticalVignette,
            SettingId.Ui_Injury_HeartbeatVolume,
            SettingId.Ui_Injury_HeartbeatPulse,
            SettingId.Ui_Injury_BloodCoverage,
            SettingId.Monster_Sound_ListeningBreathPhase,
            SettingId.Monster_Sound_RecoveryBreathPhase,
            SettingId.Monster_Sound_Gait_LoopPlant,
            SettingId.Monster_Sound_Gait_LoopDrag,
            SettingId.Monster_Sound_Gait_TransitionPlant,
            SettingId.Monster_Sound_Gait_TransitionDrag,
            SettingId.Monster_Sound_Gait_DoorPlant,
            SettingId.Monster_Sound_Gait_DoorDrag,
            SettingId.Monster_Sound_PlayerImpactVolume,
            SettingId.Ui_Book_OpeningCueVolume,
            SettingId.Ui_Book_FoleyVolume,
            SettingId.Room_Lod_Hysteresis,
            SettingId.Room_Fog_Color_R,
            SettingId.Room_Fog_Color_G,
            SettingId.Room_Fog_Color_B,
            SettingId.Ui_Colors_HudGold_R,
            SettingId.Ui_Colors_HudGold_G,
            SettingId.Ui_Colors_HudGold_B,
            SettingId.Ui_Colors_Ink_R,
            SettingId.Ui_Colors_Ink_G,
            SettingId.Ui_Colors_Ink_B,
            SettingId.Ui_Colors_Gold_R,
            SettingId.Ui_Colors_Gold_G,
            SettingId.Ui_Colors_Gold_B,
            SettingId.Ui_Colors_Ivory_R,
            SettingId.Ui_Colors_Ivory_G,
            SettingId.Ui_Colors_Ivory_B,
            SettingId.Ui_Colors_HeartEdge_R,
            SettingId.Ui_Colors_HeartEdge_G,
            SettingId.Ui_Colors_HeartEdge_B,
            SettingId.Ui_Colors_HeartFull_R,
            SettingId.Ui_Colors_HeartFull_G,
            SettingId.Ui_Colors_HeartFull_B,
            SettingId.Ui_Colors_HeartEmpty_R,
            SettingId.Ui_Colors_HeartEmpty_G,
            SettingId.Ui_Colors_HeartEmpty_B,
            SettingId.Difficulty_Easy_SlowSpeedMultiplier,
            SettingId.Difficulty_Normal_SlowSpeedMultiplier,
            SettingId.Difficulty_Hard_SlowSpeedMultiplier,
            SettingId.Difficulty_Hardcore_SlowSpeedMultiplier,
        };

        /// <summary>
        /// Vision distances in decreasing detection priority, with the vision
        /// cone for each difficulty.
        /// </summary>
        internal static readonly (
            SettingId Investigate,
            SettingId Chase,
            SettingId Attack,
            SettingId VisionFov
        )[] DifficultyVision =
        {
            (
                SettingId.Difficulty_Peaceful_InvestigateDistance,
                SettingId.Difficulty_Peaceful_ChaseDistance,
                SettingId.Difficulty_Peaceful_AttackDistance,
                SettingId.Difficulty_Peaceful_VisionFov
            ),
            (
                SettingId.Difficulty_Easy_InvestigateDistance,
                SettingId.Difficulty_Easy_ChaseDistance,
                SettingId.Difficulty_Easy_AttackDistance,
                SettingId.Difficulty_Easy_VisionFov
            ),
            (
                SettingId.Difficulty_Normal_InvestigateDistance,
                SettingId.Difficulty_Normal_ChaseDistance,
                SettingId.Difficulty_Normal_AttackDistance,
                SettingId.Difficulty_Normal_VisionFov
            ),
            (
                SettingId.Difficulty_Hard_InvestigateDistance,
                SettingId.Difficulty_Hard_ChaseDistance,
                SettingId.Difficulty_Hard_AttackDistance,
                SettingId.Difficulty_Hard_VisionFov
            ),
            (
                SettingId.Difficulty_Hardcore_InvestigateDistance,
                SettingId.Difficulty_Hardcore_ChaseDistance,
                SettingId.Difficulty_Hardcore_AttackDistance,
                SettingId.Difficulty_Hardcore_VisionFov
            ),
        };
    }
}
