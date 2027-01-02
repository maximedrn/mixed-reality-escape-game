namespace Project.Core.Configuration
{
    using System.Collections.Generic;

    /// <summary>
    /// Expected number of arguments for formatted localized messages.
    /// </summary>
    public static class TextTemplateConstants
    {
        private static readonly Dictionary<TextId, int> _argumentCounts = new()
        {
            { TextId.Hiding_LeaveBarrel, 1 },
            { TextId.Hiding_ClimbOut, 1 },
            { TextId.Hiding_ReturnZone, 1 },
            { TextId.Editor_RoomBudget_StreamingSummary, 2 },
            { TextId.Editor_RoomBudget_LodSummary, 5 },
            { TextId.Editor_RoomBudget_BoundsChanged, 1 },
            { TextId.Editor_RoomBudget_MaterialLost, 2 },
            { TextId.Editor_SurfaceRepair_Summary, 6 },
            { TextId.Editor_Furniture_TextureMissing, 1 },
            { TextId.Editor_Furniture_TextureDecodeFailed, 1 },
            { TextId.Editor_Furniture_ModelMissing, 1 },
            { TextId.Editor_Furniture_TemplateSummary, 4 },
            { TextId.Editor_Furniture_BoundsMismatch, 3 },
            { TextId.Editor_Grimoire_LecternPlaced, 2 },
            { TextId.Editor_Monster_AudioMissing, 1 },
            { TextId.Editor_Monster_ClipsMissing, 2 },
            { TextId.Editor_Monster_RenderBounds, 3 },
            { TextId.Editor_Monster_AssetSummary, 7 },
            { TextId.Editor_Monster_NavigationPassed, 4 },
            { TextId.Editor_RoomBuild_Failed, 1 },
            { TextId.Editor_RoomImport_Summary, 4 },
            { TextId.Editor_RoomImport_MaterialMissing, 1 },
            { TextId.Editor_Scan_Generated, 1 },
            { TextId.Editor_Scan_Metrics, 3 },
            { TextId.Editor_Scan_LowConfidence, 1 },
            { TextId.Editor_Scan_Summary, 3 },
            { TextId.Editor_Scan_Ignored, 1 },
            { TextId.Editor_ScanRead_FurnitureDimensions, 1 },
            { TextId.Editor_ScanBuild_FitFailed, 2 },
            { TextId.Editor_ScanBuild_Summary, 5 },
            { TextId.Editor_ScanBuild_Progress, 3 },
            { TextId.Editor_ScanBuild_OverlapsRemoved, 1 },
            { TextId.Hud_TimeFormat, 2 },
            { TextId.Hud_Objective, 1 },
            { TextId.Hud_Gestures, 2 },
            { TextId.PauseZone_Placed, 2 },
            { TextId.Workspace_WorkshopSceneLoaded, 2 },
            { TextId.Workspace_PracticePlacementObserved, 3 },
            { TextId.Result_Puzzles, 2 },
            { TextId.Result_Hints, 1 },
            { TextId.Hud_Threat, 1 },
            { TextId.Hud_Health, 1 },
            { TextId.Hud_Lives, 1 },
            { TextId.PauseZone_ReturnMessage, 2 },
            { TextId.Book_FacesCaptured, 1 },
            { TextId.Book_CaptureFailed, 1 },
            { TextId.Monster_PlayerHit, 1 },
            { TextId.Monster_Spawned, 3 },
            { TextId.Monster_StateChanged, 1 },
            { TextId.Monster_NavigationBuilt, 2 },
            { TextId.Database_CatalogVersionNotFound, 1 },
            { TextId.Database_PlayerNotFound, 1 },
            { TextId.Database_SessionNotFound, 1 },
            { TextId.Database_UnsupportedSchema, 1 },
            { TextId.Room_Alignment_Aligned, 2 },
            { TextId.Room_Alignment_Foveation, 2 },
            { TextId.Room_Alignment_Fps, 2 },
            { TextId.Room_Alignment_Visibility, 2 },
            { TextId.Room_Furniture_Fitted, 6 },
            { TextId.Room_ParametricFurniture_ReliefStats, 4 },
            { TextId.Room_Masonry_Summary, 2 },
            { TextId.Room_Appearance_WallSummary, 1 },
            { TextId.Room_Appearance_VaultUnavailable, 1 },
            { TextId.Room_Appearance_OpeningSummary, 3 },
            { TextId.Room_Appearance_SurfaceSummary, 2 },
            { TextId.Room_Snapshot_ScanExported, 1 },
            { TextId.Room_Snapshot_ScanExportFailed, 1 },
            { TextId.Room_Snapshot_RenderExportFailed, 1 },
            { TextId.Room_Atmosphere_Summary, 2 },
            { TextId.Room_Locomotion_FloorCount, 1 },
            { TextId.Room_Snapshot_RenderExported, 3 },
            { TextId.Room_Snapshot_MeshUnreadable, 1 },
            { TextId.Room_Masonry_ReliefTriangles, 2 },
            { TextId.Room_Vault_Summary, 4 },
            { TextId.Gallery_Title, 3 },
        };

        /// <summary>
        /// Gets the number of arguments provided by the original C# caller, or
        /// minus one for plain text.
        /// </summary>
        /// <param name="id">The stable message identifier.</param>
        /// <returns>The formatting arity.</returns>
        public static int ArgumentCount(TextId id) =>
            _argumentCounts.TryGetValue(id, out int count) ? count : -1;
    }
}
