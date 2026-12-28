namespace Project.Persistence.Constants
{
    /// <summary>Technical literals owned by DatabaseIdentifiers.</summary>
    internal static class DatabaseIdentifiers
    {
        /// <summary>
        /// Value used by ActiveContentVersionRow.declaration.
        /// </summary>
        internal const string TableActiveContentVersion =
            "active_content_version";

        /// <summary>Value used by ActiveContentVersionRow.Slot.</summary>
        internal const string ColumnSlot = "slot";

        /// <summary>
        /// Value used by ActiveContentVersionRow.ContentVersionId.
        /// </summary>
        internal const string ColumnContentVersionId = "content_version_id";

        /// <summary>Value used by AssetRefRow.declaration.</summary>
        internal const string TableAssetRefs = "asset_refs";

        /// <summary>Value used by AssetRefRow.Id.</summary>
        internal const string ColumnId = "id";

        /// <summary>Value used by AssetRefRow.UnityKey.</summary>
        internal const string ColumnUnityKey = "unity_key";

        /// <summary>Value used by AssetRefRow.Kind.</summary>
        internal const string ColumnKind = "kind";

        /// <summary>Value used by ContentVersionRow.declaration.</summary>
        internal const string TableContentVersions = "content_versions";

        /// <summary>Value used by ContentVersionRow.Label.</summary>
        internal const string ColumnLabel = "label";

        /// <summary>Value used by ContentVersionRow.CreatedAtUtcMs.</summary>
        internal const string ColumnCreatedAtUtcMs = "created_at_utc_ms";

        /// <summary>Value used by DifficultyRow.declaration.</summary>
        internal const string TableDifficulties = "difficulties";

        /// <summary>Value used by DifficultyRow.DisplayOrder.</summary>
        internal const string ColumnDisplayOrder = "display_order";

        /// <summary>Value used by DifficultyRow.AllowsMonster.</summary>
        internal const string ColumnAllowsMonster = "allows_monster";

        /// <summary>
        /// Value used by InteractionFeedbackSettingRow.declaration.
        /// </summary>
        internal const string TableInteractionFeedbackSettings =
            "interaction_feedback_settings";

        /// <summary>
        /// Value used by InteractionFeedbackSettingRow.InteractionProfileId.
        /// </summary>
        internal const string ColumnInteractionProfileId =
            "interaction_profile_id";

        /// <summary>
        /// Value used by InteractionFeedbackSettingRow.TargetKind.
        /// </summary>
        internal const string ColumnTargetKind = "target_kind";

        /// <summary>Value used by InteractionFeedbackSettingRow.Red.</summary>
        internal const string ColumnRed = "red";

        /// <summary>
        /// Value used by InteractionFeedbackSettingRow.Green.
        /// </summary>
        internal const string ColumnGreen = "green";

        /// <summary>Value used by InteractionFeedbackSettingRow.Blue.</summary>
        internal const string ColumnBlue = "blue";

        /// <summary>
        /// Value used by InteractionFeedbackSettingRow.Intensity.
        /// </summary>
        internal const string ColumnIntensity = "intensity";

        /// <summary>Value used by InteractionProfileRow.declaration.</summary>
        internal const string TableInteractionProfiles = "interaction_profiles";

        /// <summary>
        /// Value used by InteractionProfileRow.GrabDistanceM.
        /// </summary>
        internal const string ColumnGrabDistanceM = "grab_distance_m";

        /// <summary>
        /// Value used by InteractionProfileRow.PinchDistanceM.
        /// </summary>
        internal const string ColumnPinchDistanceM = "pinch_distance_m";

        /// <summary>
        /// Value used by InteractionProfileRow.PressDistanceM.
        /// </summary>
        internal const string ColumnPressDistanceM = "press_distance_m";

        /// <summary>
        /// Value used by InteractionProfileRow.OpenHandConfidence.
        /// </summary>
        internal const string ColumnOpenHandConfidence = "open_hand_confidence";

        /// <summary>
        /// Value used by InteractionProfileRow.ClosedHandConfidence.
        /// </summary>
        internal const string ColumnClosedHandConfidence =
            "closed_hand_confidence";

        /// <summary>
        /// Value used by InteractionProfileRow.PinchConfidence.
        /// </summary>
        internal const string ColumnPinchConfidence = "pinch_confidence";

        /// <summary>
        /// Value used by InteractionProfileRow.PointConfidence.
        /// </summary>
        internal const string ColumnPointConfidence = "point_confidence";

        /// <summary>
        /// Value used by InteractionProfileRow.GestureStabilizationMs.
        /// </summary>
        internal const string ColumnGestureStabilizationMs =
            "gesture_stabilization_ms";

        /// <summary>Value used by InteractionProfileRow.MaxChargeMs.</summary>
        internal const string ColumnMaxChargeMs = "max_charge_ms";

        /// <summary>
        /// Value used by InteractionProfileRow.MaxThrowSpeedMps.
        /// </summary>
        internal const string ColumnMaxThrowSpeedMps = "max_throw_speed_mps";

        /// <summary>
        /// Value used by InteractionProfileRow.AimSmoothingMs.
        /// </summary>
        internal const string ColumnAimSmoothingMs = "aim_smoothing_ms";

        /// <summary>Value used by PhysicsProfileRow.declaration.</summary>
        internal const string TablePhysicsProfiles = "physics_profiles";

        /// <summary>
        /// Value used by PhysicsProfileRow.MinImpactSpeedMps.
        /// </summary>
        internal const string ColumnMinImpactSpeedMps = "min_impact_speed_mps";

        /// <summary>Value used by PhysicsProfileRow.NoisePerMps.</summary>
        internal const string ColumnNoisePerMps = "noise_per_mps";

        /// <summary>
        /// Value used by PublishedContentVersionRow.declaration.
        /// </summary>
        internal const string TablePublishedContentVersions =
            "published_content_versions";

        /// <summary>
        /// Value used by PublishedContentVersionRow.PublishedAtUtcMs.
        /// </summary>
        internal const string ColumnPublishedAtUtcMs = "published_at_utc_ms";

        /// <summary>Value used by ImpactEffectKindRow.declaration.</summary>
        internal const string TableImpactEffectKinds = "impact_effect_kinds";

        /// <summary>Value used by InteractionKindRow.declaration.</summary>
        internal const string TableInteractionKinds = "interaction_kinds";

        /// <summary>Value used by ItemCapabilityKindRow.declaration.</summary>
        internal const string TableItemCapabilityKinds =
            "item_capability_kinds";

        /// <summary>Value used by ItemCapabilityRow.declaration.</summary>
        internal const string TableItemCapabilities = "item_capabilities";

        /// <summary>Value used by ItemCapabilityRow.ItemId.</summary>
        internal const string ColumnItemId = "item_id";

        /// <summary>Value used by ItemCapabilityRow.CapabilityId.</summary>
        internal const string ColumnCapabilityId = "capability_id";

        /// <summary>Value used by ItemFreeSettingRow.declaration.</summary>
        internal const string TableItemFreeSettings = "item_free_settings";

        /// <summary>Value used by ItemFreeSettingRow.PointId.</summary>
        internal const string ColumnPointId = "point_id";

        /// <summary>Value used by ItemFreeSettingRow.KindId.</summary>
        internal const string ColumnKindId = "kind_id";

        /// <summary>Value used by ItemFreeSettingRow.MaxTranslationM.</summary>
        internal const string ColumnMaxTranslationM = "max_translation_m";

        /// <summary>Value used by ItemFreeSettingRow.MaxRotationDeg.</summary>
        internal const string ColumnMaxRotationDeg = "max_rotation_deg";

        /// <summary>Value used by ItemImpactRuleRow.declaration.</summary>
        internal const string TableItemImpactRules = "item_impact_rules";

        /// <summary>Value used by ItemImpactRuleRow.EffectId.</summary>
        internal const string ColumnEffectId = "effect_id";

        /// <summary>Value used by ItemImpactRuleRow.MinStrengthKgMps.</summary>
        internal const string ColumnMinStrengthKgMps = "min_strength_kg_mps";

        /// <summary>Value used by ItemImpactRuleRow.BaseDurationMs.</summary>
        internal const string ColumnBaseDurationMs = "base_duration_ms";

        /// <summary>
        /// Value used by ItemInteractionPointRow.declaration.
        /// </summary>
        internal const string TableItemInteractionPoints =
            "item_interaction_points";

        /// <summary>
        /// Value used by ItemInteractionPointRow.PrefabBinding.
        /// </summary>
        internal const string ColumnPrefabBinding = "prefab_binding";

        /// <summary>Value used by ItemInteractionPointRow.ProximityM.</summary>
        internal const string ColumnProximityM = "proximity_m";

        /// <summary>Value used by ItemLightSettingRow.declaration.</summary>
        internal const string TableItemLightSettings = "item_light_settings";

        /// <summary>Value used by ItemLightSettingRow.RangeM.</summary>
        internal const string ColumnRangeM = "range_m";

        /// <summary>Value used by ItemLightSettingRow.InitiallyOn.</summary>
        internal const string ColumnInitiallyOn = "initially_on";

        /// <summary>Value used by ItemPressSettingRow.declaration.</summary>
        internal const string TableItemPressSettings = "item_press_settings";

        /// <summary>Value used by ItemPressSettingRow.AllowPinch.</summary>
        internal const string ColumnAllowPinch = "allow_pinch";

        /// <summary>Value used by ItemRotateSettingRow.declaration.</summary>
        internal const string TableItemRotateSettings = "item_rotate_settings";

        /// <summary>Value used by ItemRotateSettingRow.AxisX.</summary>
        internal const string ColumnAxisX = "axis_x";

        /// <summary>Value used by ItemRotateSettingRow.AxisY.</summary>
        internal const string ColumnAxisY = "axis_y";

        /// <summary>Value used by ItemRotateSettingRow.AxisZ.</summary>
        internal const string ColumnAxisZ = "axis_z";

        /// <summary>Value used by ItemRotateSettingRow.MinAngleDeg.</summary>
        internal const string ColumnMinAngleDeg = "min_angle_deg";

        /// <summary>Value used by ItemRotateSettingRow.MaxAngleDeg.</summary>
        internal const string ColumnMaxAngleDeg = "max_angle_deg";

        /// <summary>Value used by ItemRow.declaration.</summary>
        internal const string TableItems = "items";

        /// <summary>Value used by ItemRow.PrefabAssetId.</summary>
        internal const string ColumnPrefabAssetId = "prefab_asset_id";

        /// <summary>Value used by ItemRow.MassKg.</summary>
        internal const string ColumnMassKg = "mass_kg";

        /// <summary>Value used by ItemRow.BreakSpeedMps.</summary>
        internal const string ColumnBreakSpeedMps = "break_speed_mps";

        /// <summary>Value used by ItemRow.ImpactAudioAssetId.</summary>
        internal const string ColumnImpactAudioAssetId =
            "impact_audio_asset_id";

        /// <summary>Value used by ItemRow.BreakAudioAssetId.</summary>
        internal const string ColumnBreakAudioAssetId = "break_audio_asset_id";

        /// <summary>Value used by ItemSlideSettingRow.declaration.</summary>
        internal const string TableItemSlideSettings = "item_slide_settings";

        /// <summary>Value used by ItemSlideSettingRow.MinTravelM.</summary>
        internal const string ColumnMinTravelM = "min_travel_m";

        /// <summary>Value used by ItemSlideSettingRow.MaxTravelM.</summary>
        internal const string ColumnMaxTravelM = "max_travel_m";

        /// <summary>Value used by MonsterAbilityKindRow.declaration.</summary>
        internal const string TableMonsterAbilityKinds =
            "monster_ability_kinds";

        /// <summary>
        /// Value used by MonsterAnimationBindingRow.declaration.
        /// </summary>
        internal const string TableMonsterAnimationBindings =
            "monster_animation_bindings";

        /// <summary>
        /// Value used by MonsterAnimationBindingRow.MonsterId.
        /// </summary>
        internal const string ColumnMonsterId = "monster_id";

        /// <summary>Value used by MonsterAnimationBindingRow.Action.</summary>
        internal const string ColumnAction = "action";

        /// <summary>Value used by MonsterAnimationBindingRow.ClipId.</summary>
        internal const string ColumnClipId = "clip_id";

        /// <summary>
        /// Value used by MonsterAnimationBindingRow.PlaybackSpeed.
        /// </summary>
        internal const string ColumnPlaybackSpeed = "playback_speed";

        /// <summary>
        /// Value used by MonsterAnimationBindingRow.FinishTimeoutMs.
        /// </summary>
        internal const string ColumnFinishTimeoutMs = "finish_timeout_ms";

        /// <summary>Value used by MonsterAudioBindingRow.declaration.</summary>
        internal const string TableMonsterAudioBindings =
            "monster_audio_bindings";

        /// <summary>Value used by MonsterAudioBindingRow.Event.</summary>
        internal const string ColumnEvent = "event";

        /// <summary>
        /// Value used by MonsterAudioBindingRow.AudioAssetId.
        /// </summary>
        internal const string ColumnAudioAssetId = "audio_asset_id";

        /// <summary>Value used by MonsterAudioBindingRow.Volume.</summary>
        internal const string ColumnVolume = "volume";

        /// <summary>Value used by MonsterClipRow.declaration.</summary>
        internal const string TableMonsterClips = "monster_clips";

        /// <summary>Value used by MonsterClipRow.ClipName.</summary>
        internal const string ColumnClipName = "clip_name";

        /// <summary>Value used by MonsterClipRow.ClipAssetId.</summary>
        internal const string ColumnClipAssetId = "clip_asset_id";

        /// <summary>
        /// Value used by MonsterNavigationSettingRow.declaration.
        /// </summary>
        internal const string TableMonsterNavigationSettings =
            "monster_navigation_settings";

        /// <summary>
        /// Value used by MonsterNavigationSettingRow.ProjectionToleranceM.
        /// </summary>
        internal const string ColumnProjectionToleranceM =
            "projection_tolerance_m";

        /// <summary>
        /// Value used by MonsterNavigationSettingRow.AdjacencyToleranceM.
        /// </summary>
        internal const string ColumnAdjacencyToleranceM =
            "adjacency_tolerance_m";

        /// <summary>
        /// Value used by MonsterNavigationSettingRow.RepathIntervalMs.
        /// </summary>
        internal const string ColumnRepathIntervalMs = "repath_interval_ms";

        /// <summary>
        /// Value used by MonsterNavigationSettingRow.TargetMoveThresholdM.
        /// </summary>
        internal const string ColumnTargetMoveThresholdM =
            "target_move_threshold_m";

        /// <summary>
        /// Value used by MonsterProfileAbilityRow.declaration.
        /// </summary>
        internal const string TableMonsterProfileAbilities =
            "monster_profile_abilities";

        /// <summary>
        /// Value used by MonsterProfileAbilityRow.DifficultyId.
        /// </summary>
        internal const string ColumnDifficultyId = "difficulty_id";

        /// <summary>Value used by MonsterProfileAbilityRow.AbilityId.</summary>
        internal const string ColumnAbilityId = "ability_id";

        /// <summary>Value used by MonsterProfileRow.declaration.</summary>
        internal const string TableMonsterProfiles = "monster_profiles";

        /// <summary>Value used by MonsterProfileRow.VisionFovDeg.</summary>
        internal const string ColumnVisionFovDeg = "vision_fov_deg";

        /// <summary>
        /// Value used by MonsterProfileRow.InvestigateDistanceM.
        /// </summary>
        internal const string ColumnInvestigateDistanceM =
            "investigate_distance_m";

        /// <summary>Value used by MonsterProfileRow.ChaseDistanceM.</summary>
        internal const string ColumnChaseDistanceM = "chase_distance_m";

        /// <summary>Value used by MonsterProfileRow.AttackDistanceM.</summary>
        internal const string ColumnAttackDistanceM = "attack_distance_m";

        /// <summary>Value used by MonsterProfileRow.VisionAcquireMs.</summary>
        internal const string ColumnVisionAcquireMs = "vision_acquire_ms";

        /// <summary>Value used by MonsterProfileRow.VisionLoseMs.</summary>
        internal const string ColumnVisionLoseMs = "vision_lose_ms";

        /// <summary>Value used by MonsterProfileRow.HearingRangeM.</summary>
        internal const string ColumnHearingRangeM = "hearing_range_m";

        /// <summary>Value used by MonsterProfileRow.HearingThreshold.</summary>
        internal const string ColumnHearingThreshold = "hearing_threshold";

        /// <summary>Value used by MonsterProfileRow.VisualMemoryMs.</summary>
        internal const string ColumnVisualMemoryMs = "visual_memory_ms";

        /// <summary>Value used by MonsterProfileRow.NoiseMemoryMs.</summary>
        internal const string ColumnNoiseMemoryMs = "noise_memory_ms";

        /// <summary>
        /// Value used by MonsterProfileRow.InvestigateDurationMs.
        /// </summary>
        internal const string ColumnInvestigateDurationMs =
            "investigate_duration_ms";

        /// <summary>
        /// Value used by MonsterProfileRow.InvestigateDistanceEstimateM.
        /// </summary>
        internal const string ColumnInvestigateDistanceEstimateM =
            "investigate_distance_estimate_m";

        /// <summary>Value used by MonsterProfileRow.SearchDurationMs.</summary>
        internal const string ColumnSearchDurationMs = "search_duration_ms";

        /// <summary>Value used by MonsterProfileRow.SearchRadiusM.</summary>
        internal const string ColumnSearchRadiusM = "search_radius_m";

        /// <summary>
        /// Value used by MonsterProfileRow.ChasePersistenceMs.
        /// </summary>
        internal const string ColumnChasePersistenceMs = "chase_persistence_ms";

        /// <summary>Value used by MonsterProfileRow.PatrolSpeedMps.</summary>
        internal const string ColumnPatrolSpeedMps = "patrol_speed_mps";

        /// <summary>
        /// Value used by MonsterProfileRow.InvestigateSpeedMps.
        /// </summary>
        internal const string ColumnInvestigateSpeedMps =
            "investigate_speed_mps";

        /// <summary>Value used by MonsterProfileRow.SearchSpeedMps.</summary>
        internal const string ColumnSearchSpeedMps = "search_speed_mps";

        /// <summary>Value used by MonsterProfileRow.ChaseSpeedMps.</summary>
        internal const string ColumnChaseSpeedMps = "chase_speed_mps";

        /// <summary>Value used by MonsterProfileRow.AttackCooldownMs.</summary>
        internal const string ColumnAttackCooldownMs = "attack_cooldown_ms";

        /// <summary>
        /// Value used by MonsterProfileRow.RecoveryDurationMs.
        /// </summary>
        internal const string ColumnRecoveryDurationMs = "recovery_duration_ms";

        /// <summary>
        /// Value used by MonsterProfileRow.ImpactThresholdMultiplier.
        /// </summary>
        internal const string ColumnImpactThresholdMultiplier =
            "impact_threshold_multiplier";

        /// <summary>
        /// Value used by MonsterProfileRow.SlowSpeedMultiplier.
        /// </summary>
        internal const string ColumnSlowSpeedMultiplier =
            "slow_speed_multiplier";

        /// <summary>
        /// Value used by MonsterProfileRow.SlowDurationMultiplier.
        /// </summary>
        internal const string ColumnSlowDurationMultiplier =
            "slow_duration_multiplier";

        /// <summary>
        /// Value used by MonsterProfileRow.StunDurationMultiplier.
        /// </summary>
        internal const string ColumnStunDurationMultiplier =
            "stun_duration_multiplier";

        /// <summary>Value used by MonsterRow.declaration.</summary>
        internal const string TableMonsters = "monsters";

        /// <summary>Value used by MonsterRow.AnimatorAssetId.</summary>
        internal const string ColumnAnimatorAssetId = "animator_asset_id";

        /// <summary>Value used by MonsterRow.AttackRangeM.</summary>
        internal const string ColumnAttackRangeM = "attack_range_m";

        /// <summary>Value used by MonsterRow.NavAgentRadiusM.</summary>
        internal const string ColumnNavAgentRadiusM = "nav_agent_radius_m";

        /// <summary>Value used by MonsterRow.NavAgentHeightM.</summary>
        internal const string ColumnNavAgentHeightM = "nav_agent_height_m";

        /// <summary>Value used by RulesetMonsterRow.declaration.</summary>
        internal const string TableRulesetMonsters = "ruleset_monsters";

        /// <summary>Value used by RulesetMonsterRow.RulesetId.</summary>
        internal const string ColumnRulesetId = "ruleset_id";

        /// <summary>Value used by RulesetMonsterRow.RoomId.</summary>
        internal const string ColumnRoomId = "room_id";

        /// <summary>Value used by RulesetMonsterRow.SpawnAnchorId.</summary>
        internal const string ColumnSpawnAnchorId = "spawn_anchor_id";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.declaration.
        /// </summary>
        internal const string TablePuzzleAssemblyConditions =
            "puzzle_assembly_conditions";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.ScenarioId.
        /// </summary>
        internal const string ColumnScenarioId = "scenario_id";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.VariantId.
        /// </summary>
        internal const string ColumnVariantId = "variant_id";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.StepNumber.
        /// </summary>
        internal const string ColumnStepNumber = "step_number";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.ConditionNumber.
        /// </summary>
        internal const string ColumnConditionNumber = "condition_number";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.FirstPlacementId.
        /// </summary>
        internal const string ColumnFirstPlacementId = "first_placement_id";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.SecondPlacementId.
        /// </summary>
        internal const string ColumnSecondPlacementId = "second_placement_id";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.PositionToleranceM.
        /// </summary>
        internal const string ColumnPositionToleranceM = "position_tolerance_m";

        /// <summary>
        /// Value used by PuzzleAssemblyConditionRow.RotationToleranceDeg.
        /// </summary>
        internal const string ColumnRotationToleranceDeg =
            "rotation_tolerance_deg";

        /// <summary>Value used by PuzzleAudioActionRow.declaration.</summary>
        internal const string TablePuzzleAudioActions = "puzzle_audio_actions";

        /// <summary>Value used by PuzzleAudioActionRow.ActionNumber.</summary>
        internal const string ColumnActionNumber = "action_number";

        /// <summary>
        /// Value used by PuzzleAudioActionRow.SourcePlacementId.
        /// </summary>
        internal const string ColumnSourcePlacementId = "source_placement_id";

        /// <summary>Value used by PuzzleCodeConditionRow.declaration.</summary>
        internal const string TablePuzzleCodeConditions =
            "puzzle_code_conditions";

        /// <summary>
        /// Value used by PuzzleCodeConditionRow.KeypadPlacementId.
        /// </summary>
        internal const string ColumnKeypadPlacementId = "keypad_placement_id";

        /// <summary>
        /// Value used by PuzzleCodeConditionRow.ExpectedCode.
        /// </summary>
        internal const string ColumnExpectedCode = "expected_code";

        /// <summary>Value used by PuzzleHintRow.declaration.</summary>
        internal const string TablePuzzleHints = "puzzle_hints";

        /// <summary>Value used by PuzzleHintRow.HintNumber.</summary>
        internal const string ColumnHintNumber = "hint_number";

        /// <summary>Value used by PuzzleHintRow.Message.</summary>
        internal const string ColumnMessage = "message";

        /// <summary>Value used by PuzzleHintRow.AvailableAfterMs.</summary>
        internal const string ColumnAvailableAfterMs = "available_after_ms";

        /// <summary>Value used by PuzzleItemActionRow.declaration.</summary>
        internal const string TablePuzzleItemActions = "puzzle_item_actions";

        /// <summary>Value used by PuzzleItemActionRow.PlacementId.</summary>
        internal const string ColumnPlacementId = "placement_id";

        /// <summary>Value used by PuzzleItemActionRow.Operation.</summary>
        internal const string ColumnOperation = "operation";

        /// <summary>
        /// Value used by PuzzleItemEventConditionRow.declaration.
        /// </summary>
        internal const string TablePuzzleItemEventConditions =
            "puzzle_item_event_conditions";

        /// <summary>
        /// Value used by PuzzleItemEventConditionRow.RequiredCount.
        /// </summary>
        internal const string ColumnRequiredCount = "required_count";

        /// <summary>Value used by PuzzlePullConditionRow.declaration.</summary>
        internal const string TablePuzzlePullConditions =
            "puzzle_pull_conditions";

        /// <summary>
        /// Value used by PuzzleRotationConditionRow.declaration.
        /// </summary>
        internal const string TablePuzzleRotationConditions =
            "puzzle_rotation_conditions";

        /// <summary>
        /// Value used by PuzzleRotationConditionRow.TargetAngleDeg.
        /// </summary>
        internal const string ColumnTargetAngleDeg = "target_angle_deg";

        /// <summary>
        /// Value used by PuzzleRotationConditionRow.ToleranceDeg.
        /// </summary>
        internal const string ColumnToleranceDeg = "tolerance_deg";

        /// <summary>Value used by PuzzleRow.declaration.</summary>
        internal const string TablePuzzles = "puzzles";

        /// <summary>Value used by PuzzleRow.Title.</summary>
        internal const string ColumnTitle = "title";

        /// <summary>Value used by PuzzleRow.TechnicalDifficulty.</summary>
        internal const string ColumnTechnicalDifficulty =
            "technical_difficulty";

        /// <summary>Value used by PuzzleStepActionRow.declaration.</summary>
        internal const string TablePuzzleStepActions = "puzzle_step_actions";

        /// <summary>Value used by PuzzleStepConditionRow.declaration.</summary>
        internal const string TablePuzzleStepConditions =
            "puzzle_step_conditions";

        /// <summary>Value used by PuzzleStepRow.declaration.</summary>
        internal const string TablePuzzleSteps = "puzzle_steps";

        /// <summary>Value used by PuzzleStepRow.Instruction.</summary>
        internal const string ColumnInstruction = "instruction";

        /// <summary>Value used by PuzzleVariantRow.declaration.</summary>
        internal const string TablePuzzleVariants = "puzzle_variants";

        /// <summary>Value used by PuzzleVariantRow.PuzzleId.</summary>
        internal const string ColumnPuzzleId = "puzzle_id";

        /// <summary>
        /// Value used by RulesetPuzzlePrerequisiteRow.declaration.
        /// </summary>
        internal const string TableRulesetPuzzlePrerequisites =
            "ruleset_puzzle_prerequisites";

        /// <summary>
        /// Value used by RulesetPuzzlePrerequisiteRow.RequiredPuzzleId.
        /// </summary>
        internal const string ColumnRequiredPuzzleId = "required_puzzle_id";

        /// <summary>Value used by RulesetPuzzleRow.declaration.</summary>
        internal const string TableRulesetPuzzles = "ruleset_puzzles";

        /// <summary>Value used by RulesetPuzzleRow.RequiredForExit.</summary>
        internal const string ColumnRequiredForExit = "required_for_exit";

        /// <summary>Value used by LeaderboardRow.declaration.</summary>
        internal const string TableLeaderboards = "leaderboards";

        /// <summary>Value used by LeaderboardRow.RankedLayoutId.</summary>
        internal const string ColumnRankedLayoutId = "ranked_layout_id";

        /// <summary>Value used by LeaderboardRow.DisplayLimit.</summary>
        internal const string ColumnDisplayLimit = "display_limit";

        /// <summary>Value used by RulesetItemRow.declaration.</summary>
        internal const string TableRulesetItems = "ruleset_items";

        /// <summary>Value used by RulesetItemRow.SpawnOnStart.</summary>
        internal const string ColumnSpawnOnStart = "spawn_on_start";

        /// <summary>Value used by RulesetRoomLightRow.declaration.</summary>
        internal const string TableRulesetRoomLights = "ruleset_room_lights";

        /// <summary>Value used by RulesetRoomLightRow.LightId.</summary>
        internal const string ColumnLightId = "light_id";

        /// <summary>Value used by RulesetRow.declaration.</summary>
        internal const string TableRulesets = "rulesets";

        /// <summary>Value used by ScenarioItemRow.declaration.</summary>
        internal const string TableScenarioItems = "scenario_items";

        /// <summary>Value used by ScenarioItemRow.AnchorId.</summary>
        internal const string ColumnAnchorId = "anchor_id";

        /// <summary>Value used by ScenarioRow.declaration.</summary>
        internal const string TableScenarios = "scenarios";

        /// <summary>Value used by ScenarioRow.PlayerSpawnAnchorId.</summary>
        internal const string ColumnPlayerSpawnAnchorId =
            "player_spawn_anchor_id";

        /// <summary>Value used by ScenarioRow.ExitAnchorId.</summary>
        internal const string ColumnExitAnchorId = "exit_anchor_id";

        /// <summary>Value used by ScenarioRow.PhysicsProfileId.</summary>
        internal const string ColumnPhysicsProfileId = "physics_profile_id";

        /// <summary>Value used by GameSessionRow.declaration.</summary>
        internal const string TableGameSessions = "game_sessions";

        /// <summary>Value used by GameSessionRow.PlayerId.</summary>
        internal const string ColumnPlayerId = "player_id";

        /// <summary>Value used by GameSessionRow.StartedAtUtcMs.</summary>
        internal const string ColumnStartedAtUtcMs = "started_at_utc_ms";

        /// <summary>Value used by GameSessionRow.FinishedAtUtcMs.</summary>
        internal const string ColumnFinishedAtUtcMs = "finished_at_utc_ms";

        /// <summary>Value used by GameSessionRow.DurationMs.</summary>
        internal const string ColumnDurationMs = "duration_ms";

        /// <summary>Value used by GameSessionRow.Outcome.</summary>
        internal const string ColumnOutcome = "outcome";

        /// <summary>Value used by GameSessionRow.LeaderboardEligible.</summary>
        internal const string ColumnLeaderboardEligible =
            "leaderboard_eligible";

        /// <summary>Value used by PlayerRulesetStatsRow.declaration.</summary>
        internal const string TablePlayerRulesetStats = "player_ruleset_stats";

        /// <summary>
        /// Value used by PlayerRulesetStatsRow.SessionsPlayed.
        /// </summary>
        internal const string ColumnSessionsPlayed = "sessions_played";

        /// <summary>Value used by PlayerRulesetStatsRow.Wins.</summary>
        internal const string ColumnWins = "wins";

        /// <summary>Value used by PlayerRulesetStatsRow.Losses.</summary>
        internal const string ColumnLosses = "losses";

        /// <summary>
        /// Value used by PlayerRulesetStatsRow.BestWinDurationMs.
        /// </summary>
        internal const string ColumnBestWinDurationMs = "best_win_duration_ms";

        /// <summary>
        /// Value used by SessionFurniturePoseRow.declaration.
        /// </summary>
        internal const string TableSessionFurniturePoses =
            "session_furniture_poses";

        /// <summary>
        /// Value used by SessionFurniturePoseRow.FurnitureId.
        /// </summary>
        internal const string ColumnFurnitureId = "furniture_id";

        /// <summary>Value used by SessionFurniturePoseRow.PositionXM.</summary>
        internal const string ColumnPositionXM = "position_x_m";

        /// <summary>Value used by SessionFurniturePoseRow.PositionYM.</summary>
        internal const string ColumnPositionYM = "position_y_m";

        /// <summary>Value used by SessionFurniturePoseRow.PositionZM.</summary>
        internal const string ColumnPositionZM = "position_z_m";

        /// <summary>Value used by SessionFurniturePoseRow.RotationX.</summary>
        internal const string ColumnRotationX = "rotation_x";

        /// <summary>Value used by SessionFurniturePoseRow.RotationY.</summary>
        internal const string ColumnRotationY = "rotation_y";

        /// <summary>Value used by SessionFurniturePoseRow.RotationZ.</summary>
        internal const string ColumnRotationZ = "rotation_z";

        /// <summary>Value used by SessionFurniturePoseRow.RotationW.</summary>
        internal const string ColumnRotationW = "rotation_w";

        /// <summary>Value used by SessionItemStatsRow.declaration.</summary>
        internal const string TableSessionItemStats = "session_item_stats";

        /// <summary>Value used by SessionItemStatsRow.Grabs.</summary>
        internal const string ColumnGrabs = "grabs";

        /// <summary>Value used by SessionItemStatsRow.Throws.</summary>
        internal const string ColumnThrows = "throws";

        /// <summary>Value used by SessionItemStatsRow.Activations.</summary>
        internal const string ColumnActivations = "activations";

        /// <summary>Value used by SessionItemStatsRow.Breaks.</summary>
        internal const string ColumnBreaks = "breaks";

        /// <summary>Value used by SessionMonsterStatsRow.declaration.</summary>
        internal const string TableSessionMonsterStats =
            "session_monster_stats";

        /// <summary>Value used by SessionMonsterStatsRow.SpawnId.</summary>
        internal const string ColumnSpawnId = "spawn_id";

        /// <summary>
        /// Value used by SessionMonsterStatsRow.ConfirmedDetections.
        /// </summary>
        internal const string ColumnConfirmedDetections =
            "confirmed_detections";

        /// <summary>
        /// Value used by SessionMonsterStatsRow.NoisesPerceived.
        /// </summary>
        internal const string ColumnNoisesPerceived = "noises_perceived";

        /// <summary>Value used by SessionMonsterStatsRow.Chases.</summary>
        internal const string ColumnChases = "chases";

        /// <summary>Value used by SessionMonsterStatsRow.Attacks.</summary>
        internal const string ColumnAttacks = "attacks";

        /// <summary>Value used by SessionMonsterStatsRow.Stuns.</summary>
        internal const string ColumnStuns = "stuns";

        /// <summary>Value used by SessionPuzzleStatsRow.declaration.</summary>
        internal const string TableSessionPuzzleStats = "session_puzzle_stats";

        /// <summary>Value used by SessionPuzzleStatsRow.AttemptCount.</summary>
        internal const string ColumnAttemptCount = "attempt_count";

        /// <summary>Value used by SessionPuzzleStatsRow.HintsUsed.</summary>
        internal const string ColumnHintsUsed = "hints_used";

        /// <summary>
        /// Value used by SessionPuzzleStatsRow.AvailableAtElapsedMs.
        /// </summary>
        internal const string ColumnAvailableAtElapsedMs =
            "available_at_elapsed_ms";

        /// <summary>
        /// Value used by SessionPuzzleStatsRow.SolvedAtElapsedMs.
        /// </summary>
        internal const string ColumnSolvedAtElapsedMs = "solved_at_elapsed_ms";

        /// <summary>
        /// Value used by SessionRoomCalibrationRow.declaration.
        /// </summary>
        internal const string TableSessionRoomCalibrations =
            "session_room_calibrations";

        /// <summary>
        /// Value used by SessionRoomCalibrationRow.FixedMarkersSeen.
        /// </summary>
        internal const string ColumnFixedMarkersSeen = "fixed_markers_seen";

        /// <summary>
        /// Value used by SessionRoomCalibrationRow.PositionErrorM.
        /// </summary>
        internal const string ColumnPositionErrorM = "position_error_m";

        /// <summary>
        /// Value used by SessionRoomCalibrationRow.RotationErrorDeg.
        /// </summary>
        internal const string ColumnRotationErrorDeg = "rotation_error_deg";

        /// <summary>Value used by SessionStatisticRow.SessionId.</summary>
        internal const string ColumnSessionId = "session_id";

        /// <summary>Value used by FurnitureRow.declaration.</summary>
        internal const string TableFurniture = "furniture";

        /// <summary>Value used by FurnitureRow.WidthM.</summary>
        internal const string ColumnWidthM = "width_m";

        /// <summary>Value used by FurnitureRow.HeightM.</summary>
        internal const string ColumnHeightM = "height_m";

        /// <summary>Value used by FurnitureRow.DepthM.</summary>
        internal const string ColumnDepthM = "depth_m";

        /// <summary>Value used by FurnitureRow.VisiblePrefabAssetId.</summary>
        internal const string ColumnVisiblePrefabAssetId =
            "visible_prefab_asset_id";

        /// <summary>
        /// Value used by FurnitureRow.CollisionPrefabAssetId.
        /// </summary>
        internal const string ColumnCollisionPrefabAssetId =
            "collision_prefab_asset_id";

        /// <summary>
        /// Value used by FurnitureRow.RequiredForCalibration.
        /// </summary>
        internal const string ColumnRequiredForCalibration =
            "required_for_calibration";

        /// <summary>Value used by QrMarkerRow.declaration.</summary>
        internal const string TableQrMarkers = "qr_markers";

        /// <summary>Value used by QrMarkerRow.Payload.</summary>
        internal const string ColumnPayload = "payload";

        /// <summary>Value used by QrMarkerRow.EdgeSizeM.</summary>
        internal const string ColumnEdgeSizeM = "edge_size_m";

        /// <summary>Value used by QrMarkerRow.LocalPositionXM.</summary>
        internal const string ColumnLocalPositionXM = "local_position_x_m";

        /// <summary>Value used by QrMarkerRow.LocalPositionYM.</summary>
        internal const string ColumnLocalPositionYM = "local_position_y_m";

        /// <summary>Value used by QrMarkerRow.LocalPositionZM.</summary>
        internal const string ColumnLocalPositionZM = "local_position_z_m";

        /// <summary>Value used by QrMarkerRow.LocalRotationX.</summary>
        internal const string ColumnLocalRotationX = "local_rotation_x";

        /// <summary>Value used by QrMarkerRow.LocalRotationY.</summary>
        internal const string ColumnLocalRotationY = "local_rotation_y";

        /// <summary>Value used by QrMarkerRow.LocalRotationZ.</summary>
        internal const string ColumnLocalRotationZ = "local_rotation_z";

        /// <summary>Value used by QrMarkerRow.LocalRotationW.</summary>
        internal const string ColumnLocalRotationW = "local_rotation_w";

        /// <summary>
        /// Value used by RankedLayoutFurnitureRow.declaration.
        /// </summary>
        internal const string TableRankedLayoutFurniture =
            "ranked_layout_furniture";

        /// <summary>Value used by RankedLayoutFurnitureRow.LayoutId.</summary>
        internal const string ColumnLayoutId = "layout_id";

        /// <summary>
        /// Value used by RankedLayoutFurnitureRow.ExpectedAnchorId.
        /// </summary>
        internal const string ColumnExpectedAnchorId = "expected_anchor_id";

        /// <summary>Value used by RankedLayoutRow.declaration.</summary>
        internal const string TableRankedLayouts = "ranked_layouts";

        /// <summary>Value used by RoomAnchorRow.declaration.</summary>
        internal const string TableRoomAnchors = "room_anchors";

        /// <summary>
        /// Value used by RoomCalibrationSettingRow.declaration.
        /// </summary>
        internal const string TableRoomCalibrationSettings =
            "room_calibration_settings";

        /// <summary>
        /// Value used by RoomCalibrationSettingRow.MinFixedMarkers.
        /// </summary>
        internal const string ColumnMinFixedMarkers = "min_fixed_markers";

        /// <summary>
        /// Value used by RoomCalibrationSettingRow.DetectionTimeoutMs.
        /// </summary>
        internal const string ColumnDetectionTimeoutMs = "detection_timeout_ms";

        /// <summary>Value used by RoomDecorationRow.declaration.</summary>
        internal const string TableRoomDecorations = "room_decorations";

        /// <summary>Value used by RoomLightRow.declaration.</summary>
        internal const string TableRoomLights = "room_lights";

        /// <summary>Value used by RoomRow.declaration.</summary>
        internal const string TableRooms = "rooms";

        /// <summary>Value used by RoomRow.SceneAssetId.</summary>
        internal const string ColumnSceneAssetId = "scene_asset_id";

        /// <summary>Value used by RoomRow.VisibleAssetId.</summary>
        internal const string ColumnVisibleAssetId = "visible_asset_id";

        /// <summary>Value used by RoomRow.CollisionAssetId.</summary>
        internal const string ColumnCollisionAssetId = "collision_asset_id";

        /// <summary>Value used by RoomRow.AmbienceAudioAssetId.</summary>
        internal const string ColumnAmbienceAudioAssetId =
            "ambience_audio_asset_id";

        /// <summary>Value used by RoomRow.AmbienceVolume.</summary>
        internal const string ColumnAmbienceVolume = "ambience_volume";

        /// <summary>
        /// Assembly authorized to exercise the internal configuration parser.
        /// </summary>
        internal const string EditModeTestAssembly = "Project.Tests.EditMode";
    }
}
