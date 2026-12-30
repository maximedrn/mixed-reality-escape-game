namespace Project.Core.Configuration
{
    /// <summary>
    /// Stable identifiers declared in the corresponding configuration document.
    /// </summary>
    public enum SettingId
    {
        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_SnapDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_SnapSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_AngleTolerance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_DialRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_PullFraction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RecoveryRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RecoveryDrop,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_LongArm,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ShortArm,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_LightMass,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_BalanceTolerance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_NeedleAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ShadowAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ValveLeft,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ValveMiddle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ValveRight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChestLeft,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChestMiddle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChestRight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_SealOuter,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_SealInner,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_VisionFov,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_InvestigateDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_ChaseDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_AttackDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_VisionAcquireDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_VisionLoseDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_HearingRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_HearingThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_VisualMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_NoiseMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_InvestigateDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_NoiseEstimate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_SearchDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_SearchRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_ChasePersistence,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_PatrolSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_InvestigateSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_SearchSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_ChaseSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_AttackCooldown,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_ImpactThresholdMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_SlowSpeedMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_SlowDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_StunDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_VisionFov,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_InvestigateDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_ChaseDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_AttackDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_VisionAcquireDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_VisionLoseDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_HearingRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_HearingThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_VisualMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_NoiseMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_InvestigateDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_NoiseEstimate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_SearchDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_SearchRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_ChasePersistence,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_PatrolSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_InvestigateSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_SearchSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_ChaseSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_AttackCooldown,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_ImpactThresholdMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_SlowSpeedMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_SlowDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_StunDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_VisionFov,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_InvestigateDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_ChaseDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_AttackDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_VisionAcquireDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_VisionLoseDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_HearingRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_HearingThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_VisualMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_NoiseMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_InvestigateDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_NoiseEstimate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_SearchDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_SearchRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_ChasePersistence,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_PatrolSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_InvestigateSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_SearchSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_ChaseSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_AttackCooldown,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_ImpactThresholdMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_SlowSpeedMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_SlowDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_StunDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_VisionFov,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_InvestigateDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_ChaseDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_AttackDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_VisionAcquireDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_VisionLoseDelay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_HearingRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_HearingThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_VisualMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_NoiseMemoryDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_InvestigateDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_NoiseEstimate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_SearchDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_SearchRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_ChasePersistence,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_PatrolSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_InvestigateSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_SearchSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_ChaseSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_AttackCooldown,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_ImpactThresholdMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_SlowSpeedMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_SlowDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_StunDurationMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Combat_AttackRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Update_PollArg4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_HudPlacement_LocalScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PausePlacement_NextPausePlacement,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_Panel_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_Panel_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_Title_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_Title_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_Title_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_Title_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_PauseStatus_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_PauseStatus_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_PauseStatus_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Render_PauseStatus_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Intro_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Intro_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Intro_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Intro_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Intro_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Aligned_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Aligned_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Aligned_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Aligned_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Aligned_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_SelectHint_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_SelectHint_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_SelectHint_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_SelectHint_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_SelectHint_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Play_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Play_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Settings_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Settings_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Help_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Help_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Quit_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Home_Quit_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Title_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Title_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Title_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Title_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Title_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyCount,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyButton_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyButton_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyButton_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyButton_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyName_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyName_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyName_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyName_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyName_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyDescription_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyDescription_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyDescription_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyDescription_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_DifficultyDescription_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_CalibrationStatus_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_CalibrationStatus_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_CalibrationStatus_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_CalibrationStatus_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_CalibrationStatus_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Start_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Start_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Back_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Prepare_Back_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectivePanel_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectivePanel_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectivePanel_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectiveTitle_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectiveTitle_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectiveTitle_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ObjectiveTitle_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Objective_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Objective_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Objective_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Objective_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_StatusPanel_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_StatusPanel_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_StatusPanel_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Time_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Time_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Time_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Time_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Time_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Clock_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Clock_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Clock_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Clock_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Clock_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Hearts_Spacing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Hearts_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Hearts_Size,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Health_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Health_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Health_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Health_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Threat_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Threat_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Threat_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Threat_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Threat_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_ThreatMeter_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_HintPanel_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_HintPanel_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_HintPanel_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_NoHint_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_NoHint_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_NoHint_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_NoHint_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Gestures_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Gestures_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Gestures_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hud_Gestures_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Relocalized_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Relocalized_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Relocalized_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Relocalized_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Relocalized_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Elapsed_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Elapsed_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Elapsed_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Elapsed_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Elapsed_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Clock_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Clock_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Clock_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Clock_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Clock_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Resume_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Resume_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Settings_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Settings_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Quit_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Quit_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Restart_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_Restart_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_MainMenu_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Pause_MainMenu_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Audio_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Audio_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Interface_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Interface_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Back_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Back_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Volume_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Volume_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Volume_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Volume_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Volume_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Percent_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Percent_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Percent_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Percent_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Percent_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Decrease_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Decrease_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_SetVolumeArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Decrease_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Decrease_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Increase_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Increase_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_SetVolumeArg12,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Increase_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_Increase_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_HudSize_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_HudSize_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_UiScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_UiScale2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_UiScale3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_UiScale4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_HudSize_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_LeftHand_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_LeftHand_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_LeftHand_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_HighContrast_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_HighContrast_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_HighContrast_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_ReducedMotion_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_ReducedMotion_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Options_ReducedMotion_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_PauseGesture_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_PauseGesture_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_PauseGesture_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_PauseGesture_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_PauseGesture_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Select_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Select_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Select_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Select_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Select_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Controls_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Controls_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Controls_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Controls_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Controls_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Back_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Help_Back_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_ConfirmMessage_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_ConfirmMessage_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_ConfirmMessage_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_ConfirmMessage_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_Accept_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_Accept_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_Cancel_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Confirm_Cancel_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_ResultReason_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_ResultReason_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_ResultReason_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_ResultReason_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_ResultReason_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Elapsed_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Elapsed_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Elapsed_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Elapsed_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Elapsed_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Clock_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Clock_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Clock_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Clock_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Clock_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_DifficultyName_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_DifficultyName_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_DifficultyName_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_DifficultyName_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_DifficultyName_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Hints_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Hints_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Hints_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Hints_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Hints_FontSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Replay_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_Replay_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_MainMenu_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Result_MainMenu_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_B_PlayOneShotArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_UiScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_UiScale2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Audio_Rate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Audio_Samples,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Audio_SamplesI,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Audio_SamplesI2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Audio_SamplesI3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Audio_SamplesI4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_Play_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_Play_LocalScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_FadeOutStart,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_BackgroundFadeIn,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_TitleFadeStart,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_TitleFadeEnd,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_ApplyFrame_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_ApplyFrame_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_ApplyFrame_LocalScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_ApplyFrame_LocalScale2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_ApplyFrame_LocalScale3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_Poll_FacingUp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_Poll_FacingUp2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_Poll_FacingUp3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_Poll_PalmOpen,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Scale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Angle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline7,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Outline8,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_AddVertArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Inner,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hearts_Mesh_Next,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Resources_NearClipPlane,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Resources_FarClipPlane,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Texture_Target,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Texture_Target2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Texture_Target3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Render_SortingOrder,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Render_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Render_TransformPointArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PageCapture_Render_OrthographicSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_Begin_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_Begin_EndWidth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_Begin_Angle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_IsInside_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_ReturnMessage_Direction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_ReturnMessage_Direction2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_ReturnMessage_Direction3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_UpdateRing_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_UpdateRing_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_UpdateRing_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_UpdateRing_Color_G2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_UpdateRing_Color_B2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_UpdateRing_SetColorArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value7,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value8,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value9,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value10,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value11,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value12,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value13,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value14,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value15,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value16,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value17,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value18,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Value19,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Count,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_CountX,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_CountY,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_CountZ,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Target,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_TryPlace_Count5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_HasFloor_Count,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_HasFloor_Count2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_Turn_Clamp01Arg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_Curvature,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_U,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_Twist,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_Angle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_Radius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_DeformLeaf_TurnedVerticesI_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_T,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Pulse,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Pulse2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Pulse3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Pulse4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Color_G2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Color_B2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Intensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Intensity2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_Intensity3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_SetColorArgument1_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_SetColorArgument2_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_SetColorArgument3_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_SetColorArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Book_LateUpdate_SetColorArg23,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_TurnSides_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_TurnSides_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_SizeDelta_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_SizeDelta_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Surface,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Surface2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Begin_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Face,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Face2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_R2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_G2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_B2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_A2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_R3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_G3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_B3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Color_A3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Sx,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Sy,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Horizontal,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Horizontal2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Horizontal3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Horizontal4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Horizontal5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Horizontal6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Vertical,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Vertical2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Vertical3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Vertical4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Vertical5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_HudPanelAt_Vertical6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_MeterAt_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_MeterAt_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_MeterAt_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ConfigureText_FontSizeMin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg32,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg42,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg52,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArg62,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArgument1_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArgument2_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_TextAtArgument3_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_RuleArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Heading_RuleArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Rule_Line,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Rule_Line2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_Color_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_LocalScale_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_NormalColor_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_HighlightedColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_HighlightedColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_HighlightedColor_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_PressedColor_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_PressedColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_PressedColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_DisabledColor_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_DisabledColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_DisabledColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_DisabledColor_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_FadeDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_T,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_T2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_ButtonAt_ConfigureTextArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Make_Pivot_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_View_Make_Pivot_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Spawn_DistanceWeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Spawn_FacingEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Combat_HitsToKill,

        /// <summary>Distance at which the monster cue starts.</summary>
        Monster_ProximityCue_Enter,

        /// <summary>Distance at which the monster cue rearms.</summary>
        Monster_ProximityCue_Exit,

        /// <summary>Minimum spacing between proximity cues.</summary>
        Monster_ProximityCue_Cooldown,

        /// <summary>Interval between proximity checks.</summary>
        Monster_ProximityCue_SampleInterval,

        /// <summary>Level of the monster proximity cue.</summary>
        Monster_ProximityCue_Volume,

        /// <summary>Opacity of the injury blood overlay.</summary>
        Ui_Injury_BloodOpacity,

        /// <summary>Blood opacity at the last remaining heart.</summary>
        Ui_Injury_CriticalBloodOpacity,

        /// <summary>Colour saturation during the last heart.</summary>
        Ui_Injury_CriticalSaturation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_Crossfade,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_FootstepNoise,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_AttackHitProgress,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_SequenceEndProgress,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_SequenceEndTolerance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_WalkThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_WalkStartProgress,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_BaseWalkSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_MinPlaybackSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_MaxPlaybackSpeed,

        /// <summary>Playback ratio for non-walking motions.</summary>
        Monster_Animation_Playback,

        /// <summary>Resting forward inclination in degrees.</summary>
        Monster_Animation_Stoop,

        /// <summary>Hand clearance in model metres.</summary>
        Monster_Animation_Clearance,

        /// <summary>Shoulder release rate in degrees per second.</summary>
        Monster_Animation_ArmRelease,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_TurnThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Animation_WalkStopProgress,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_BlendSpeed,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_EdgeMargin,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_Clearance,

        /// <summary>Rotation maximale de la clavicule en degrés.</summary>
        Monster_Animation_Contact_ClavicleLimit,

        /// <summary>
        /// Correction maximale de chaque phalange en degrés.
        /// </summary>
        Monster_Animation_Contact_FingerLimit,

        /// <summary>
        /// Passes de cinématique inverse par doigt sollicité.
        /// </summary>
        Monster_Animation_Contact_FingerPasses,

        /// <summary>Début du guidage du bras pendant la frappe.</summary>
        Monster_Animation_Contact_StrikeStart,

        /// <summary>
        /// Fin du retour au geste enregistré après la frappe.
        /// </summary>
        Monster_Animation_Contact_StrikeEnd,

        /// <summary>Début de l’approche du bord mobile.</summary>
        Monster_Animation_Contact_GripStart,

        /// <summary>Relâchement du bord mobile.</summary>
        Monster_Animation_Contact_GripEnd,

        /// <summary>
        /// Rayon de prise par défaut quand le bord est mince (m).
        /// </summary>
        Monster_Animation_Contact_GripRadius,

        /// <summary>
        /// Écart toléré avant d’interrompre la traction (m).
        /// </summary>
        Monster_Animation_Contact_GripGap,

        /// <summary>
        /// Distance pour amorcer la flexion avant le seuil (m).
        /// </summary>
        Monster_Animation_Contact_DoorApproach,

        /// <summary>Marge autour des limites du passage (m).</summary>
        Monster_Animation_Contact_DoorMargin,

        /// <summary>
        /// Hauteur minimale du couloir en marche fléchie (m).
        /// </summary>
        Monster_Animation_Contact_DoorHeight,

        /// <summary>Largeur minimale de la silhouette ramassée (m).</summary>
        Monster_Animation_Contact_DoorWidth,

        /// <summary>
        /// Flexion supplémentaire maximale du tronc (degrés).
        /// </summary>
        Monster_Animation_Contact_DoorBend,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_ReachTolerance,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_Epsilon,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_StartProgress,

        /// <summary>Monster hand contact configuration key.</summary>
        Monster_Animation_Contact_ReleaseProgress,

        /// <summary>Distance probed above and below the floor.</summary>
        Monster_Animation_Ground_Range,

        /// <summary>Minimum vertical component of a floor normal.</summary>
        Monster_Animation_Ground_MinUp,

        /// <summary>Ankle clearance relative to the foot bone.</summary>
        Monster_Animation_Ground_SoleRatio,

        /// <summary>Height at which a swinging foot leaves contact.</summary>
        Monster_Animation_Ground_ReleaseHeight,

        /// <summary>Maximum horizontal correction to a planted foot.</summary>
        Monster_Animation_Ground_LockRadius,

        /// <summary>Maximum pelvis compensation per second.</summary>
        Monster_Animation_Ground_PelvisSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Threat_Chase,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Threat_Alert,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Threat_Investigate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Threat_Search,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Threat_Stunned,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Threat_Patrol,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_DecisionInterval,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_EstimateInterval,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_InvestigateRepathDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_SearchRepathDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_LookDownInterval,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_ChaseRepathDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Recovery_StunnedTimeout,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Recovery_HitTimeout,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_DirectionEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_AttackMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_ChaseMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_InvestigateMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_NearMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_FarMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_VeryNearMultiplier,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_LeftAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_RightAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_WideLeftAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_WideRightAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Estimate_ProjectionRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_RepathInterval,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Patrol_MinDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Patrol_HistoryDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Patrol_HistorySize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Search_MinDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_Search_VisitedDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_InspectTable_EyeHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_InspectTable_MinDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_InspectTable_MaxDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_NoiseInterval,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Brain_MinStunDuration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_FacingEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_TurnSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_WaypointRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_TurnThreshold,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_BlockedTimeout,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_RetreatSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_RetreatProjectionRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_StepEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_CastFootHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_CastHeightMargin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_CastRadiusMargin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Movement_CastDistanceMargin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_TriangleEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_WeldPrecision,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_ContainsEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_PortalMidpoint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_PointEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_ClosestPointEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_ClosestEdgeEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_ClosestVertexEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_SegmentEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_ExpandArgument2_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_AgentClimb,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_AgentSlope,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_VoxelSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_TileSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_MinRegionArea,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_Offset,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_Build_Offset2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_LookDown,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_MinSightDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_FovFactor,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_SoundEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Attack_MinHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Attack_MaxHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Attack_DirectionEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Attack_FacingDot,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Attack_OriginHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Attack_TargetOffset,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Clearance_BlockingRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Clearance_DistanceEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Clearance_RetreatRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_Clearance_DirectionEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_RayEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Perception_RayMargin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_MinWalkSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_StepDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_StepAdvance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_HeavyPitch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_LightPitch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_LightVolume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Sound_AlertVolume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Update_NextCheck,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Update_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Update_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_ToNativeGuid_ReverseArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_ToNativeGuid_ReverseArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_ToNativeGuid_ReverseArg32,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_ToNativeGuid_ReverseArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_ToNativeGuid_ReverseArg33,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_TrySolve_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Lod_MinDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_CustomPrefabSelection_Score,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_StorageForm_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_StorageForm_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_StorageForm_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_ValidSize_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_ValidSize_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_ValidSize_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_Distortion_Mean,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_Distortion_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_MeasureInAnchor_Point_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_MeasureInAnchor_Point_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Palette,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Palette2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Palette3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Swatch_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Swatch_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Height2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Height3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Tilt,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Tilt2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_Tilt3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_BaseI,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_BaseI2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_TopI,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Stone_TopI2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_Local,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_Local2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_TextureUv_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Corner_HashArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Corner_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Corner_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Corner_HashArg32,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Corner_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Corner_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_HashArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_HashArg32,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_Value5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Site_Value6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_Polygon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonX,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonY,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonX2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonY2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonX3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonY3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonX4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_PolygonY4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_Clipped,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Fieldstone_Middle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Valid_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Emit_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Emit_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Hash_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_Modules,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_Modules2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_ModuleOffset,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_ModuleOffset2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_MaterialIndex,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_FittedPart,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_Value_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_Value_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_Value_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Resize_Value_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_Perpendicular,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_U,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_V,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_V2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_Value_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_Value_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_Value_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_PanelUv_Value_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_FindParts_Key,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_AxisFit_Border,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_AxisFit_Border2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_AxisFit_Border3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_AxisFit_Extended,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_TargetMin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Spans,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Spans2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Spans3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Spans4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Spans5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Spans6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_ProtectedEdge,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_ProtectedEdge2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_ProtectedEdge3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Center,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Left,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Create_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Slope_MaxArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Slope_MaxArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Slope_MaxArg12,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Slope_MaxArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_Slice_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientSkyColor_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientSkyColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientSkyColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientEquatorColor_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientEquatorColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientEquatorColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientGroundColor_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientGroundColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Start_AmbientGroundColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Update_NextCheck,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_DressRoom_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_DressRoom_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_DressRoom_AddWindowArg4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_DressRoom_AddWindowArg42,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddMasonry_Blocks,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddMasonry_Blocks2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddMasonry_Blocks3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddMasonry_Blocks4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddMasonry_TriangleCount,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Inward_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Inward_IsPositionInRoomArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Inward_IsPositionInRoomArg12,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Width2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Height2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Bottom,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Bottom2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Value5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Left,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Left2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Clearance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Clearance2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Clearance3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryFindWindow_Clearance4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryProjectObstacle_LocalBounds_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryProjectObstacle_P_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryProjectObstacle_P_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryProjectObstacle_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_TryProjectObstacle_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_SetPositionAndRotationArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Width,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Frame,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Frame2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Bottom,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Spring,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Top,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Half,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_MaxArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_MaxArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Outline,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Outline2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Segments,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_AddArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_AddArgument1_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BarArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BarArgument3_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BarArg6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument1_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument2_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Bars,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Bars2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Bars3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BarTop,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument2_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument1_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument2_Y3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z7,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument1_X3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument2_Y4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z8,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z9,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument2_Y5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_BoxArgument3_Z10,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_LocalPosition_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_LocalRotation_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_LocalRotation_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Intensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_Range,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_SpotAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_InnerSpotAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_ShadowStrength,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_ShadowBias,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_ShadowNormalBias,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddWindow_ShadowNearPlane,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Value5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Value6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Clearance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Clearance2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Clearance3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconces_Clearance4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_SetPositionAndRotationArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument2_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument1_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument2_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument3_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument2_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument2_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument3_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArg5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArg6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument2_Y3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument3_Z3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument2_Y4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument3_Z4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArg52,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArg62,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument2_Y3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument3_Z3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument1_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument2_Y4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument3_Z4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument1_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument2_Y5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument3_Z5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument1_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument2_Y6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArgument3_Z6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArg53,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BarArg63,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument2_Y5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument3_Z5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument1_X3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument2_Y6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_BoxArgument3_Z6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_LocalPosition_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_LocalRotation_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_LocalRotation_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_Range,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_SpotAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_InnerSpotAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_ShadowStrength,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_ShadowBias,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_ShadowNormalBias,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_ShadowNearPlane,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_LocalPosition_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_LocalPosition_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_Range2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_Intensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_ConfigureArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddSconce_ConfigureArg4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Sides,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Heights,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Heights2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Heights3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Heights4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Radii,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Radii2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Radii3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Radii4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Radii5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Angle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_Taper,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_AddArgument1_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_AddArgument3_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalPosition_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalScale_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalScale_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalScale_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalPosition_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalPosition_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalScale_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalScale_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_LocalScale_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_SetColorArgument2_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_CreateTorchFlame_SetColorArgument3_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_LocalPosition_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_LocalPosition_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_MaxParticles,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartLifetime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartLifetime2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartSize2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartSpeed2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartColor_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartColor_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartColor_A,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartColor_G2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartColor_B2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_StartColor_A2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_RateOverTime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_Radius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_SetKeysArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddTorchEmbers_SetKeysArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_Bar_Bar,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Value_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Value_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Value_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Value_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Value_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_AddAmbientLight_Intensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Configure_MistCount,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Configure_MistCount2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Configure_MistCount3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Configure_DustCount,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Configure_DustCount2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Configure_DustCount3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_MaxParticles,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_StartLifetime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_StartLifetime2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Strength,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Strength2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Frequency,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Frequency2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_ScrollSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_ScrollSpeed2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_SetKeysArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_SetKeysArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_SetKeysArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Size,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Size2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_MaxParticleSize,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_CreateSystem_MaxParticleSize2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Update_NextRefill,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Update_MinArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Update_MinArg12,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Size,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Size2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Size3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Size4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Opacity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Opacity2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Opacity3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Opacity4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Tint_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Tint_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Tint_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Tint_R2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Tint_G2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Tint_B2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Velocity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Velocity2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Velocity3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Velocity4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Velocity5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Velocity6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_StartLifetime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_StartLifetime2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_StartLifetime3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_StartLifetime4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_StartSize3D_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_StartSize3D_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Rotation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Rotation2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Refill_Rotation3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_TryPosition_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_TryPosition_Height2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_TryPosition_Height3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_TryPosition_Height4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_TryPosition_Height5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_TryPosition_Height6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_StaggerAge_RemainingLifetime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_StaggerAge_RemainingLifetime2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_NonSpotPriority,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyIntensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyHeight,

        /// <summary>
        /// Horizontal motion before resampling the calibrated floor.
        /// </summary>
        Room_Shadow_Resample,

        /// <summary>Vertical range of the floor probe.</summary>
        Room_Shadow_Range,

        /// <summary>Distance from eye level to the crown of the head.</summary>
        Room_Shadow_Crown,

        /// <summary>Minimum plausible player shadow height.</summary>
        Room_Shadow_Shortest,

        /// <summary>Maximum plausible player shadow height.</summary>
        Room_Shadow_Tallest,

        /// <summary>Speed of adapting to the player posture.</summary>
        Room_Shadow_AdjustSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyInner,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyShadowStrength,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyBias,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_KeyNormalBias,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_QuestLights,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_Color_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_Color_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_Color_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_Density,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_ClearDistance,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_LitDensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_Scattering,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_UiLightMinRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_UiLightIntensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_RoomLightMinRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_PointLightIntensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_SpotLightIntensity,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_SpotEpsilon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Fog_SpotFalloff,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Delta,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Delta2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Value5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Update_Rotation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Translate_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_UpdateFloor_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_ClampToFloor_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_Rise,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_Rise2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_Rise3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg32,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg42,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg33,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg43,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg34,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg35,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_RibArg44,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_AddMasonryArg5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_AddMasonryArg6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_AddMasonryArg52,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Build_AddMasonryArg62,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Partition_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_QuadScore_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Arch_MaxArg2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Arch_MaxArg22,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_QuadVault_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_QuadVault_Y2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TriangleVault_Y,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_ArchPath_AbsArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_RadialPath_Clamp01Arg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_RadialPath_Clamp01Arg12,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Lunette_Bottom,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Miter,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Inset,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_Inset2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_AddArg1,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_RibArg3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_RibArg4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_RibArg32,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Cornice_RibArg42,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Rib_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Rib_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Rib_Miter,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Rib_Outward,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Rib_Outward2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline7,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline8,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline9,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Outline10,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Grooves,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_T,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_HalfWidth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_HalfWidth2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Notch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Notch2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_TimberProfile_Notch3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Triangle_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_Pulse,

        /// <summary>
        /// Relative variation of the local sconce and candle lights.
        /// </summary>
        Room_Torch_LightDepth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_Pulse2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_Tremor,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_Strength,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_Strength2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_Strength3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_LocalScale_X,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_LocalScale_X2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_LocalScale_Z,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_LocalScale_Z2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_LocalRotation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Torch_Update_LocalRotation2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Perpendicular,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Longitudinal,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Across,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Across2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Panel,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Panel2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Depth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Depth2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Depth3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value5,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Spacing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Spacing2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Band,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Polygon,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Buffer,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Variation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Variation2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Variation3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Center,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Center2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_HalfWidth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_HalfWidth2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_GrainDepth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_GrainDepth2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Joint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Bevel,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Levels,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Levels2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value6,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value7,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Taper,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Fibre,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Fibre2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Chip,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Chip2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Chip3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Weathering,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Weathering2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Weathering3,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Weathering4,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Wear,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Wear2,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Wood_Carve_Value8,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Death_Duration,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_PauseZone_Radius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_MaxRms,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_MinCorrelation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Lod_Hysteresis,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Lod_Interval,

        /// <summary>
        /// Minimum distance displayed when leaving the pause area.
        /// </summary>
        Ui_PauseZone_MinDisplayDistance,

        /// <summary>Monster navigation body dimension in metres.</summary>
        Monster_Navigation_Radius,

        /// <summary>Monster navigation body dimension in metres.</summary>
        Monster_Navigation_Height,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_Volume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_HudScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_LeftHand,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_HighContrast,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Preferences_ReducedMotion,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HudGold_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HudGold_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HudGold_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Ink_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Ink_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Ink_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Gold_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Gold_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Gold_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Ivory_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Ivory_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_Ivory_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartEdge_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartEdge_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartEdge_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartFull_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartFull_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartFull_B,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartEmpty_R,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartEmpty_G,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Colors_HeartEmpty_B,

        /// <summary>Room ambience setting.</summary>
        Items_Ambience_Music,

        /// <summary>
        /// Low score volume while the player is in the foyer.
        /// </summary>
        Items_Ambience_Lobby,

        /// <summary>Room ambience setting.</summary>
        Items_Ambience_Noise,

        /// <summary>Room ambience setting.</summary>
        Items_Ambience_NearDelay,

        /// <summary>Room ambience setting.</summary>
        Items_Ambience_FarDelay,

        /// <summary>Room ambience setting.</summary>
        Items_Ambience_Radius,

        /// <summary>Room ambience setting.</summary>
        Items_Ambience_Far,

        /// <summary>Maximum simultaneous room sounds.</summary>
        Items_Feedback_Voices,

        /// <summary>Radius of full-volume sound in metres.</summary>
        Items_Feedback_Near,

        /// <summary>Range of a room cue in metres.</summary>
        Items_Feedback_Far,

        /// <summary>Master gain for interactions and footsteps.</summary>
        Items_Feedback_Gain,

        /// <summary>Small random variation for repeated clips.</summary>
        Items_Feedback_PitchSpread,

        /// <summary>
        /// Reject discontinuous tracking movements in metres.
        /// </summary>
        Items_Feedback_MaxSample,

        /// <summary>Minimum walking speed in metres per second.</summary>
        Items_Feedback_MinWalkSpeed,

        /// <summary>Travel distance between steps in metres.</summary>
        Items_Feedback_Stride,

        /// <summary>Lateral position of the footfalls in metres.</summary>
        Items_Feedback_StepSpread,

        /// <summary>Maximum footstep floor probe length in metres.</summary>
        Items_Feedback_FloorProbe,

        /// <summary>Identifier in the packaged configuration.</summary>
        Items_Impact_MinSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Items_Impact_Noise,

        /// <summary>Identifier in the packaged configuration.</summary>
        Items_Impact_BreakSpeed,

        /// <summary>Travel in meters before a released vial shatters.</summary>
        Items_Impact_VialRange,

        /// <summary>Minimum speed to dislodge a resting prop.</summary>
        Items_Impact_RestPushSpeed,

        /// <summary>Seconds before a broken vial reappears.</summary>
        Items_Impact_VialReturn,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_RetreatAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Navigation_WideRetreatAngle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_MinWindows,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_VisionFov,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_InvestigateDistance,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_ChaseDistance,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_AttackDistance,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_VisionAcquireDelay,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_VisionLoseDelay,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_HearingRange,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_HearingThreshold,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_VisualMemoryDuration,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_NoiseMemoryDuration,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_InvestigateDuration,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_NoiseEstimate,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_SearchDuration,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_SearchRadius,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_ChasePersistence,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_PatrolSpeed,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_InvestigateSpeed,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_SearchSpeed,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_ChaseSpeed,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_AttackCooldown,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_ImpactThresholdMultiplier,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_SlowSpeedMultiplier,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_SlowDurationMultiplier,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_StunDurationMultiplier,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Peaceful_MonsterEnabled,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Easy_MonsterEnabled,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Normal_MonsterEnabled,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Hard_MonsterEnabled,

        /// <summary>Difficulty configuration key.</summary>
        Difficulty_Hardcore_MonsterEnabled,

        /// <summary>Number of KNN neighbors.</summary>
        Ui_Hands_Knn_Neighbors,

        /// <summary>Stable duration for a gesture press in seconds.</summary>
        Ui_Hands_PressHold,

        /// <summary>Maximum fingertip contact distance in meters.</summary>
        Ui_Hands_TouchDepth,

        /// <summary>Maximum pointing distance in meters.</summary>
        Ui_Hands_RayRange,

        /// <summary>Maximum item grab distance in meters.</summary>
        Ui_Hands_GrabRadius,

        /// <summary>Tracked throw setting.</summary>
        Ui_Hands_ThrowSampleGap,

        /// <summary>Tracked throw setting.</summary>
        Ui_Hands_ThrowSampleDistance,

        /// <summary>Maximum release speed in meters per second.</summary>
        Ui_Hands_ThrowSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_GripPadRadius,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_PinchReleaseGap,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_GripPinchReach,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_GripTrackingGrace,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_PointerPadding,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_PointerMemory,

        /// <summary>Maximum reach of the hand laser in meters.</summary>
        Ui_Hands_LaserReach,

        /// <summary>Short ray tolerance from the physical fingertip.</summary>
        Ui_Hands_LaserPad,

        /// <summary>Final distance of a laser-grabbed object.</summary>
        Ui_Hands_LaserCarry,

        /// <summary>Closing speed of a laser-grabbed object.</summary>
        Ui_Hands_LaserReelSpeed,

        /// <summary>Thickness of the short hand laser.</summary>
        Ui_Hands_LaserWidth,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_CapContactRadius,

        /// <summary>Maximum thumb-index gap to pinch a bottle cap.</summary>
        Ui_Hands_CapPinchGap,

        /// <summary>Tracked input setting.</summary>
        Ui_Hands_CapRetention,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_IndexPinchGap,

        /// <summary>Thumb-to-middle contact to open the pause book.</summary>
        Ui_Hands_MenuPinchGap,

        /// <summary>
        /// Thumb-to-middle distance required to rearm the gesture.
        /// </summary>
        Ui_Hands_MenuPinchRelease,

        /// <summary>Release gap for the tracked index gesture.</summary>
        Ui_Hands_IndexTrackingRelease,

        /// <summary>Index contact margin over other fingertips.</summary>
        Ui_Hands_PinchFingerMargin,

        /// <summary>New grimoire pinch gap in meters.</summary>
        Ui_Hands_BookPinchGap,

        /// <summary>Release threshold for a locked grimoire pinch.</summary>
        Ui_Hands_BookPinchRelease,

        /// <summary>
        /// Reference wrist-to-knuckle length for a book pinch.
        /// </summary>
        Ui_Hands_PinchPalmLength,

        /// <summary>
        /// How long brief loss of hand input may be recovered.
        /// </summary>
        Ui_Hands_BookTrackingGrace,

        /// <summary>
        /// How long the aim is remembered as the fingers close.
        /// </summary>
        Ui_Hands_BookAimMemory,

        /// <summary>Target padding in meters on the actual page.</summary>
        Ui_Hands_BookAimPadding,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_GripHoldRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_GripGrace,

        /// <summary>Separation required to steer with both hands.</summary>
        Ui_Hands_TwoHandSpan,

        /// <summary>Time constant of object rotation in a held grip.</summary>
        Ui_Hands_HeldRotationTime,

        /// <summary>Radius of the swept palm volume.</summary>
        Ui_Hands_PalmHitRadius,

        /// <summary>Minimum contact speed of a deliberate hand push.</summary>
        Ui_Hands_HandPushSpeed,

        /// <summary>Effective moving mass of a hand.</summary>
        Ui_Hands_HandPushMass,

        /// <summary>Top speed imparted by hand contact.</summary>
        Ui_Hands_HandPushMaxSpeed,

        /// <summary>Depth of the grip center relative to the palm.</summary>
        Ui_Hands_PalmGripDepth,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_ReleaseFilter,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_ReleaseSpin,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_DropSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Ui_Hands_Knn_SamplePeriod,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CapTurn,

        /// <summary>
        /// Minimum deliberate rotation before assisted opening.
        /// </summary>
        Escape_CapAssistStart,

        /// <summary>Idle seconds before a loosened stopper opens.</summary>
        Escape_CapAssistDelay,

        /// <summary>Degrees per second during assisted opening.</summary>
        Escape_CapAssistSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CapPull,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CapSupportSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_DesktopCapSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CapStep,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CapRadius,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CapMass,

        /// <summary>Sideways motion of a freshly detached cork.</summary>
        Escape_CapReleaseSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_VialSeparationSpeed,

        /// <summary>Maximum accepted pose feature distance.</summary>
        Ui_Hands_Knn_PoseDistance,

        /// <summary>Whether to use the webcam pose training profile.</summary>
        Ui_Hands_Knn_WebcamProfile,

        /// <summary>Neighbor rejection radius of the webcam profile.</summary>
        Ui_Hands_Knn_WebcamDistance,

        /// <summary>Maximum normalized thumb-to-finger contact gap.</summary>
        Ui_Hands_Knn_ContactLimit,

        /// <summary>Maximum accepted motion feature distance.</summary>
        Ui_Hands_Knn_MotionDistance,

        /// <summary>Minimum valid distal finger length in meters.</summary>
        Ui_Hands_Knn_MinFingerLength,

        /// <summary>Minimum wrist speed in meters per second.</summary>
        Ui_Hands_Knn_MinMotionSpeed,

        /// <summary>
        /// Maximum time between valid hand samples in seconds.
        /// </summary>
        Ui_Hands_Knn_MaxSampleGap,

        /// <summary>Vertical distance from tracked eyes to the neck.</summary>
        Monster_Animation_Contact_NeckOffset,

        /// <summary>Radius for the final U-shaped grip in metres.</summary>
        Monster_Animation_Contact_NeckRadius,

        /// <summary>Phase when the palm reaches the table.</summary>
        Monster_Animation_Contact_PlantProgress,

        /// <summary>Phase when the palm starts leaving the table.</summary>
        Monster_Animation_Contact_LiftProgress,

        /// <summary>Start of the chest thrust within the grip.</summary>
        Monster_Animation_Contact_ChestStart,

        /// <summary>End of the chest thrust within the grip.</summary>
        Monster_Animation_Contact_ChestEnd,

        /// <summary>Fraction of rail length used by fabric motion.</summary>
        Monster_Animation_Contact_CurtainRipple,

        /// <summary>Slow half-cycles of curtain motion.</summary>
        Monster_Animation_Contact_CurtainPrimary,

        /// <summary>Fast half-cycles of curtain motion.</summary>
        Monster_Animation_Contact_CurtainSecondary,

        /// <summary>Weight of the fast curtain oscillation.</summary>
        Monster_Animation_Contact_CurtainMix,

        /// <summary>Maximum extra descent for low tables in metres.</summary>
        Monster_Animation_Contact_MaxTableDip,

        /// <summary>Phase of the recoil that leads to the stagger.</summary>
        Monster_Animation_RecoilExit,

        /// <summary>Phase when the lid reaches its highest point.</summary>
        Monster_Animation_Contact_LidRaised,

        /// <summary>Phase of the closing clip when the lid rests.</summary>
        Monster_Animation_Contact_LidRest,

        /// <summary>Time taken by a released barrel lid to fall.</summary>
        Monster_Animation_Contact_LidDropSeconds,

        /// <summary>Phase when the hand first grasps a barrel lid.</summary>
        Monster_Animation_Contact_LidGrip,

        /// <summary>Maximum heading change in a single turn.</summary>
        Monster_Animation_TurnDegrees,

        /// <summary>Normalized start of the body pivot.</summary>
        Monster_Animation_TurnBegin,

        /// <summary>Normalized end of the body pivot.</summary>
        Monster_Animation_TurnEnd,

        /// <summary>Underside depth relative to the metacarpal.</summary>
        Monster_Animation_Contact_PalmDepthRatio,

        /// <summary>Distance above the actual top of the table.</summary>
        Monster_Animation_Contact_TableClearance,

        /// <summary>World distance carried before release.</summary>
        Monster_Animation_Contact_LidCarry,

        /// <summary>Normalized release time in the drop clip.</summary>
        Monster_Animation_Contact_LidRelease,

        /// <summary>Maximum extra knee flexion in metres.</summary>
        Monster_Animation_Reach_Crouch,

        /// <summary>Maximum extra spine flexion in degrees.</summary>
        Monster_Animation_Reach_SpineBend,

        /// <summary>Maximum extra spine extension in degrees.</summary>
        Monster_Animation_Reach_Straighten,

        /// <summary>Spine correction speed in degrees per second.</summary>
        Monster_Animation_Reach_SpineSpeed,

        /// <summary>Crown height above the head pivot.</summary>
        Monster_Animation_Reach_HeadRadius,

        /// <summary>Top thickness for a solid furniture proxy.</summary>
        Monster_Animation_Reach_TopThickness,

        /// <summary>Time to prepare the pose in clip units.</summary>
        Monster_Animation_Reach_Anticipation,

        /// <summary>Preferred horizontal distance from the grip.</summary>
        Monster_Animation_Reach_Stance,

        /// <summary>Tolerance around the working distance.</summary>
        Monster_Animation_Reach_StanceSlack,

        /// <summary>Maximum local search detour to reach a prop.</summary>
        Monster_Animation_Reach_Approach,

        /// <summary>Lowest standing grip.</summary>
        Monster_Animation_Reach_MinGrip,

        /// <summary>Highest standing grip.</summary>
        Monster_Animation_Reach_MaxGrip,

        /// <summary>Swing of a hinged panel.</summary>
        Monster_Animation_Reach_Hinge,

        /// <summary>Lid lift above the barrel.</summary>
        Monster_Animation_Reach_LidLift,

        /// <summary>Curtain travel relative to width.</summary>
        Monster_Animation_Reach_Slide,

        /// <summary>Relative cabinet handle height.</summary>
        Monster_Animation_Reach_HandleHeight,

        /// <summary>Relative grip inset at the opening edge.</summary>
        Monster_Animation_Reach_HandleInset,

        /// <summary>Movable panel fraction of the fitted mesh.</summary>
        Monster_Animation_Reach_PanelDepth,

        /// <summary>Knee pole rotation during a low reach.</summary>
        Monster_Animation_Reach_KneeTurn,

        /// <summary>Hip setback per metre of deep crouch.</summary>
        Monster_Animation_Reach_Setback,

        /// <summary>Maximum knee turnout during table inspection.</summary>
        Monster_Animation_Contact_TableTurn,

        /// <summary>Desired distance from the closest table edge.</summary>
        Monster_Animation_Contact_TableStance,

        /// <summary>Radius reserved for a crouch near furniture.</summary>
        Monster_Animation_Contact_TableSpace,

        /// <summary>Extra wrist roll allowed on vertical grips.</summary>
        Monster_Animation_Reach_WristRoll,

        /// <summary>Animation gallery hold.</summary>
        Gallery_Hold,

        /// <summary>Animation gallery rest.</summary>
        Gallery_Rest,

        /// <summary>Animation gallery pace.</summary>
        Gallery_Pace,

        /// <summary>Animation gallery reach.</summary>
        Gallery_Reach,

        /// <summary>Animation gallery eyeLevel.</summary>
        Gallery_EyeLevel,

        /// <summary>Room decoration reach.</summary>
        Decor_Reach,

        /// <summary>Room decoration fitRatio.</summary>
        Decor_FitRatio,

        /// <summary>Room decoration tableInset.</summary>
        Decor_TableInset,

        /// <summary>Room decoration potionSize.</summary>
        Decor_PotionSize,

        /// <summary>Room decoration potionMass.</summary>
        Decor_PotionMass,

        /// <summary>Room decoration impact.</summary>
        Decor_Impact,

        /// <summary>Room decoration corkTravel.</summary>
        Decor_CorkTravel,

        /// <summary>Room decoration bookSize.</summary>
        Decor_BookSize,

        /// <summary>Room decoration bookMass.</summary>
        Decor_BookMass,

        /// <summary>Room decoration candleSize.</summary>
        Decor_CandleSize,

        /// <summary>Room decoration lanternSize.</summary>
        Decor_LanternSize,

        /// <summary>Room decoration lightRange.</summary>
        Decor_LightRange,

        /// <summary>Room decoration lightPower.</summary>
        Decor_LightPower,

        /// <summary>Range of the candle light in meters.</summary>
        Decor_CandleRange,

        /// <summary>Intensity of the candle's point light.</summary>
        Decor_CandlePower,

        /// <summary>Height of a free-standing barrel in meters.</summary>
        Decor_BarrelHeight,

        /// <summary>Height of a free-standing stool in meters.</summary>
        Decor_StoolHeight,

        /// <summary>
        /// Minimum hand release speed for an intentional lure.
        /// </summary>
        Items_Impact_ThrowMinSpeed,

        /// <summary>Maximum flight time before a lure expires.</summary>
        Items_Impact_ThrowWindow,

        /// <summary>Minimum landing speed for a distinct lure sound.</summary>
        Items_Impact_ThrowImpact,

        /// <summary>Audibility multiplier for an intentional impact.</summary>
        Items_Impact_ThrowNoiseMultiplier,

        /// <summary>Maximum distance from a lure to a walkable point.</summary>
        Items_Impact_ThrowProjection,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_Speed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_MouseLook,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_Reach,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_DepthStep,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_EyeHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_CrouchHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_BookSnap,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_RejectTime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_BookEject,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_PourTime,

        /// <summary>Spill allowance when an ingredient vial is empty.</summary>
        Escape_EmptyDoseLeeway,

        /// <summary>Escape potion's base stun duration.</summary>
        Escape_PotionStun,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_PourRadius,

        /// <summary>
        /// Depth below the cauldron lip where liquid is received.
        /// </summary>
        Escape_PourDepth,

        /// <summary>Travel limit of the cauldron after release.</summary>
        Escape_PotReturnRange,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_PourTilt,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_NoteFrequency,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_ChainTravel,

        /// <summary>
        /// Slack of the chain before attaching its counterweight.
        /// </summary>
        Escape_ChainTug,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_ChainSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_ChainNoise,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeCarrySpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeTurnSpeed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeTilt,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazePocket,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeBallHeight,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_BookRecheck,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_DesktopPourTilt,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_RevealTime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeFallTime,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeFallDepth,

        /// <summary>Playback multiplier during attack anticipation.</summary>
        Monster_Animation_Strike_WindupSpeed,

        /// <summary>Peak playback multiplier at the attack impact.</summary>
        Monster_Animation_Strike_ImpactSpeed,

        /// <summary>Playback multiplier during attack recovery.</summary>
        Monster_Animation_Strike_RecoverySpeed,

        /// <summary>Clip phase at which the strike accelerates.</summary>
        Monster_Animation_Strike_AccelerationStart,

        /// <summary>Clip phase at which recovery settles.</summary>
        Monster_Animation_Strike_RecoveryStart,

        /// <summary>Headset tracking response per second.</summary>
        Monster_Animation_Strike_AimResponse,

        /// <summary>Distance to stop short of the headset in metres.</summary>
        Monster_Animation_Strike_HelmetMargin,

        /// <summary>Fraction of reach held back from full extension.</summary>
        Monster_Animation_Strike_ReachReserve,

        /// <summary>Blend towards the outward elbow direction.</summary>
        Monster_Animation_Strike_ElbowBias,

        /// <summary>Strike solver tolerance in metres.</summary>
        Monster_Animation_Strike_SolverTolerance,

        /// <summary>Maximum iterations of the strike arm solver.</summary>
        Monster_Animation_Strike_SolverIterations,
    }
}
