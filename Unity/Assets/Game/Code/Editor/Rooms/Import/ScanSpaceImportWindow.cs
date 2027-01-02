namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Spatial.Constants;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using static Project.Editor.Constants.ScanSpaceImportWindowConstants;

    /// <summary>Manages scan space import window data and behavior.</summary>
    public sealed class ScanSpaceImportWindow : EditorWindow
    {
        private static readonly Color _questColor = new(
            QuestColorQuestColor,
            QuestColorQuestColor2,
            QuestColorQuestColor3
        );

        private static readonly Color _scanSpaceColor = new(
            ScanSpaceColorScanSpaceColor,
            ScanSpaceColorScanSpaceColor2,
            QuestColorQuestColor
        );

        [SerializeField]
        private SceneAsset _sourceScene;

        [SerializeField]
        private string _snapshotPath;

        [SerializeField]
        private string _importedSnapshot;

        [SerializeField]
        private string _scanSpacePath;

        [SerializeField]
        private bool _keepUnmatched = true;
        private ScanSpaceRoom.Plan _source;
        private ScanSpaceRoom.Plan _quest;
        private ScanSpaceAlignment _solver;
        private ScanSpaceAlignment.Fit[] _candidates;
        private ScanSpaceAlignment.Fit _fit;
        private int _selectedCandidate;
        private bool _acceptLowCoverage;
        private string _error;
        private Vector2 _scroll;

        /// <summary>Opens the two-file room creation wizard.</summary>
        [MenuItem(WorkspaceMenuPaths.CreateGameRoom)]
        public static void Open()
        {
            string snapshot = EditorPrefs.GetString(
                QuestRoomCaptureConnection.LastExport,
                string.Empty
            );
            if (!File.Exists(snapshot))
            {
                snapshot =
                    RoomContentPaths.LatestSnapshot()
                    ?? Path.Combine(
                        QuestRoomCaptureConnection.LocalFolder,
                        RoomSnapshotFileConstants.FileName
                    );
            }

            OpenForCapture(File.Exists(snapshot) ? snapshot : string.Empty);
        }

        /// <summary>Opens the wizard with an exported Quest snapshot.</summary>
        internal static void OpenForCapture(string snapshot)
        {
            ScanSpaceImportWindow window = GetWindow<ScanSpaceImportWindow>(
                GameConfiguration.Text(TextId.Workspace_RoomCapture_Create)
            );
            window.minSize = new Vector2(OpenMinSize, OpenMinSize2);
            if (string.IsNullOrEmpty(window._scanSpacePath))
            {
                window._scanSpacePath = LatestScanImport();
            }

            if (window._snapshotPath != snapshot)
            {
                window._snapshotPath = snapshot;
                window.ResetAlignment();
            }

            window.Show();
        }

        /// <summary>
        /// Restores the last registered export across editor launches.
        /// </summary>
        /// <returns>Path to the last validated export.</returns>
        private static string LatestScanImport()
        {
            string selected = SessionState.GetString(
                WorkspaceDevelopmentSettings.ScanInput,
                string.Empty
            );
            if (File.Exists(selected))
            {
                return selected;
            }

            string folder = Directory.Exists(RoomContentPaths.ScanSpace)
                ? RoomContentPaths.ScanSpace
                : WorkspaceDevelopmentSettings.ScanImports;
            if (!Directory.Exists(folder))
            {
                return string.Empty;
            }

            return Directory
                .EnumerateFiles(
                    folder,
                    ScanSpaceSceneBuilderConstants.ScanSpace + ".*",
                    SearchOption.AllDirectories
                )
                .Where(path =>
                    Path.GetExtension(path) is ".json" or ".scanspace"
                )
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }

        /// <summary>
        /// Determines whether the value is original fixed room.
        /// </summary>
        /// <param name="scenePath">The scene path.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool IsOriginalFixedRoom(string scenePath) =>
            !string.IsNullOrEmpty(scenePath)
            && !scenePath.Contains(ScanSpace)
            && !RoomContentPaths.IsGameScene(scenePath)
            && File.Exists(RoomContentPaths.MrukFile(scenePath));

        /// <summary>Draws legend.</summary>
        /// <param name="color">The color.</param>
        /// <param name="label">The label.</param>
        private static void DrawLegend(Color color, string label)
        {
            EditorGUI.DrawRect(
                GUILayoutUtility.GetRect(
                    DrawLegendGetRectArgument1,
                    DrawLegendGetRectArgument1,
                    GUILayout.Width(DrawLegendGetRectArgument1)
                ),
                color
            );
            GUILayout.Label(label, EditorStyles.miniLabel);
        }

        /// <summary>
        /// Draws the wall outlines in projected plan coordinates.
        /// </summary>
        /// <param name="walls">The walls.</param>
        /// <param name="color">The color.</param>
        /// <param name="align">The align.</param>
        /// <param name="apply">The apply.</param>
        /// <param name="screen">The screen.</param>
        private static void DrawWalls(
            List<ScanSpaceRoom.Wall> walls,
            Color color,
            bool align,
            Func<Vector2, Vector2> apply,
            Func<Vector2, Vector3> screen
        )
        {
            Handles.color = color;
            foreach (ScanSpaceRoom.Wall wall in walls)
            {
                Handles.DrawAAPolyLine(
                    DrawPlanDrawAAPolyLineArgument1,
                    screen(align ? apply(wall.Start) : wall.Start),
                    screen(align ? apply(wall.End) : wall.End)
                );
            }
        }

        /// <summary>Draws each projected furniture footprint.</summary>
        /// <param name="furniture">The furniture.</param>
        /// <param name="color">The color.</param>
        /// <param name="align">The align.</param>
        /// <param name="apply">The apply.</param>
        /// <param name="screen">The screen.</param>
        private static void DrawFurniture(
            List<ScanSpaceRoom.Furniture> furniture,
            Color color,
            bool align,
            Func<Vector2, Vector2> apply,
            Func<Vector2, Vector3> screen
        )
        {
            Handles.color = new Color(color.r, color.g, color.b, DrawPlanColor);
            foreach (ScanSpaceRoom.Furniture item in furniture)
            {
                Vector3[] corners = new Vector3[DrawPlanCorners];
                for (int i = 0; i < DrawPlanValue; i++)
                {
                    float cornerZ =
                        (i < DrawPlanCorner2 ? -1f : 1f)
                        * item.Size.z
                        * DrawPlanCenter;
                    Vector3 corner =
                        item.Center
                        + (
                            item.Rotation
                            * new Vector3(
                                (i == 0 || i == DrawPlanCorner ? -1f : 1f)
                                    * item.Size.x
                                    * DrawPlanCenter,
                                0f,
                                cornerZ
                            )
                        );
                    Vector2 point = new(corner.x, corner.z);
                    corners[i] = screen(align ? apply(point) : point);
                }

                corners[DrawPlanValue] = corners[0];
                Handles.DrawAAPolyLine(
                    DrawPlanDrawAAPolyLineArgument12,
                    corners
                );
            }
        }

        /// <summary>
        /// Registers the component with its runtime dependencies.
        /// </summary>
        /// <summary>Draws the Editor window and handles its input.</summary>
        private void OnGUI()
        {
            this._scroll = EditorGUILayout.BeginScrollView(this._scroll);
            EditorGUILayout.LabelField(
                GameConfiguration.Text(TextId.Workspace_RoomCapture_Create),
                EditorStyles.boldLabel
            );
            EditorGUILayout.HelpBox(
                GameConfiguration.Text(
                    TextId.Workspace_RoomCapture_CombineHelp
                ),
                MessageType.Info
            );
            EditorGUI.BeginChangeCheck();
            this.DrawSnapshotInput();
            using (new EditorGUILayout.HorizontalScope())
            {
                this._scanSpacePath = EditorGUILayout.TextField(
                    GameConfiguration.Text(TextId.Editor_Scan_Export),
                    this._scanSpacePath
                );
                if (
                    GUILayout.Button(
                        GameConfiguration.Text(TextId.Editor_Scan_Browse),
                        GUILayout.Width(OnGUIWidthArgument1)
                    )
                )
                {
                    string path = EditorUtility.OpenFilePanelWithFilters(
                        GameConfiguration.Text(TextId.Editor_Scan_ExportFile),
                        RoomContentPaths.ScanSpace,
                        new[] { ScanSpace2, JsonScanspace }
                    );
                    if (!string.IsNullOrEmpty(path))
                    {
                        this._scanSpacePath = path;
                        GUI.changed = true;
                    }
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                this.ResetAlignment();
            }

            using (
                new EditorGUI.DisabledScope(
                    !File.Exists(this._snapshotPath)
                        || !File.Exists(this._scanSpacePath)
                )
            )
            {
                if (
                    GUILayout.Button(
                        GameConfiguration.Text(TextId.Editor_Scan_Analyze),
                        GUILayout.Height(OnGUIHeightArgument1)
                    )
                )
                {
                    EditorApplication.delayCall += this.Analyze;
                }
            }

            if (!string.IsNullOrEmpty(this._error))
            {
                EditorGUILayout.HelpBox(this._error, MessageType.Error);
            }

            this.DrawAlignmentControls();

            EditorGUILayout.EndScrollView();
        }

        private void DrawSnapshotInput()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                this._snapshotPath = EditorGUILayout.TextField(
                    GameConfiguration.Text(
                        TextId.Workspace_RoomCapture_Snapshot
                    ),
                    this._snapshotPath
                );
                if (
                    GUILayout.Button(
                        GameConfiguration.Text(TextId.Editor_Scan_Browse),
                        GUILayout.Width(OnGUIWidthArgument1)
                    )
                )
                {
                    string path = EditorUtility.OpenFilePanel(
                        GameConfiguration.Text(
                            TextId.Workspace_RoomCapture_Snapshot
                        ),
                        RoomContentPaths.Mruk,
                        RoomSnapshotImporterConstants.Gz
                    );
                    if (!string.IsNullOrEmpty(path))
                    {
                        this._snapshotPath = path;
                        GUI.changed = true;
                    }
                }
            }
        }

        /// <summary>Resets alignment.</summary>
        private void ResetAlignment()
        {
            this._source = null;
            this._quest = null;
            this._solver = null;
            this._candidates = null;
            this._acceptLowCoverage = false;
            this._error = null;
        }

        /// <summary>Computes analyze.</summary>
        private void Analyze()
        {
            this.ResetAlignment();
            try
            {
                this._source = ScanSpaceRoom.Read(this._scanSpacePath);
                string scene = AssetDatabase.GetAssetPath(this._sourceScene);
                if (
                    this._importedSnapshot != this._snapshotPath
                    || !IsOriginalFixedRoom(scene)
                )
                {
                    if (
                        !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()
                    )
                    {
                        return;
                    }

                    scene = RoomSnapshotImporter.Import(this._snapshotPath);
                    this._sourceScene =
                        AssetDatabase.LoadAssetAtPath<SceneAsset>(scene);
                    this._importedSnapshot = this._snapshotPath;
                }

                if (!IsOriginalFixedRoom(scene))
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_Scan_OriginalSceneRequired
                        )
                    );
                }

                this._quest = ScanSpaceRoom.ReadQuest(
                    RoomContentPaths.MrukFile(scene)
                );
                this._solver = new ScanSpaceAlignment(
                    this._source,
                    this._quest
                );
                this._candidates = this._solver.FindCandidates();
                if (this._candidates.Length == 0)
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_Scan_AlignmentFailed
                        )
                    );
                }

                this._selectedCandidate = 0;
                this._fit = this._candidates[0];
            }
            catch (Exception exception)
                when (exception is IOException
                    || exception is UnauthorizedAccessException
                    || exception is UnityException
                    || exception is ArgumentException
                    || exception is InvalidOperationException
                    || exception is FormatException
                    || exception is Newtonsoft.Json.JsonException
                )
            {
                this.ResetAlignment();
                this._error = exception.Message;
                Debug.LogException(exception);
            }
        }

        /// <summary>Generates.</summary>
        private void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            try
            {
                string path = ScanSpaceSceneBuilder.Generate(
                    AssetDatabase.GetAssetPath(this._sourceScene),
                    this._scanSpacePath,
                    this._source,
                    this._quest,
                    this._fit,
                    this._keepUnmatched
                );
                SalonEscapeInstaller.Prepare(path);
                Debug.Log(
                    GameConfiguration.Format(TextId.Editor_Scan_Generated, path)
                );
            }
            catch (Exception exception)
                when (exception is IOException
                    || exception is UnauthorizedAccessException
                    || exception is UnityException
                    || exception is ArgumentException
                    || exception is InvalidOperationException
                    || exception is FormatException
                    || exception is Newtonsoft.Json.JsonException
                )
            {
                this._error = exception.Message;
                Debug.LogException(exception);
            }
        }

        /// <summary>Draws plan.</summary>
        /// <param name="rect">The rect.</param>
        private void DrawPlan(Rect rect)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            EditorGUI.DrawRect(
                rect,
                new Color(
                    DrawPlanDrawRectArgument1,
                    DrawPlanDrawRectArgument2,
                    DrawPlanDrawRectArgument3
                )
            );
            List<Vector2> points = new List<Vector2>();
            foreach (ScanSpaceRoom.Wall wall in this._quest.Walls)
            {
                points.Add(wall.Start);
                points.Add(wall.End);
            }

            foreach (ScanSpaceRoom.Wall wall in this._source.Walls)
            {
                points.Add(Apply(wall.Start));
                points.Add(Apply(wall.End));
            }

            Vector2 min = new(
                points.Min(point => point.x),
                points.Min(point => point.y)
            );
            Vector2 max = new(
                points.Max(point => point.x),
                points.Max(point => point.y)
            );
            Vector2 size = max - min;
            float scaleInput =
                (rect.height - OnGUIHeightArgument12)
                / Mathf.Max(size.y, DrawPlanScale);
            float scale = Mathf.Min(
                (rect.width - OnGUIHeightArgument12)
                    / Mathf.Max(size.x, DrawPlanScale),
                scaleInput
            );
            Vector2 center = (min + max) * DrawPlanCenter;
            Handles.BeginGUI();
            try
            {
                DrawWalls(this._quest.Walls, _questColor, false, Apply, Screen);
                DrawWalls(
                    this._source.Walls,
                    _scanSpaceColor,
                    true,
                    Apply,
                    Screen
                );
                DrawFurniture(
                    this._quest.Furniture,
                    _questColor,
                    false,
                    Apply,
                    Screen
                );
                DrawFurniture(
                    this._source.Furniture,
                    _scanSpaceColor,
                    true,
                    Apply,
                    Screen
                );
            }
            finally
            {
                Handles.EndGUI();
            }

            Vector2 Apply(Vector2 point)
            {
                Vector3 aligned = this._fit.Pose.Apply(
                    new Vector3(point.x, 0f, point.y)
                );
                return new Vector2(aligned.x, aligned.z);
            }

            Vector3 Screen(Vector2 point) =>
                new(
                    rect.center.x + ((point.x - center.x) * scale),
                    rect.center.y - ((point.y - center.y) * scale),
                    0f
                );
        }

        /// <summary>
        /// Displays the candidate alignment and manual correction controls.
        /// </summary>
        private void DrawAlignmentControls()
        {
            if (this._solver != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(
                    GameConfiguration.Format(
                        TextId.Editor_Scan_Summary,
                        this._source.Walls.Count,
                        this._source.Furniture.Count,
                        this._quest.Walls.Count
                    )
                );
                if (this._source.OtherObjects > 0)
                {
                    EditorGUILayout.LabelField(
                        GameConfiguration.Format(
                            TextId.Editor_Scan_Ignored,
                            this._source.OtherObjects
                        ),
                        EditorStyles.miniLabel
                    );
                }

                int uncertain = this._source.Furniture.Count(item =>
                    item.Confidence == Low
                );
                if (uncertain > 0)
                {
                    EditorGUILayout.HelpBox(
                        GameConfiguration.Format(
                            TextId.Editor_Scan_LowConfidence,
                            uncertain
                        ),
                        MessageType.Info
                    );
                }

                string[] options = this
                    ._candidates.Select(
                        (candidate, i) =>
                            string.Format(
                                OnGUIFormat,
                                i + 1,
                                candidate.Coverage,
                                candidate.Cost * UnitConstants.Percent
                            )
                    )
                    .ToArray();
                int next = EditorGUILayout.Popup(
                    GameConfiguration.Text(TextId.Editor_Scan_Alignment),
                    this._selectedCandidate,
                    options
                );
                if (next != this._selectedCandidate)
                {
                    this._selectedCandidate = next;
                    this._fit = this._candidates[next];
                    this._acceptLowCoverage = false;
                }

                if (
                    this._candidates.Length > 1
                    && this._candidates[1].Cost - this._candidates[0].Cost
                        < OnGUIValue
                )
                {
                    EditorGUILayout.HelpBox(
                        GameConfiguration.Text(TextId.Editor_Scan_Orientation),
                        MessageType.Warning
                    );
                }

                ScanSpaceAlignment.Pose pose = this.DrawManualPose();

                this.DrawFitAndGenerate(pose);
            }
        }

        /// <summary>
        /// Displays manual yaw and translation controls and evaluates edited
        /// values.
        /// </summary>
        /// <returns>The pose entered by the operator.</returns>
        private ScanSpaceAlignment.Pose DrawManualPose()
        {
            ScanSpaceAlignment.Pose pose = this._fit.Pose;
            EditorGUI.BeginChangeCheck();
            pose.Yaw = EditorGUILayout.FloatField(
                GameConfiguration.Text(TextId.Editor_Scan_Rotation),
                pose.Yaw
            );
            pose.Offset = EditorGUILayout.Vector3Field(
                GameConfiguration.Text(TextId.Editor_Scan_Translation),
                pose.Offset
            );
            if (
                EditorGUI.EndChangeCheck()
                && float.IsFinite(pose.Yaw)
                && float.IsFinite(pose.Offset.x)
                && float.IsFinite(pose.Offset.y)
                && float.IsFinite(pose.Offset.z)
            )
            {
                this._fit = this._solver.Evaluate(pose);
                this._acceptLowCoverage = false;
            }

            return pose;
        }

        /// <summary>
        /// Displays the alignment metrics and controls for generating the fixed
        /// room.
        /// </summary>
        /// <param name="pose">The pose.</param>
        private void DrawFitAndGenerate(ScanSpaceAlignment.Pose pose)
        {
            string rms = float.IsFinite(this._fit.Rms) switch
            {
                true => string.Format(
                    OnGUIFormat2,
                    this._fit.Rms * UnitConstants.Percent
                ),
                false => Indetermine,
            };
            object formatInput =
                (
                    this._source.Floor
                    + this._fit.Pose.Offset.y
                    - this._quest.Floor
                ) * UnitConstants.Percent;
            EditorGUILayout.HelpBox(
                GameConfiguration.Format(
                    TextId.Editor_Scan_Metrics,
                    this._fit.Coverage,
                    rms,
                    formatInput
                ),
                this._fit.Good ? MessageType.Info : MessageType.Warning
            );
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawLegend(_questColor, MRUKQuest);
                DrawLegend(_scanSpaceColor, ScanSpaceApresRecalage);
            }

            this.DrawPlan(
                GUILayoutUtility.GetRect(
                    OnGUIGetRectArgument1,
                    OnGUIGetRectArgument2,
                    GUILayout.ExpandWidth(true)
                )
            );

            this._keepUnmatched = EditorGUILayout.ToggleLeft(
                GameConfiguration.Text(TextId.Editor_Scan_KeepUnmatched),
                this._keepUnmatched
            );
            bool good =
                this._fit.Good
                && Mathf.Abs(
                    this._source.Floor + pose.Offset.y - this._quest.Floor
                ) <= OnGUIGood;
            if (!good)
            {
                EditorGUILayout.HelpBox(
                    GameConfiguration.Text(TextId.Editor_Scan_Uncertain),
                    MessageType.Warning
                );
                this._acceptLowCoverage = EditorGUILayout.ToggleLeft(
                    GameConfiguration.Text(TextId.Editor_Scan_ManualVerified),
                    this._acceptLowCoverage
                );
            }

            using (
                new EditorGUI.DisabledScope(
                    this._source.Furniture.Count == 0
                        || (!good && !this._acceptLowCoverage)
                )
            )
            {
                if (
                    GUILayout.Button(
                        GameConfiguration.Text(TextId.Editor_Scan_Generate),
                        GUILayout.Height(OnGUIHeightArgument12)
                    )
                )
                {
                    this.Generate();
                }
            }
        }
    }
}
