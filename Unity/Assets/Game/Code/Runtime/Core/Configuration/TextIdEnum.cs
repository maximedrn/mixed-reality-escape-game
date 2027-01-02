namespace Project.Core.Configuration
{
    /// <summary>
    /// Stable identifiers declared in the corresponding configuration document.
    /// </summary>
    public enum TextId
    {
        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Plaque,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Objective,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ObjectiveExit,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ExitHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ExitReady,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ExitLocked,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Won,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_InstallFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_MissingAsset,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_InstallResult,

        /// <summary>Actual audio mix sample at the headset listener.</summary>
        Escape_AudioOutput,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Lever,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_LeverInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_LeverHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Chain,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChainInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChainHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Scale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ScaleInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ScaleHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Valves,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ValvesInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ValvesHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Recipe,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RecipeInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RecipeHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Books,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_BooksInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_BooksHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Chest,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChestInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ChestHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Lantern,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_LanternInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_LanternHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Seal,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_SealInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_SealHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Cabinet,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_CabinetInstruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_CabinetHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ClueValves,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ClueChest,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_ClueSeal,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RuneOne,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RuneTwo,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RuneThree,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_RuneFour,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Leaf,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Ash,

        /// <summary>Identifier in the packaged configuration.</summary>
        Puzzle_Ember,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomBudget_LodSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomBudget_BoundsChanged,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomBudget_MaterialLost,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomBudget_StreamingSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_SurfaceRepair_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Furniture_ModelMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Furniture_BoundsMismatch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Furniture_TemplateSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Furniture_TextureDecodeFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Furniture_TextureMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_Timeout,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ForwardAnimation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ForwardNavigation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ReverseAnimation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ReverseNavigation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_LecternDissolve,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_PausePlacement,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_OutsideResume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ReturningResume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ResumeDissolve,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_Passed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_ButtonMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoireValidation_FaceMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_GrimoirePreview_Capture,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_RoomRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_HandsMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_SaveFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Death_Title,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_WallUnavailable,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_LecternPlaced,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_SetupMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Play,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Peaceful_Name,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Start,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_HideBook,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_HudPosition,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_HeartPosition,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_HeartCount,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_HintOverlay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_PauseRestore,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_OutsideResume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_ReturningResume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Back,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Resume,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_ResumeHud,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Replay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_ReplayFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_DefeatOverlay,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_DefeatTimeout,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_DefeatPassed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_ValidationPassed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Grimoire_ButtonMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_RoomRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_ExportRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_ClipsMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_RenderBounds,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_RigScale,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_LodMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_AssetSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_AudioMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_NavigationMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_AstarDisconnected,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_NavigationPassed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_CorridorFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_DisconnectedRegions,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_CorridorPassed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Monster_FunnelOutside,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomBuild_Failed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_SelectSnapshot,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_SceneRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_ScanRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_AnchorsMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_UnsupportedSnapshot,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_MaterialMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_RoomImport_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Title,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Instruction,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_FixedScene,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Export,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Browse,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_ExportFile,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Analyze,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Ignored,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_LowConfidence,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Alignment,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Orientation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Rotation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Translation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Metrics,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_KeepUnmatched,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Uncertain,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_ManualVerified,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Generate,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_OriginalSceneRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_AlignmentFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_Scan_Generated,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_ArchiveMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_FormatUnsupported,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_SingleRoom,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_WallDimensions,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_WallsMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_FurnitureDimensions,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_VersionUnsupported,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_ContentMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_MrukExpected,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_MrukSingleRoom,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_FloorMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_WallPose,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_MrukWallsMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_SizeInvalid,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_TransformInvalid,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanRead_RotationInvalid,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_DuplicateFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_OriginalRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_ScanMismatch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_AlreadyImported,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_ProgressTitle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_Progress,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_SaveFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_FitFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_FirstFurnitureMismatch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Editor_ScanBuild_OverlapsRemoved,

        /// <summary>Identifier in the packaged configuration.</summary>
        PauseZone_Placed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Lives,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Health,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Threat,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_HealthUnavailable,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Peaceful,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_ThreatUnavailable,

        /// <summary>Identifier in the packaged configuration.</summary>
        Calibration_Realigning,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_Outside,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_Active,

        /// <summary>Identifier in the packaged configuration.</summary>
        Calibration_Wait,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_FindSpace,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Title,

        /// <summary>Two lines on the opening spread.</summary>
        Menu_BookTitle,

        /// <summary>Subtitle below the cover lettering.</summary>
        Menu_BookSubtitle,

        /// <summary>Previous difficulty arrow.</summary>
        Menu_PreviousDifficulty,

        /// <summary>Next difficulty arrow.</summary>
        Menu_NextDifficulty,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Subtitle,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Intro,

        /// <summary>Heading over the entry spread's left leaf.</summary>
        Menu_TipsTitle,

        /// <summary>Brief advice printed throughout preparation.</summary>
        Menu_TipPinch,

        /// <summary>Advice accompanying the small grimoire engraving.</summary>
        Menu_TipBooks,

        /// <summary>Advice accompanying the locked door engraving.</summary>
        Menu_TipKeys,

        /// <summary>Identifier in the packaged configuration.</summary>
        Calibration_Aligned,

        /// <summary>Identifier in the packaged configuration.</summary>
        Calibration_Scanning,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_SelectHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Help,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_Quit,

        /// <summary>Identifier in the packaged configuration.</summary>
        Menu_QuitConfirm,

        /// <summary>Identifier in the packaged configuration.</summary>
        Prepare_Title,

        /// <summary>Identifier in the packaged configuration.</summary>
        Prepare_Ready,

        /// <summary>Identifier in the packaged configuration.</summary>
        Prepare_Realign,

        /// <summary>Identifier in the packaged configuration.</summary>
        Objective_Explore,

        /// <summary>Identifier in the packaged configuration.</summary>
        Objective_Survive,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Objective,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Time,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_NoHint,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Left,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Right,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_Gestures,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_Title,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_Relocalized,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_CalibrationLost,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_StayInside,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_Elapsed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_Restart,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_RestartConfirm,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_MainMenu,

        /// <summary>Identifier in the packaged configuration.</summary>
        Pause_LeaveConfirm,

        /// <summary>Identifier in the packaged configuration.</summary>
        Help_PauseGesture,

        /// <summary>Identifier in the packaged configuration.</summary>
        Help_Select,

        /// <summary>Identifier in the packaged configuration.</summary>
        Help_Controls,

        /// <summary>Identifier in the packaged configuration.</summary>
        Confirm_Accept,

        /// <summary>Identifier in the packaged configuration.</summary>
        Confirm_Cancel,

        /// <summary>Identifier in the packaged configuration.</summary>
        Result_Win,

        /// <summary>Identifier in the packaged configuration.</summary>
        Result_Lose,

        /// <summary>Identifier in the packaged configuration.</summary>
        Result_Hints,

        /// <summary>Identifier in the packaged configuration.</summary>
        Result_Puzzles,

        /// <summary>Identifier in the packaged configuration.</summary>
        Hud_TimeFormat,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_Name,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_Name,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_Name,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_Name,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Peaceful_Description,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Easy_Description,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Normal_Description,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hard_Description,

        /// <summary>Identifier in the packaged configuration.</summary>
        Difficulty_Hardcore_Description,

        /// <summary>Identifier in the packaged configuration.</summary>
        Book_TapSound,

        /// <summary>Identifier in the packaged configuration.</summary>
        PauseZone_Behind,

        /// <summary>Identifier in the packaged configuration.</summary>
        PauseZone_Right,

        /// <summary>Identifier in the packaged configuration.</summary>
        PauseZone_Left,

        /// <summary>Identifier in the packaged configuration.</summary>
        PauseZone_Ahead,

        /// <summary>Identifier in the packaged configuration.</summary>
        PauseZone_ReturnMessage,

        /// <summary>Identifier in the packaged configuration.</summary>
        Book_RenderUnavailable,

        /// <summary>Identifier in the packaged configuration.</summary>
        Book_CaptureFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Book_FacesCaptured,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_NoWalkableSpace,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_Spawned,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_PlayerHit,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_CaughtPlayer,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_StateChanged,

        /// <summary>Identifier in the packaged configuration.</summary>
        Monster_NavigationBuilt,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_DatabasePathRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_SchemaResourcesMissing,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_PlayerNameRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_PlayerIdRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_PlayerIdAndNameRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_InvalidLeaderboardRequest,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_CatalogVersionRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_ActiveCatalogNotFound,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_SessionIdRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_FinishedSessionRequired,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_MeasurementsMismatch,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_UnsupportedSchema,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_PlayerNotFound,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_CatalogVersionNotFound,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_SessionNotFound,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_InvalidArgument,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_Busy,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_Rejected,

        /// <summary>Identifier in the packaged configuration.</summary>
        Database_OperationFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Foveation,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Visibility,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Fps,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Alignment_Aligned,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Furniture_Fitted,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_ParametricFurniture_ReliefStats,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Snapshot_ScanExported,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Snapshot_ScanExportFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Snapshot_RenderExportFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_VaultUnavailable,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_WallSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_SurfaceSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Appearance_OpeningSummary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Atmosphere_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Restored,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_Enabled,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Locomotion_FloorCount,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Snapshot_MeshUnreadable,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Snapshot_RenderExported,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Vault_Summary,

        /// <summary>Identifier in the packaged configuration.</summary>
        Room_Masonry_ReliefTriangles,

        /// <summary>
        /// Displayed while the saved configuration is loading.
        /// </summary>
        Configuration_Loading,

        /// <summary>Localized catalog label.</summary>
        Catalog_ContentVersions_Documentation001,

        /// <summary>Localized catalog label.</summary>
        Catalog_Difficulties_Peaceful,

        /// <summary>Localized catalog label.</summary>
        Catalog_Difficulties_Easy,

        /// <summary>Localized catalog label.</summary>
        Catalog_Difficulties_Normal,

        /// <summary>Localized catalog label.</summary>
        Catalog_Difficulties_Hard,

        /// <summary>Localized catalog label.</summary>
        Catalog_Difficulties_Hardcore,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_PortableTorch,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Candle,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Stone,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Bottle,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_EmptyVial,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_SmallVial,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_SmallBottles,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_VialStopper,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_ColoredPotion,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Potion4,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Cauldron,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_DistillationDevice,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Scale,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_MortarAndPestle,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_IngredientJar,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Chalice,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Mug,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Crystal,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_MushroomCluster,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_IngredientPouch,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_BookGroup,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Book,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_BookStack,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Spellbook,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Scroll,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_OpenManuscript,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_UnrolledScroll,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_PegRack,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_LargePouch,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Chain,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Hatch,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_CluePlate,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_GraduatedDisc,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_ClueFragment,

        /// <summary>Localized catalog label.</summary>
        Catalog_Items_Keypad,

        /// <summary>Localized catalog label.</summary>
        Catalog_Puzzles_ChainPull,

        /// <summary>Localized catalog label.</summary>
        Catalog_Puzzles_PlateObservation,

        /// <summary>Localized catalog label.</summary>
        Catalog_Puzzles_DiscAlignment,

        /// <summary>Localized catalog label.</summary>
        Catalog_Puzzles_FragmentAssembly,

        /// <summary>Localized catalog label.</summary>
        Catalog_Puzzles_KeypadUnlock,

        /// <summary>Localized catalog label.</summary>
        Catalog_Puzzles_IngredientMixing,

        /// <summary>Localized catalog label.</summary>
        Catalog_Monsters_Monster,

        /// <summary>
        /// Startup configuration failure shown in the preparation menu.
        /// </summary>
        Configuration_Failed,

        /// <summary>
        /// Localized message for an invalid configuration document.
        /// </summary>
        Database_ConfigurationInvalid,

        /// <summary>Animation gallery title.</summary>
        Gallery_Title,

        /// <summary>Animation gallery hands.</summary>
        Gallery_Hands,

        /// <summary>Animation gallery keyboard.</summary>
        Gallery_Keyboard,

        /// <summary>Animation gallery invalid.</summary>
        Gallery_Invalid,

        /// <summary>Animation gallery idle.</summary>
        Gallery_Idle,

        /// <summary>Animation gallery idleExhausted.</summary>
        Gallery_IdleExhausted,

        /// <summary>Animation gallery alert.</summary>
        Gallery_Alert,

        /// <summary>Animation gallery lookAround.</summary>
        Gallery_LookAround,

        /// <summary>Animation gallery lookDown.</summary>
        Gallery_LookDown,

        /// <summary>Animation gallery targetLost.</summary>
        Gallery_TargetLost,

        /// <summary>Animation gallery walkStart.</summary>
        Gallery_WalkStart,

        /// <summary>Animation gallery limpWalk.</summary>
        Gallery_LimpWalk,

        /// <summary>Animation gallery walkStop.</summary>
        Gallery_WalkStop,

        /// <summary>Animation gallery turnLeft.</summary>
        Gallery_TurnLeft,

        /// <summary>Animation gallery turnRight.</summary>
        Gallery_TurnRight,

        /// <summary>Animation gallery doorDuck.</summary>
        Gallery_DoorDuck,

        /// <summary>Animation gallery doorWalk.</summary>
        Gallery_DoorWalk,

        /// <summary>Animation gallery doorStand.</summary>
        Gallery_DoorStand,

        /// <summary>Animation gallery attackBackhand.</summary>
        Gallery_AttackBackhand,

        /// <summary>Animation gallery attackDown.</summary>
        Gallery_AttackDown,

        /// <summary>Animation gallery attackUp.</summary>
        Gallery_AttackUp,

        /// <summary>Animation gallery attackFinal.</summary>
        Gallery_AttackFinal,

        /// <summary>Animation gallery hitReaction.</summary>
        Gallery_HitReaction,

        /// <summary>Animation gallery hitToStunned.</summary>
        Gallery_HitToStunned,

        /// <summary>Animation gallery stunned.</summary>
        Gallery_Stunned,

        /// <summary>Animation gallery stunRecovery.</summary>
        Gallery_StunRecovery,

        /// <summary>Animation gallery lookUnderTable.</summary>
        Gallery_LookUnderTable,

        /// <summary>Animation gallery barrelOpen.</summary>
        Gallery_BarrelOpen,

        /// <summary>Animation gallery barrelClose.</summary>
        Gallery_BarrelClose,

        /// <summary>Animation gallery barrelDrop.</summary>
        Gallery_BarrelDrop,

        /// <summary>Animation gallery chestOpen.</summary>
        Gallery_ChestOpen,

        /// <summary>Animation gallery lockerOpen.</summary>
        Gallery_LockerOpen,

        /// <summary>Animation gallery lockerClose.</summary>
        Gallery_LockerClose,

        /// <summary>Animation gallery curtainOpenLeft.</summary>
        Gallery_CurtainOpenLeft,

        /// <summary>Animation gallery curtainOpenRight.</summary>
        Gallery_CurtainOpenRight,

        /// <summary>Logged after saving a local result.</summary>
        Result_LocalSaved,

        /// <summary>Logged when a local result cannot be saved.</summary>
        Result_LocalSaveFailed,

        /// <summary>Identifier in the packaged configuration.</summary>
        Desktop_Controls,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Cabinet,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CabinetHelp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_BookClue,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Alchemy,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Dose,

        /// <summary>Red alchemy ingredient.</summary>
        Escape_Carmine,

        /// <summary>Golden alchemy ingredient.</summary>
        Escape_Amber,

        /// <summary>Green alchemy ingredient.</summary>
        Escape_Emerald,

        /// <summary>Blue alchemy ingredient.</summary>
        Escape_Cobalt,

        /// <summary>Purple alchemy ingredient.</summary>
        Escape_Violet,

        /// <summary>The printed amount for a whole ingredient bottle.</summary>
        Escape_FullVial,

        /// <summary>
        /// Heading written over the three ingredient drawings.
        /// </summary>
        Escape_RecipeHeading,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Potion,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Chain,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_ChainHelp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Crystals,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_CrystalsHelp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Shadows,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_ShadowsHelp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Maze,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_MazeHelp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Page,

        /// <summary>Number of the current grimoire folio.</summary>
        Escape_Folio,

        /// <summary>Heading for the method written on the right leaf.</summary>
        Escape_Method,

        /// <summary>Label for putting away the grimoire.</summary>
        Escape_CloseFolio,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Previous,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Next,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_JournalHelp,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_Objective,

        /// <summary>Identifier in the packaged configuration.</summary>
        Escape_OpenExit,

        /// <summary>Mark on book 1.</summary>
        BookColors_One,

        /// <summary>Mark on book 2.</summary>
        BookColors_Two,

        /// <summary>Mark on book 3.</summary>
        BookColors_Three,

        /// <summary>Mark on book 4.</summary>
        BookColors_Four,

        /// <summary>Mark on book 5.</summary>
        BookColors_Five,

        /// <summary>Mark on book 6.</summary>
        BookColors_Six,

        /// <summary>Development workspace message.</summary>
        Workspace_AdbMissing,

        /// <summary>Development workspace message.</summary>
        Workspace_AdbTimeout,

        /// <summary>Development workspace message.</summary>
        Workspace_QuestMissing,

        /// <summary>Development workspace message.</summary>
        Workspace_MultipleQuests,

        /// <summary>Development workspace message.</summary>
        Workspace_QuestStarted,

        /// <summary>Shows that the Quest launch is in progress.</summary>
        Workspace_QuestStarting,

        /// <summary>Another Quest operation already owns the device.</summary>
        Workspace_QuestBusy,

        /// <summary>Play mode must finish before launching on device.</summary>
        Workspace_QuestStopPlay,

        /// <summary>Directs the user to the detailed delivery error.</summary>
        Workspace_QuestSeeConsole,

        /// <summary>Confirms the workshop scene loaded on the device.</summary>
        Workspace_WorkshopSceneLoaded,

        /// <summary>
        /// Label for the opening grimoire page in the editor.
        /// </summary>
        Workspace_GrimoireHome,

        /// <summary>
        /// Label for the results grimoire page in the editor.
        /// </summary>
        Workspace_GrimoireResult,

        /// <summary>Label of the editor page selector.</summary>
        Workspace_GrimoirePage,

        /// <summary>Label of the editor difficulty selector.</summary>
        Workspace_GrimoireDifficulty,

        /// <summary>Button that opens the chosen preview.</summary>
        Workspace_GrimoirePreview,

        /// <summary>Development workspace message.</summary>
        Workspace_QuestDeliveryFailed,

        /// <summary>Development workspace message.</summary>
        Workspace_ScanImported,

        /// <summary>Development workspace message.</summary>
        Workspace_PracticeStatus,

        /// <summary>Development workspace message.</summary>
        Workspace_PracticeReset,

        /// <summary>No build is available for headset delivery.</summary>
        Workspace_NoQuestApk,

        /// <summary>Legend for the simulated monster's path.</summary>
        Workspace_ObservationRoute,

        /// <summary>Legend for the simulated monster's vision.</summary>
        Workspace_ObservationVision,

        /// <summary>
        /// Legend for sounds accepted by the simulated monster.
        /// </summary>
        Workspace_ObservationHearing,

        /// <summary>Catalog name, navigation and current entry.</summary>
        Workspace_AssetPage,

        /// <summary>
        /// Hand navigation instructions for the Quest gallery.
        /// </summary>
        Workspace_AssetHands,

        /// <summary>Keyboard navigation instructions for the gallery.</summary>
        Workspace_AssetDesktop,

        /// <summary>
        /// Requested and actual dimensions of a fitted model.
        /// </summary>
        Workspace_AssetFit,

        /// <summary>
        /// Dimensions of the model displayed at its authored scale.
        /// </summary>
        Workspace_AssetSize,

        /// <summary>Display name of a laboratory vial.</summary>
        Workspace_AssetVial,

        /// <summary>Display name of the cast-iron cauldron.</summary>
        Workspace_AssetCauldron,

        /// <summary>Display name of the puzzle key.</summary>
        Workspace_AssetKey,

        /// <summary>Display name of a marked grimoire volume.</summary>
        Workspace_AssetBook,

        /// <summary>Display name of the portable counterweight.</summary>
        Workspace_AssetWeight,

        /// <summary>Explains the simulated start in the menu preview.</summary>
        Workspace_MenusStart,

        /// <summary>Describes resume in the menu preview.</summary>
        Workspace_MenusResume,

        /// <summary>Labels the example result in the menu preview.</summary>
        Workspace_MenusSampleResult,

        /// <summary>Head-relative position reported by a puzzle workshop.</summary>
        Workspace_PracticePlacementObserved,

        /// <summary>Localized match counts beside the color swatches.</summary>
        Escape_BookCounts,

        /// <summary>Localized book color.</summary>
        BookColors_Seven,

        /// <summary>Localized book color.</summary>
        BookColors_Eight,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Title,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Instruction,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Open,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Refresh,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Waiting,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Room,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Active,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_NoFile,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_NotReady,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Download,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Create,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Snapshot,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_CombineHelp,

        /// <summary>Text for the Quest room capture workflow.</summary>
        Workspace_RoomCapture_Started,

        /// <summary>Warning shown after entering through the shell.</summary>
        Hiding_LeaveBarrel,

        /// <summary>Warning shown after leaving through the shell.</summary>
        Hiding_ClimbOut,

        /// <summary>Loss reason after an invalid passage expires.</summary>
        Hiding_Expired,

        /// <summary>Waiting for a localized physical room in a workshop.</summary>
        Hiding_RoomWaiting,

        /// <summary>Explains the access required for room-based placement.</summary>
        Hiding_RoomPermission,

        /// <summary>The selected hiding fixture has no clear footprint.</summary>
        Hiding_RoomNoSpace,

        /// <summary>Confirms the placement in the scanned room.</summary>
        Hiding_RoomPlaced,

        /// <summary>Confirms the test monster's route to the curtain.</summary>
        Hiding_WorkshopInspection,

        /// <summary>Confirms that the monster's animation moved the cloth.</summary>
        Hiding_WorkshopClothMoved,

        /// <summary>Confirms the curtain reached the closed rail stop.</summary>
        Hiding_WorkshopClothClosed,

        /// <summary>Warns the player to return to the floor marker.</summary>
        Hiding_ReturnZone,

        /// <summary>No free crossing route was found in the scan.</summary>
        Hiding_CrossingNoSpace,
    }
}
