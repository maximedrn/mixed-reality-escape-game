namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Interface.Constants.PuzzlePracticeConstants;
    using static Project.Interface.Constants.QuestWorkshopPlacementConstants;

    /// <summary>
    /// Runs a production puzzle with tracked or simulated hands.
    /// </summary>
    public sealed class PuzzlePracticeSession : MonoBehaviour
    {
        private readonly HandInteractionSession _hands = new();

        [SerializeField]
        private Camera _camera;

        [SerializeField]
        private Transform _room;

        [SerializeField]
        private EscapeMechanism _puzzle;

        [SerializeField]
        private QuestWorkshopRig _quest;

        [SerializeField]
        private PuzzlePracticePlacement _placement;

        [SerializeField]
        private PuzzleFolio _folio;

        [SerializeField]
        private LineRenderer _leftBeam;

        [SerializeField]
        private LineRenderer _rightBeam;

#if UNITY_EDITOR
        private DesktopRoomInput _input;
#endif
        private bool _ready;
        private bool _floorAligned;
        private bool _reframeOnResume;
        private PuzzleFolio[] _folios;
        private InteractionAudio _roomSound;

        /// <summary>Binds the room and the single playable station.</summary>
        /// <param name="camera">The desktop player viewpoint.</param>
        /// <param name="room">The practice floor and props.</param>
        /// <param name="puzzle">The original authored puzzle mechanism.</param>
        public void Configure(
            Camera camera,
            Transform room,
            EscapeMechanism puzzle
        )
        {
            this._camera = camera;
            this._room = room;
            this._puzzle = puzzle;
        }

        /// <summary>
        /// Installs the tracked viewer and its physical book.
        /// </summary>
        /// <param name="quest">The shared test viewer.</param>
        /// <param name="placement">The fixture anchored in front of it.</param>
        /// <param name="folio">The real puzzle grimoire.</param>
        /// <param name="leftBeam">Reach guide for the left hand.</param>
        /// <param name="rightBeam">Reach guide for the right hand.</param>
        public void BindQuest(
            QuestWorkshopRig quest,
            PuzzlePracticePlacement placement,
            PuzzleFolio folio,
            LineRenderer leftBeam,
            LineRenderer rightBeam
        )
        {
            this._quest = quest;
            this._placement = placement;
            this._folio = folio;
            this._leftBeam = leftBeam;
            this._rightBeam = rightBeam;
        }

        /// <summary>Checks that the floor-relative headset height is usable.</summary>
        /// <param name="height">Observed headset height in metres.</param>
        /// <returns>Whether the headset has established a floor pose.</returns>
        private static bool IsPlausibleEyeHeight(float height) =>
            height >= MinTrackedEyeHeight && height <= MaxTrackedEyeHeight;

        /// <summary>Starts input and a fresh puzzle variant.</summary>
        private void Start()
        {
            this._hands.Bind(this._leftBeam, this._rightBeam);
            this._folios = this._folio ? new[] { this._folio } : null;
            this.TryGetComponent(out this._roomSound);
            this._reframeOnResume = true;
#if UNITY_EDITOR
            if (!this._quest || !this._quest.Tracked)
            {
                this._input = DesktopRoomInput.StartPractice(
                    this._camera,
                    this._room
                );
            }
#endif
            this.ResetPuzzle();
            this._ready = true;
        }

        /// <summary>
        /// Samples both hands and advances the active mechanism.
        /// </summary>
        private void Update()
        {
            if (!this._ready)
            {
                return;
            }

            if (this._quest && this._quest.Tracked)
            {
                Transform eye = this._quest.Eye;
                this._hands.SampleTrackedHands(
                    eye,
                    this._quest.Left,
                    this._quest.Right
                );
                this.SampleHands(this._quest.Left, this._quest.Right, eye);
            }
#if UNITY_EDITOR
            else if (this._input != null)
            {
                Transform eye = this._camera.transform;
                this._input.Poll(
                    HandInteractionSession.FolioPage(
                        this._input.Primary,
                        eye,
                        this._folios
                    ),
                    true
                );
                this.SampleHands(
                    this._input.Primary,
                    this._input.Secondary,
                    eye
                );
            }
#endif
        }

        /// <summary>Positions the fixture using the pose submitted for XR.</summary>
        private void LateUpdate()
        {
            if (this._ready && this._quest && this._quest.Tracked)
            {
                this.RecenterQuestFixture();
            }
        }

        /// <summary>Requests a fresh heading when the app returns to view.</summary>
        /// <param name="paused">Whether the headset has paused the app.</param>
        private void OnApplicationPause(bool paused)
        {
            this._reframeOnResume = !paused;
        }

        /// <summary>Requests a fresh heading after a system overlay closes.</summary>
        /// <param name="focused">Whether the workshop has input focus.</param>
        private void OnApplicationFocus(bool focused)
        {
            if (focused)
            {
                this._reframeOnResume = true;
            }
        }

        /// <summary>Extracts a horizontal room heading from the rendered eye.</summary>
        /// <param name="eye">The eye pose updated by the XR rig.</param>
        /// <returns>Head position and horizontal heading.</returns>
        private Pose HeadHeading(Transform eye)
        {
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            Quaternion yaw =
                forward.sqrMagnitude >= MinimumHorizontalGazeSquared
                    ? Quaternion.LookRotation(forward)
                    : this._placement.transform.rotation;
            return new Pose(eye.position, yaw);
        }

        /// <summary>Fits the fixture using the visible headset pose.</summary>
        /// <param name="heading">Head pose without pitch or roll.</param>
        private void PlaceFromHead(Pose heading)
        {
            this._floorAligned = IsPlausibleEyeHeight(heading.position.y);
            float eyeHeight = this._floorAligned
                ? heading.position.y
                : PreviewEyeHeight;
            heading.position.y -= eyeHeight;
            this._placement.Fit(heading, eyeHeight);
            this._reframeOnResume = false;
        }

        /// <summary>Reports the first visible placement for this workshop.</summary>
        /// <param name="eye">The active headset viewpoint.</param>
        private void ReportPlacement(Transform eye)
        {
            Vector3 offset = eye.InverseTransformPoint(this._placement.Focus);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Workspace_PracticePlacementObserved,
                    offset.x,
                    offset.y,
                    offset.z
                )
            );
        }

        /// <summary>Moves the idle fixture after a sustained turn.</summary>
        private void RecenterQuestFixture()
        {
            if (this._hands.Busy)
            {
                this._quest.ResetLookAway();
                return;
            }

            Transform eye = this._quest.Eye;
            bool usableHeight = IsPlausibleEyeHeight(eye.position.y);
            if (
                (this._reframeOnResume && this._quest.HasPosition)
                || (
                    usableHeight
                    && (this._reframeOnResume || !this._floorAligned)
                )
            )
            {
                this.PlaceFromHead(this.HeadHeading(eye));
                this._quest.ResetLookAway();
                this.ReportPlacement(eye);
                return;
            }

            if (
                this._floorAligned
                && this._quest.HasLookedAway(
                    eye,
                    this._placement.Focus,
                    Time.unscaledTime
                )
            )
            {
                this._placement.Recenter(this.HeadHeading(eye));
                this._quest.ResetLookAway();
            }
        }

        /// <summary>
        /// Uses the shared grimoire and item input on both hands.
        /// </summary>
        /// <param name="left">Left hand in world space.</param>
        /// <param name="right">Right hand in world space.</param>
        /// <param name="eye">The active player viewpoint.</param>
        private void SampleHands(IGameHand left, IGameHand right, Transform eye)
        {
            if (this._roomSound)
            {
                this._roomSound.Tick(eye, true);
            }

            this._hands.PollPointers(eye, left, right, null, this._folios);
            this._hands.PollItems(left, right, playing: true);
            this._puzzle.Tick(eye, Time.deltaTime);
        }

        /// <summary>Moves held objects in the physics step.</summary>
        private void FixedUpdate() => this._hands.Move();

        /// <summary>Releases held props and restores the cursor.</summary>
        private void OnDestroy()
        {
            this._hands.Cancel();
#if UNITY_EDITOR
            this._input?.Dispose();
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Shows the clues and restart button for this rehearsal.
        /// </summary>
        private void OnGUI()
        {
            if (!this._ready || (this._quest && this._quest.Tracked))
            {
                return;
            }

            Rect area = new(GuideInset, GuideInset, GuideWidth, GuideHeight);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(this._puzzle.Title);
            if (this._puzzle is not BookCabinet)
            {
                GUILayout.Label(this._puzzle.Instructions);
                this.DrawRecipe();
                string clues = this._puzzle.JournalClues;
                if (!string.IsNullOrEmpty(clues))
                {
                    GUILayout.Label(clues);
                }
            }

            if (this._puzzle.Solved)
            {
                GUILayout.Label(
                    GameConfiguration.Text(TextId.Workspace_PracticeStatus)
                );
            }

            if (
                GUILayout.Button(
                    GameConfiguration.Text(TextId.Workspace_PracticeReset)
                )
            )
            {
                this.ResetPuzzle();
            }

            GUILayout.EndArea();
        }

        /// <summary>
        /// Shows the recipe in pouring order for the lab rehearsal.
        /// </summary>
        private void DrawRecipe()
        {
            if (this._puzzle is AlchemyLab { Recipe: AlchemyRecipe recipe })
            {
                foreach (int pigment in recipe.Ingredients)
                {
                    GUILayout.Label(
                        GameConfiguration.Text(PracticePigments[pigment])
                    );
                }
            }
        }
#endif

        /// <summary>Resets the mechanism after releasing both hands.</summary>
        private void ResetPuzzle()
        {
            this._hands.Cancel();
            this._puzzle.ResetRun(new System.Random());
            this._puzzle.SetPlaying(true);
            if (this._folio)
            {
                this._folio.ResetBook(false, false);
            }
        }
    }
}
