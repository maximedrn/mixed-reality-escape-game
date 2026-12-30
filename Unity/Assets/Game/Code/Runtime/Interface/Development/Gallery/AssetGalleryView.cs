namespace Project.Interface
{
    using Oculus.Interaction.Input;
    using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
    using Project.Core.Constants;
    using Project.Interface.Constants;
    using UnityEngine.SceneManagement;
#endif
#if UNITY_EDITOR
    using UnityEngine.InputSystem;
#endif

    /// <summary>
    /// Inspects game models at an anchored position in the room.
    /// </summary>
    public sealed class AssetGalleryView : MonoBehaviour
    {
        private readonly AssetGalleryButtonInput _buttons = new();

        [SerializeField]
        private QuestWorkshopRig _viewer;

        [SerializeField]
        private Transform _room;

        [SerializeField]
        private Material _wire;

        [SerializeField]
        private GameObject[] _assets;

        private AssetGalleryExhibit _display;
        private AssetGalleryPanel _panel;
        private AssetGalleryLasers _lasers;
        private int _index;

        /// <summary>
        /// Installs the inventory and the common viewing bay.
        /// </summary>
        /// <param name="viewer">Hand tracking and the player viewpoint.</param>
        /// <param name="room">Placement frame of the equipment.</param>
        /// <param name="wire">The shared unlit material.</param>
        /// <param name="assets">
        /// Furniture, props and the static creature.
        /// </param>
        public void Configure(
            QuestWorkshopRig viewer,
            Transform room,
            Material wire,
            GameObject[] assets
        )
        {
            this._viewer = viewer;
            this._room = room;
            this._wire = wire;
            this._assets = assets;
        }

        /// <summary>
        /// Routes an editor-requested puzzle on Android startup.
        /// </summary>
        private void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Unity owns the activity wrapper.
            AndroidJavaObject activity = UnityEngine
                .Android
                .AndroidApplication
                .currentActivity;
            using AndroidJavaObject intent = activity?.Call<AndroidJavaObject>(
                FrameBenchmarkConstants.GetIntent
            );
            int scene =
                intent?.Call<int>(
                    QuestWorkshopProtocol.ReadIndex,
                    QuestWorkshopProtocol.SceneExtra,
                    0
                ) ?? 0;
            if (scene > 0 && scene < SceneManager.sceneCountInBuildSettings)
            {
                this.enabled = false;
                SceneManager.LoadSceneAsync(scene);
            }
#endif
        }

        /// <summary>
        /// Positions the first exhibit and reads workshop input.
        /// </summary>
        private void Update()
        {
            if (this._display == null)
            {
                if (!this._viewer.Align(this._room))
                {
                    return;
                }

                this._display = new AssetGalleryExhibit(this._room);
                this._panel = new AssetGalleryPanel(this._room, this._wire);
                this._lasers = new AssetGalleryLasers(this._room, this._wire);
                this.Show();
            }

            if (this._viewer.Tracked)
            {
                this._viewer.Poll(HandFinger.Index);
                int step = this._buttons.Poll(
                    this._viewer.Left,
                    this._viewer.Right,
                    this._display,
                    this._panel,
                    this._lasers,
                    Time.unscaledTime
                );
                if (step != 0)
                {
                    this.Step(step);
                }
                else
                {
                    this._panel.Place(this._display);
                }

                return;
            }

#if UNITY_EDITOR
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.leftArrowKey.wasPressedThisFrame)
            {
                this.Step(-1);
            }
            else if (
                keyboard != null
                && keyboard.rightArrowKey.wasPressedThisFrame
            )
            {
                this.Step(1);
            }
#endif
        }

        /// <summary>Moves one place in the circular inventory.</summary>
        /// <param name="direction">One step to the left or right.</param>
        private void Step(int direction)
        {
            this._index =
                (this._index + direction + this._assets.Length)
                % this._assets.Length;
            this.Show();
        }

        /// <summary>Places the current model in front of the viewer.</summary>
        private void Show()
        {
            this._display.Show(this._assets[this._index], this._viewer.Eye);
            this._panel.Place(this._display);
        }

        /// <summary>Recenters after sizeable tracked head movement.</summary>
        private void LateUpdate()
        {
            if (
                this._display != null
                && (
                    !this._viewer.Tracked
                    || OVRManager.tracker.isPositionTracked
                )
                && this._display.RecenterIfNeeded(
                    this._viewer.Eye,
                    Time.unscaledTime,
                    this._panel.IsAimed
                )
            )
            {
                this._panel.Place(this._display);
            }
        }

        /// <summary>Releases the gallery controls and pointer rays.</summary>
        private void OnDestroy()
        {
            this._panel?.Destroy();
            this._lasers?.Destroy();
        }
    }
}
