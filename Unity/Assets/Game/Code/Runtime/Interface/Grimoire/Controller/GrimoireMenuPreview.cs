namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Interface.Constants.GrimoireControllerConstants;

    public sealed partial class GrimoireController
    {
        [SerializeField]
        private QuestWorkshopRig _menuPreview;

        private bool _previewPlaced;
        private bool _showPreviewDefeat;

        /// <summary>Connects the book to the workshop rig.</summary>
        /// <param name="viewer">The workshop's tracked viewpoint.</param>
        /// <param name="prop">The production book and lectern.</param>
        /// <param name="view">The production page canvas.</param>
        public void ConfigureMenuPreview(
            QuestWorkshopRig viewer,
            GrimoireProp prop,
            GrimoireView view
        )
        {
            this._menuPreview = viewer;
            this._prop = prop;
            this._view = view;
            this._handInput = viewer.Left;
            this._hintHandInput = viewer.Right;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Displays an example without starting a game session.
        /// </summary>
        /// <param name="page">Menu page picked in the Inspector.</param>
        /// <param name="difficulty">Difficulty shown for the example.</param>
        /// <param name="defeat">Whether to display an example defeat.</param>
        /// <returns>Whether a menu rehearsal is available.</returns>
        public bool PreviewMenuPage(
            GrimoirePage page,
            Difficulty difficulty,
            bool defeat
        )
        {
            if (!this._menuPreview || !this.EnsureInterfaceReady())
            {
                return false;
            }

            this._difficulty = difficulty;
            this._showPreviewDefeat = defeat;
            this._resultReason = GameConfiguration.Text(
                TextId.Workspace_MenusSampleResult
            );
            this._returnPage =
                page == GrimoirePage.ConfirmQuitGame
                    ? GrimoirePage.Home
                    : GrimoirePage.Pause;
            this._confirmAction = null;
            this.Show(page);
            return true;
        }
#endif

        /// <summary>Waits for the view and the preview pose.</summary>
        /// <returns>Whether the controller can handle this frame.</returns>
        private bool EnsureInterfaceReady() =>
            this._view && (!this._menuPreview || this.UpdateMenuPreview());

        /// <summary>Holds the reading position during small turns.</summary>
        /// <returns>Whether the preview is ready for input.</returns>
        private bool UpdateMenuPreview()
        {
            if (!this._previewPlaced)
            {
                return this.TryOpenMenuPreview();
            }

            if (!this._menuPreview.HasPosition || this._prop.IsTurningPage)
            {
                this._menuPreview.ResetLookAway();
            }
            else if (
                this._menuPreview.HasLookedAway(
                    this._menuPreview.Eye,
                    this._prop.PageAnchor.position,
                    Time.unscaledTime
                )
            )
            {
                this.PlacePreviewBook();
                this._menuPreview.ResetLookAway();
            }

            return true;
        }

        /// <summary>Anchors the book once the pose is valid.</summary>
        /// <returns>Whether the menu is ready to browse.</returns>
        private bool TryOpenMenuPreview()
        {
            if (!this.PlacePreviewBook())
            {
                return false;
            }

            Transform eye = this._menuPreview.Eye;
            if (eye.TryGetComponent(out Camera camera))
            {
                this._view.Canvas.worldCamera = camera;
            }

            this._previewPlaced = true;
            this._lastLocalized = true;
            this._prop.gameObject.SetActive(true);
            this.Show(GrimoirePage.Home);
            return true;
        }

        /// <summary>Places the spread at reading height.</summary>
        /// <returns>Whether a valid workshop pose was available.</returns>
        private bool PlacePreviewBook()
        {
            Transform pedestal = this._prop.transform;
            if (!this._menuPreview.Align(pedestal))
            {
                return false;
            }

            if (this._menuPreview.Tracked)
            {
                Transform eye = this._menuPreview.Eye;
                Vector3 target =
                    eye.position
                    + (pedestal.forward * PreviewDepth)
                    - (Vector3.up * PreviewDrop);
                pedestal.position += target - this._prop.PageAnchor.position;
            }

            return true;
        }
    }
}
