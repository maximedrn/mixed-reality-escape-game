namespace Project.Editor
{
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using UnityEditor;

    /// <summary>
    /// Provides direct access to every illustrated menu page.
    /// </summary>
    [CustomEditor(typeof(GrimoireController))]
    internal sealed class GrimoireMenuPreviewEditor : Editor
    {
        private static readonly (GrimoirePage Page, TextId Label)[] _pages =
        {
            (GrimoirePage.Home, TextId.Workspace_GrimoireHome),
            (GrimoirePage.Preparation, TextId.Prepare_Title),
            (GrimoirePage.Pause, TextId.Pause_Title),
            (GrimoirePage.Result, TextId.Workspace_GrimoireResult),
            (GrimoirePage.ConfirmQuitGame, TextId.Menu_QuitConfirm),
            (GrimoirePage.ConfirmRestart, TextId.Pause_RestartConfirm),
            (GrimoirePage.ConfirmReturnToMenu, TextId.Pause_LeaveConfirm),
        };

        private int _page;
        private int _difficulty = DifficultyOptions.IndexOf(Difficulty.Normal);
        private bool _defeat;
        private string[] _pageLabels;
        private string[] _difficultyLabels;

        /// <inheritdoc/>
        public override void OnInspectorGUI()
        {
            this.DrawDefaultInspector();
            if (
                !this
                    .serializedObject.FindProperty(
                        QuestWorkshopLayout.MenuViewerField
                    )
                    .objectReferenceValue
            )
            {
                return;
            }

            this._pageLabels ??= _pages
                .Select(page => GameConfiguration.Text(page.Label))
                .ToArray();
            this._difficultyLabels ??= DifficultyOptions
                .All.Select(DifficultyOptions.Name)
                .ToArray();
            this._page = EditorGUILayout.Popup(
                GameConfiguration.Text(TextId.Workspace_GrimoirePage),
                this._page,
                this._pageLabels
            );
            this._difficulty = EditorGUILayout.Popup(
                GameConfiguration.Text(TextId.Workspace_GrimoireDifficulty),
                this._difficulty,
                this._difficultyLabels
            );
            if (_pages[this._page].Page == GrimoirePage.Result)
            {
                this._defeat = EditorGUILayout.Toggle(
                    GameConfiguration.Text(TextId.Result_Lose),
                    this._defeat
                );
            }

            if (
                UnityEngine.GUILayout.Button(
                    GameConfiguration.Text(TextId.Workspace_GrimoirePreview)
                )
            )
            {
                ((GrimoireController)this.target).PreviewMenuPage(
                    _pages[this._page].Page,
                    DifficultyOptions.All[this._difficulty],
                    this._defeat
                );
                SceneView.RepaintAll();
            }
        }
    }
}
