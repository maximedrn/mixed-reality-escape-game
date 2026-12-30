namespace Project.Interface
{
    using System;
    using Oculus.Interaction.Input;
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.GameFlow.Application;
    using Project.GameFlow.Domain;
    using Project.Interactions;
    using Project.Interface.Constants;
    using Project.Monster;
    using Project.Persistence;
    using Project.Puzzles;
    using Project.Spatial;
    using Project.Spatial.Infrastructure;
    using TMPro;
    using UnityEngine;
    using static Project.Interface.Constants.GrimoireControllerConstants;

    /// <summary>
    /// Session navigation, player-relative placement and actual game data for
    /// the grimoire.
    /// </summary>
    public sealed class GrimoireController : MonoBehaviour
    {
        private readonly GrimoirePauseZone _pauseZone = new();
        private readonly GrimoirePointerController _menuPointer = new();
        private readonly GrimoirePointerController _hintPointer = new();
        private readonly HandItemController _menuGrab = new();
        private readonly HandItemController _hintGrab = new();

        [SerializeField]
        private PlayerShadow _playerShadow;

        [SerializeField]
        private LineRenderer _mainLaser;

        [SerializeField]
        private LineRenderer _secondaryLaser;

        [SerializeField]
        private GrimoireView _view;

        [SerializeField]
        private GrimoireView _hudView;

        [SerializeField]
        private GrimoireHandInput _hintHandInput;

        [SerializeField]
        private GrimoireProp _prop;

        [SerializeField]
        private GrimoireDeathOverlay _deathOverlay;

        private OVROverlayCanvas _hudOverlay;

        [SerializeField]
        private GrimoireHandInput _handInput;

        [SerializeField]
        private FixedRoomAlignment _alignment;

        [SerializeField]
        private OVRCameraRig _rig;

        [SerializeField]
        private SalonEscape _escape;

        [SerializeField]
        private PuzzleFolio[] _folios;

        private GameSession _session;
        private GrimoirePage _page;
        private GrimoirePage _returnPage;
        private Action _confirmAction;
        private string _confirmMessage;
        private Difficulty _difficulty = Difficulty.Normal;
        private double _elapsed;
        private long _runStartedAt;
        private int _revealedHints;
        private int _journalPage;
        private string _objective = string.Empty;
        private string _hint = string.Empty;
        private string _resultReason = string.Empty;
        private int _solved = -1;
        private int _total = -1;
        private bool _hintRevealed;
        private bool _localizationPause;
        private bool _lastLocalized;
        private bool _lastConfigurationReady;
        private bool _lastConfigurationFailed;
        private bool _frozen;
        private float _originalTimeScale = 1f;
        private bool _leftMenuHand = true;
        private bool _highContrast;
        private bool _reducedMotion;
        private float _uiScale = 1f;
        private float _volume = 1f;
        private bool _audioSettings = true;
        private TMP_Text _clockLabel;
        private TMP_Text _objectiveLabel;
        private int _clockSecond = -1;
        private AudioSource _uiAudio;
        private InteractionAudio _roomSound;
        private RoomAmbience _ambience;

        private AudioClip _click;
        private bool _pauseBookPlaced;
        private bool _pauseInside = true;
        private float _nextPausePlacement;
        private TMP_Text _pauseStatusLabel;

#if UNITY_EDITOR
        private DesktopRoomInput _desktop;
#endif

        /// <summary>Raised when when session state changed.</summary>
        public event Action<GameState> WhenSessionStateChanged;

        /// <summary>Raised when when session started.</summary>
        public event Action<Difficulty> WhenSessionStarted;

        /// <summary>Raised when when hint revealed.</summary>
        public event Action WhenHintRevealed;

        /// <summary>Raised when when session abandoned.</summary>
        public event Action WhenSessionAbandoned;

        /// <summary>Raised when when session reset.</summary>
        public event Action WhenSessionReset;

        /// <summary>Gets a value indicating whether can resume.</summary>
        public bool CanResume =>
            this.IsLocalized && this._pauseZone.IsInside(this.Head());

        /// <summary>Gets the state.</summary>
        public GameState State => this._session.State;

        /// <summary>Gets the selected difficulty.</summary>
        public Difficulty SelectedDifficulty => this._difficulty;

        /// <summary>Gets the elapsed seconds.</summary>
        public double ElapsedSeconds => this._elapsed;

        /// <summary>Gets the revealed hints.</summary>
        public int RevealedHints => this._revealedHints;

        /// <summary>Gets the page.</summary>
        public GrimoirePage Page => this._page;

        /// <summary>Gets a value indicating whether localized.</summary>
        public bool IsLocalized =>
            this._alignment && this._alignment.IsLocalized;

        /// <summary>
        /// Gets the visible simulated player for observations.
        /// </summary>
        internal Transform ObservationTarget =>
#if UNITY_EDITOR
            this._desktop?.ObservationTarget;
#else
            null;
#endif

        /// <summary>
        /// Gets a value indicating whether configuration ready.
        /// </summary>
        private static bool ConfigurationReady =>
            Application.isEditor || GameConfiguration.DatabaseReady;

        /// <summary>Gets a value indicating whether HUD page.</summary>
        private bool IsHudPage => this._page == GrimoirePage.Hud;

        /// <summary>Gets the display.</summary>
        private GrimoireView Display =>
            this.IsHudPage ? this._hudView : this._view;

        /// <summary>Gets the current objective.</summary>
        private string CurrentObjective =>
            (!string.IsNullOrEmpty(this._objective)) switch
            {
                true => this._objective,
                false
                    when !DifficultyProfile.AllowsMonster(
                        (int)this._difficulty
                    ) => GameConfiguration.Text(TextId.Objective_Explore),
                false => GameConfiguration.Text(TextId.Objective_Survive),
            };

        /// <summary>
        /// Assigns the dependencies and settings used by the grimoire
        /// controller.
        /// </summary>
        /// <param name="grimoire">The grimoire.</param>
        /// <param name="hands">The hands.</param>
        /// <param name="calibration">The calibration.</param>
        /// <param name="cameraRig">The camera rig.</param>
        /// <param name="hud">The HUD.</param>
        /// <param name="bookProp">The book prop.</param>
        /// <param name="hintHands">The hint hands.</param>
        public void Configure(
            GrimoireView grimoire,
            GrimoireHandInput hands,
            FixedRoomAlignment calibration,
            OVRCameraRig cameraRig,
            GrimoireView hud,
            GrimoireProp bookProp,
            GrimoireHandInput hintHands
        )
        {
            this._view = grimoire;
            this._handInput = hands;
            this._alignment = calibration;
            this._rig = cameraRig;
            this._hudView = hud;
            this._prop = bookProp;
            this._hintHandInput = hintHands;
        }

        /// <summary>Computes preview home.</summary>
        public void PreviewHome()
        {
            this.AttachHud();
            this.Show(GrimoirePage.Home);
        }

        /// <summary>Configures death overlay.</summary>
        /// <param name="overlay">The overlay.</param>
        public void ConfigureDeathOverlay(GrimoireDeathOverlay overlay) =>
            this._deathOverlay = overlay;

        /// <summary>Toggles hint.</summary>
        public void ToggleHint()
        {
            if (this.State != GameState.Playing)
            {
                return;
            }

            if (this._page is GrimoirePage.Hint or GrimoirePage.Journal)
            {
                this.OpenHud();
                return;
            }

            if (this._page != GrimoirePage.Hud)
            {
                return;
            }

            if (
                !this._hintRevealed
                && (this._escape || !string.IsNullOrEmpty(this._hint))
            )
            {
                this._hintRevealed = true;
                this._revealedHints++;
                this.WhenHintRevealed?.Invoke();
            }

            this.Show(this._escape ? GrimoirePage.Journal : GrimoirePage.Hint);
        }

        /// <summary>
        /// Registers the escape authored in the aligned room.
        /// </summary>
        /// <param name="escape">The room's escape progression.</param>
        public void BindEscape(SalonEscape escape) => this._escape = escape;

        /// <summary>
        /// Registers the small books fixed beside the puzzles.
        /// </summary>
        /// <param name="folios">The station-owned puzzle notes.</param>
        public void BindFolios(PuzzleFolio[] folios) => this._folios = folios;

        /// <summary>
        /// Assigns the calibrated shadow and both hand lasers.
        /// </summary>
        /// <param name="shadow">The shadow proxy of the player's body.</param>
        /// <param name="main">The primary hand's laser.</param>
        /// <param name="secondary">The opposite hand's laser.</param>
        public void BindRoomFeedback(
            PlayerShadow shadow,
            LineRenderer main,
            LineRenderer secondary
        )
        {
            this._playerShadow = shadow;
            this._mainLaser = main;
            this._secondaryLaser = secondary;
        }

        /// <summary>Starts game.</summary>
        public void StartGame()
        {
            if (
                !ConfigurationReady
                || !this.IsLocalized
                || this.State is GameState.Playing or GameState.Paused
            )
            {
                return;
            }

            this.Unfreeze();
            SessionService
                .Create(new SessionId(Guid.NewGuid()))
                .TryGetValue(out this._session);
            if (!this.Transition(GameState.Playing))
            {
                return;
            }

            this.RestoreRoomItems();
            this._runStartedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            this._elapsed = 0;
            this._revealedHints = 0;
            this._journalPage = 0;
            this._hintRevealed = false;
            this._localizationPause = false;
            this._resultReason = string.Empty;
            this._solved = this._total = -1;
            if (this._escape)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (this.IsProfilingSession())
                {
                    this._escape.ResetEscape(
                        FrameBenchmarkConstants.PuzzleSeed
                    );
                }
                else
#endif
                {
                    this._escape.ResetEscape();
                }

                this.ResetFolios();
                this.RefreshEscapeObjective();
            }

            this.OpenHud();
            this.WhenSessionStateChanged?.Invoke(this.State);
            if (this.State == GameState.Playing)
            {
                this.WhenSessionStarted?.Invoke(this._difficulty);
            }
        }

        /// <summary>Pauses.</summary>
        /// <param name="lostCalibration">
        /// Whether to use lost calibration.
        /// </param>
        public void Pause(bool lostCalibration = false)
        {
            if (!this.Transition(GameState.Paused))
            {
                return;
            }

            this._localizationPause = lostCalibration;
            if (!this._frozen)
            {
                this._originalTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                this._frozen = true;
            }

            Transform head = this.Head();
            this._pauseInside = true;
            this._pauseBookPlaced = false;
            this._nextPausePlacement = 0f;
            if (head && this._alignment && this._alignment.ContentTransform)
            {
                this._pauseZone.Begin(
                    this._alignment,
                    head,
                    this._prop.BoundaryMaterial
                );
                this.PlacePauseBook(head);
            }

            this.Show(GrimoirePage.Pause);
            this.WhenSessionStateChanged?.Invoke(this.State);
        }

        /// <summary>Opens HUD.</summary>
        public void OpenHud()
        {
            if (this.State == GameState.Playing)
            {
                this.Show(GrimoirePage.Hud);
            }
        }

        /// <summary>Resumes.</summary>
        public void Resume()
        {
            if (!this.CanResume || !this.Transition(GameState.Playing))
            {
                return;
            }

            this._pauseZone.End();
            this._pauseBookPlaced = false;
            this.Unfreeze();
            this._localizationPause = false;
            this.OpenHud();
            this.WhenSessionStateChanged?.Invoke(this.State);
        }

        /// <summary>Finishes game.</summary>
        /// <param name="won">Whether to use won.</param>
        /// <param name="reason">The reason.</param>
        /// <param name="solvedPuzzles">The solved puzzles.</param>
        /// <param name="totalPuzzles">The total puzzles.</param>
        public void FinishGame(
            bool won,
            string reason,
            int solvedPuzzles = -1,
            int totalPuzzles = -1
        )
        {
            if (!this.Transition(won ? GameState.Won : GameState.Lost))
            {
                return;
            }

            this._pauseZone.End();
            this._pauseBookPlaced = false;
            this.HideFolios();
            this._resultReason = reason ?? string.Empty;
            this._solved = this._escape ? this._escape.Solved : solvedPuzzles;
            this._total = this._escape ? this._escape.Total : totalPuzzles;
            this.SaveLocalResult();
            if (!this._frozen)
            {
                this._originalTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                this._frozen = true;
            }

            if (
                !won
                && Application.isPlaying
                && this._deathOverlay
                && this.Head()
            )
            {
                this._page = GrimoirePage.Death;
                this._prop.CancelTurn();
                this._prop.Show(false, false, false, this._reducedMotion);
                this._view.gameObject.SetActive(false);
                this._hudView.gameObject.SetActive(false);
                this._deathOverlay.Play(this.Head(), this._reducedMotion);
            }
            else
            {
                this.Show(GrimoirePage.Result);
            }

            this.WhenSessionStateChanged?.Invoke(this.State);
        }

        /// <summary>Sets objective.</summary>
        /// <param name="currentObjective">The current objective.</param>
        /// <param name="currentHint">The current hint.</param>
        public void SetObjective(
            string currentObjective,
            string currentHint = null
        )
        {
            string nextObjective = currentObjective ?? string.Empty;
            string nextHint = currentHint ?? string.Empty;
            if (this._objective == nextObjective && this._hint == nextHint)
            {
                return;
            }

            this._hintRevealed = false;
            this._objective = nextObjective;
            this._hint = nextHint;
            if (this._objectiveLabel)
            {
                this._objectiveLabel.text = this.CurrentObjective;
            }

            if (this._page == GrimoirePage.Hint)
            {
                this.OpenHud();
            }
        }

        /// <summary>Selects an engraving in the authored atlas.</summary>
        /// <param name="folio">The mechanism shown on the leaf.</param>
        /// <returns>The cell in the engraving atlas.</returns>
        internal static Rect Illustration(TextId folio)
        {
            (float x, float y, float width, float height) = folio switch
            {
                TextId.Escape_Cabinet => CabinetEngraving,
                TextId.Escape_Alchemy => AlchemyEngraving,
                TextId.Escape_Chain => ChainEngraving,
                _ => MazeEngraving,
            };
            return new Rect(x, y, width, height);
        }

        /// <summary>Converts leaf fractions into design units.</summary>
        /// <param name="page">The current page bounds.</param>
        /// <param name="layout">The leaf fractions.</param>
        /// <returns>Center and size in the view's reference frame.</returns>
        internal static Rect ScaleJournalRect(
            Vector2 page,
            (float X, float Y, float W, float H) layout
        ) =>
            new(
                layout.X * page.x,
                layout.Y * page.y,
                layout.W * page.x,
                layout.H * page.y
            );

        /// <summary>Computes difficulty name.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The resulting string.</returns>
        private static string DifficultyName(Difficulty value) =>
            value switch
            {
                Difficulty.Peaceful => GameConfiguration.Text(
                    TextId.Difficulty_Peaceful_Name
                ),
                Difficulty.Easy => GameConfiguration.Text(
                    TextId.Difficulty_Easy_Name
                ),
                Difficulty.Normal => GameConfiguration.Text(
                    TextId.Difficulty_Normal_Name
                ),
                Difficulty.Hard => GameConfiguration.Text(
                    TextId.Difficulty_Hard_Name
                ),
                _ => GameConfiguration.Text(TextId.Difficulty_Hardcore_Name),
            };

        /// <summary>Uses the shared hand ray during menus and pause.</summary>
        /// <param name="hand">The current tracked hand.</param>
        /// <param name="grab">The beam owner used in gameplay.</param>
        /// <param name="pointer">The same hand's active book target.</param>
        private static void PreviewBookRay(
            IGameHand hand,
            HandItemController grab,
            GrimoirePointerController pointer
        )
        {
            if (grab.Busy)
            {
                grab.Cancel();
            }

            Pose? aim = hand?.Tracked == true ? pointer.ActiveAim : null;
            grab.ShowInterfaceBeam(aim, pointer.BeamPoint(aim));
        }

        /// <summary>
        /// Capture the completed session before resetting its state.
        /// </summary>
        private void SaveLocalResult()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (this.IsProfilingSession())
            {
                return;
            }
#endif

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long elapsed =
                TimeSpan.FromSeconds(this._elapsed).Ticks
                / TimeSpan.TicksPerMillisecond;
            string room = this._alignment ? this._alignment.RoomIdentity : null;
            LocalPlaytestResult result = new LocalPlaytestResult
            {
                Id = this._session.Id.Value.ToString(),
                Room = string.IsNullOrWhiteSpace(room)
                    ? this.gameObject.scene.name
                    : room,
                Version = Application.version,
                Difficulty = this._difficulty.ToString(),
                Outcome = this.State.ToString(),
                StartedAtUtcMs = this._runStartedAt,
                FinishedAtUtcMs = Math.Max(now, this._runStartedAt),
                DurationMs = elapsed,
                HintsUsed = this._revealedHints,
            };
            _ = LocalRunRecorder.SaveAsync(result);
        }

        /// <summary>Release both grabs before moving any room object.</summary>
        private void RestoreRoomItems()
        {
            this._menuGrab.Cancel();
            this._hintGrab.Cancel();
            if (this._alignment)
            {
                RoomSessionReset.Restore(this._alignment.ContentTransform);
            }
        }

        /// <summary>
        /// Displays the current keys and the journal instruction.
        /// </summary>
        private void RefreshEscapeObjective() =>
            this.SetObjective(
                this._escape.Objective,
                GameConfiguration.Text(TextId.Escape_JournalHelp)
            );

        /// <summary>
        /// Routes physical exit opening to the session owner.
        /// </summary>
        private void CompleteEscape() =>
            this.FinishGame(true, GameConfiguration.Text(TextId.Puzzle_Won));

        /// <summary>
        /// Suspends hand controls for calibration loss and pause.
        /// </summary>
        /// <param name="state">The current session state.</param>
        private void UpdateEscapeState(GameState state) =>
            this._escape.SetPlaying(state == GameState.Playing);

        /// <summary>
        /// Starts the grimoire controller after initialization.
        /// </summary>
        private void Start()
        {
            this.ReadPreferences();
            this._prop.Bind(this._alignment);
#if UNITY_EDITOR
            this._desktop = DesktopRoomInput.TryStart(
                Camera.main,
                this._alignment ? this._alignment.ContentTransform : null
            );
#endif
            this.AttachHud();
            QuestInteractionSource.DisableGameInteractions();

            this.PrepareAudio();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (
                this.IsDesktopBenchmark()
                || SessionPerformanceCapture.IsQuestBenchmark
            )
            {
                this._difficulty = Difficulty.Peaceful;
            }
#endif
            this.TryGetComponent(out this._roomSound);
            this.TryGetComponent(out this._ambience);
            this._menuGrab.PairWith(this._hintGrab);
            this._menuGrab.BindReach(this._mainLaser);
            this._hintGrab.BindReach(this._secondaryLaser);
            this._lastLocalized = this.IsLocalized;
            this._lastConfigurationReady = ConfigurationReady;
            this._lastConfigurationFailed =
                GameConfiguration.InitializationFailed;
            if (this._escape)
            {
                // MRUK can keep the fixtures inactive until the room aligns.
                this._escape.WhenProgressChanged += this.RefreshEscapeObjective;
                this._escape.WhenEscaped += this.CompleteEscape;
                this.WhenSessionStateChanged += this.UpdateEscapeState;
            }

            this.Show(GrimoirePage.Home);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SessionPerformanceCapture.Attach(this, this.IsDesktopBenchmark());
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Identifies runs dedicated to performance capture.</summary>
        /// <returns>Whether the run is a benchmark.</returns>
        private bool IsProfilingSession() =>
            this.IsDesktopBenchmark()
            || SessionPerformanceCapture.IsQuestBenchmark
#if UNITY_EDITOR
            || this._desktop?.ObservationDifficulty != null
#endif
        ;

        /// <summary>Identifies the PC benchmark route.</summary>
        /// <returns>Whether Play was opened for a benchmark.</returns>
        private bool IsDesktopBenchmark()
        {
#if UNITY_EDITOR
            return this._desktop?.IsBenchmark == true;
#else
            return false;
#endif
        }
#endif

        /// <summary>
        /// Updates the grimoire controller for the current frame.
        /// </summary>
        private void Update()
        {
            if (!this._view)
            {
                return;
            }

            if (this._page == GrimoirePage.Death)
            {
                this.UpdateRoomFeedback(null, false);
                this._menuGrab.Cancel();
                this._hintGrab.Cancel();
                if (
                    !this._deathOverlay
                    || this._deathOverlay.Advance(Time.unscaledDeltaTime)
                )
                {
                    this.Abandon(GrimoirePage.Home);
                }

                return;
            }

            bool localized = this.IsLocalized;
#if UNITY_EDITOR
            this.TryStartObservation(localized);
#endif
            if (this.State == GameState.Playing)
            {
                if (!localized)
                {
                    this.Pause(true);
                }
                else
                {
                    this._elapsed += Time.unscaledDeltaTime;
                }
            }

            if (
                this._lastLocalized != localized
                || this._lastConfigurationReady != ConfigurationReady
                || this._lastConfigurationFailed
                    != GameConfiguration.InitializationFailed
            )
            {
                this._lastLocalized = localized;
                this._lastConfigurationReady = ConfigurationReady;
                this._lastConfigurationFailed =
                    GameConfiguration.InitializationFailed;
                this.Render();
            }

            if (this._clockLabel && this._clockSecond != (int)this._elapsed)
            {
                this._clockSecond = (int)this._elapsed;
                this._clockLabel.text = this.FormatTime();
                this.MarkHudDirty();
            }

            Transform head = this.Head();
            this.UpdateRoomFeedback(head, this.State == GameState.Playing);
            if (this._playerShadow)
            {
                this._playerShadow.Place(head);
            }

            if (this._escape)
            {
                this._escape.SetPlayer(head);
            }

            this.PollHandGestures(head);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Starts the selected profile when the room is ready.
        /// </summary>
        /// <param name="localized">Whether the test room is aligned.</param>
        private void TryStartObservation(bool localized)
        {
            if (
                this._desktop?.ObservationDifficulty is Difficulty observed
                && this.State == GameState.Ready
                && localized
                && ConfigurationReady
            )
            {
                this._difficulty = observed;
                this.StartGame();
            }
        }
#endif

        /// <summary>Updates the sound mix of the room.</summary>
        /// <param name="head">The actual or simulated headset.</param>
        /// <param name="playing">Whether the game is active.</param>
        private void UpdateRoomFeedback(Transform head, bool playing)
        {
            if (this._roomSound)
            {
                this._roomSound.Tick(head, playing);
            }

            if (this._ambience)
            {
                this._ambience.Tick(
                    head,
                    playing,
                    this.State == GameState.Paused
                );
            }
        }

        /// <summary>
        /// Updates the grimoire controller after the frame&apos;s regular
        /// updates.
        /// </summary>
        private void LateUpdate()
        {
            if (this._hudOverlay && this._hudOverlay.Overlay)
            {
                this._hudOverlay.Overlay.noDepthBufferTesting = true;
            }
        }

        /// <summary>Computes head.</summary>
        /// <returns>The resulting transform.</returns>
        private Transform Head()
        {
            if (
                Application.isEditor
                && Camera.main
                && Camera.main.name
                    == GrimoireControllerConstants.QuestCapturedViewpoint
            )
            {
                return Camera.main.transform;
            }

            if (
                this._rig
                && this._rig.gameObject.activeInHierarchy
                && this._rig.centerEyeAnchor
            )
            {
                return this._rig.centerEyeAnchor;
            }

            return Camera.main ? Camera.main.transform : null;
        }

        /// <summary>Attaches HUD.</summary>
        private void AttachHud()
        {
            if (!this._hudView)
            {
                return;
            }

            Transform head = this.Head();
            if (!head)
            {
                return;
            }

            this._hudView.transform.SetParent(head, false);
            this._hudView.transform.localPosition = new Vector3(0f, 0f, 1f);
            this._hudView.transform.localRotation = Quaternion.identity;
            this._hudView.transform.localScale =
                Vector3.one
                * (
                    GameConfiguration.Float(
                        SettingId.Ui_HudPlacement_LocalScale
                    ) * this._uiScale
                );
            if (head.TryGetComponent(out Camera camera))
            {
                this._hudView.Canvas.worldCamera = camera;
            }

            this._hudOverlay = this._hudView.GetComponent<OVROverlayCanvas>();
            if (this._hudOverlay)
            {
                this._hudOverlay.enabled = !Application.isEditor;
            }
        }

        /// <summary>Marks HUD dirty.</summary>
        private void MarkHudDirty()
        {
            if (this._hudOverlay && this._hudOverlay.isActiveAndEnabled)
            {
                this._hudOverlay.SetFrameDirty();
            }
        }

        /// <summary>Computes transition.</summary>
        /// <param name="target">The destination of the operation.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private bool Transition(GameState target)
        {
            if (
                !SessionService
                    .Transition(this._session, target)
                    .TryGetValue(out GameSession updated)
            )
            {
                return false;
            }

            this._session = updated;
            return true;
        }

        /// <summary>Computes place pause book.</summary>
        /// <param name="head">The head.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private bool PlacePauseBook(Transform head)
        {
            if (
                !this._pauseZone.Active
                || !this._pauseZone.TryPlace(head, out Pose pose)
            )
            {
                return false;
            }

            this._prop.SetRuntimeAnchor(pose);
            this._pauseBookPlaced = true;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.PauseZone_Placed,
                    pose.position,
                    GrimoirePauseZone.Radius
                )
            );
            return true;
        }

        /// <summary>Updates pause.</summary>
        /// <param name="head">The head.</param>
        private void UpdatePause(Transform head)
        {
            this._pauseZone.UpdateRing(head);
            bool inside = this._pauseZone.IsInside(head);
            bool changed = inside != this._pauseInside;
            this._pauseInside = inside;
            if (
                !this._pauseBookPlaced
                && inside
                && this.IsLocalized
                && Time.unscaledTime >= this._nextPausePlacement
            )
            {
                this._nextPausePlacement =
                    Time.unscaledTime
                    + GameConfiguration.Float(
                        SettingId.Ui_PausePlacement_NextPausePlacement
                    );
                if (this.PlacePauseBook(head))
                {
                    this._view.gameObject.SetActive(true);
                    this._prop.Show(true, true, true, this._reducedMotion);
                    changed = true;
                }
            }

            if (changed)
            {
                this._prop.CancelTurn();
                this._view.LockPage(!this._pauseInside);
                this.Render();
            }
            else if (this._pauseStatusLabel && !inside)
            {
                string message = this._pauseZone.ReturnMessage(head);
                if (this._pauseStatusLabel.text != message)
                {
                    this._pauseStatusLabel.text = message;
                    this.MarkHudDirty();
                }
            }
        }

        /// <summary>Computes abandon.</summary>
        /// <param name="destination">The destination of the operation.</param>
        private void Abandon(GrimoirePage destination)
        {
            this._pauseZone.End();
            this._pauseBookPlaced = false;
            this.Unfreeze();
            bool hadSession = this._session.Id.Value != Guid.Empty;
            if (
                this.State == GameState.Playing
                || this.State == GameState.Paused
            )
            {
                this.WhenSessionAbandoned?.Invoke();
            }

            this._session = default;
            if (hadSession)
            {
                this.WhenSessionReset?.Invoke();
                this.RestoreRoomItems();
                if (this._escape)
                {
                    this._escape.ResetEscape();
                    this.HideFolios();
                }

                this.WhenSessionStateChanged?.Invoke(GameState.Ready);
            }

            this._objective = this._hint = string.Empty;
            this._elapsed = 0;
            this.Show(destination, destination == GrimoirePage.Home);
        }

        /// <summary>Computes unfreeze.</summary>
        private void Unfreeze()
        {
            if (!this._frozen)
            {
                return;
            }

            Time.timeScale = this._originalTimeScale;
            this._frozen = false;
        }

        /// <summary>Releases resources owned by the component.</summary>
        private void OnDestroy()
        {
#if UNITY_EDITOR
            this._desktop?.Dispose();
#endif
            if (this._escape)
            {
                this._escape.WhenProgressChanged -= this.RefreshEscapeObjective;
                this._escape.WhenEscaped -= this.CompleteEscape;
                this.WhenSessionStateChanged -= this.UpdateEscapeState;
            }

            this._menuGrab.Cancel();
            this._hintGrab.Cancel();
            this._pauseZone.Dispose();
            this.Unfreeze();
            if (this._click)
            {
                Destroy(this._click);
            }
        }

        /// <summary>Shows.</summary>
        /// <param name="next">The next.</param>
        /// <param name="reverse">Whether the operation runs in reverse.</param>
        /// <param name="turnJournal">Whether an entry changed.</param>
        private void Show(
            GrimoirePage next,
            bool reverse = false,
            bool turnJournal = false
        )
        {
            if (this._deathOverlay && this._deathOverlay.gameObject.activeSelf)
            {
                this._deathOverlay.Hide();
            }

            bool changed = this._page != next || turnJournal;
            bool previousBookPage = !this.IsHudPage && this._view.IsVisible;
            this._prop.CancelTurn();
            this._page = next;
            bool bookVisible =
                !this.IsHudPage
                && (this.State != GameState.Paused || this._pauseBookPlaced);
            if (bookVisible && this.State != GameState.Paused)
            {
                this._prop.UseAuthoredAnchor();
            }

            this._view.gameObject.SetActive(bookVisible);
            this._hudView.gameObject.SetActive(!this.IsLocalized);
            this._prop.Show(
                bookVisible,
                this.State == GameState.Ready || this.State == GameState.Paused,
                true,
                this._reducedMotion
            );
            if (
                changed
                && previousBookPage
                && bookVisible
                && this.IsLocalized
                && Application.isPlaying
                && !this._reducedMotion
            )
            {
                RectTransform oldPage = this._view.RetainPage();
                this._view.LockPage(true);
                this.Render();
                if (
                    this._prop.TurnPage(
                        reverse,
                        this._view,
                        oldPage,
                        this._view.CurrentPage,
                        this.FinishPageTurn
                    )
                )
                {
                    this._view.ShowTurnSides(reverse);
                    return;
                }

                this.FinishPageTurn();
                return;
            }

            this._view.LockPage(
                this.State == GameState.Paused && !this._pauseInside
            );
            this.Render();
        }

        /// <summary>Finishes page turn.</summary>
        private void FinishPageTurn()
        {
            this._view.FinishTurn();
            this._view.LockPage(
                this.State == GameState.Paused && !this._pauseInside
            );
        }

        /// <summary>Opens settings.</summary>
        /// <param name="origin">The origin.</param>
        private void OpenSettings(GrimoirePage origin)
        {
            this._returnPage = origin;
            this._audioSettings = true;
            this.Show(GrimoirePage.Settings);
        }

        /// <summary>Opens the in-game settings from a book.</summary>
        private void OpenRunSettings()
        {
            if (this.State == GameState.Playing)
            {
                this.Pause();
            }

            this.OpenSettings(GrimoirePage.Pause);
        }

        /// <summary>Prompts before resetting the current run.</summary>
        private void ConfirmRestart()
        {
            if (this.State == GameState.Playing)
            {
                this.Pause();
            }

            this.Confirm(
                GameConfiguration.Text(TextId.Pause_RestartConfirm),
                this.RestartRun
            );
        }

        /// <summary>Confirms exiting the application.</summary>
        private void ConfirmQuit() =>
            this.Confirm(
                GameConfiguration.Text(TextId.Menu_QuitConfirm),
                () =>
                {
                    this.Unfreeze();
                    Application.Quit();
                }
            );

        /// <summary>Starts a fresh run at the selected difficulty.</summary>
        private void RestartRun()
        {
            this.Abandon(GrimoirePage.Preparation);
            this.StartGame();
        }

        /// <summary>Opens help.</summary>
        /// <param name="origin">The origin.</param>
        private void OpenHelp(GrimoirePage origin)
        {
            this._returnPage = origin;
            this.Show(GrimoirePage.Help);
        }

        /// <summary>Computes confirm.</summary>
        /// <param name="message">The message.</param>
        /// <param name="action">The action.</param>
        private void Confirm(string message, Action action)
        {
            this._returnPage = this._page;
            this._confirmMessage = message;
            this._confirmAction = action;
            this.Show(GrimoirePage.Confirm);
        }

        /// <summary>Renders.</summary>
        private void Render()
        {
            if (this._page == GrimoirePage.Journal && this.IsLocalized)
            {
                this.RenderJournal();
                return;
            }

            this._pauseStatusLabel = null;
            bool pauseStatus =
                this.State == GameState.Paused
                && (!this._pauseBookPlaced || !this._pauseInside);
            if ((!this.IsLocalized || pauseStatus) && !this.IsHudPage)
            {
                this._hudView.gameObject.SetActive(true);
                this._hudView.Begin(this._highContrast, false, true);
                this._hudView.HudPanelAt(
                    0,
                    0,
                    GameConfiguration.Integer(SettingId.Ui_Render_Panel_Width),
                    GameConfiguration.Integer(SettingId.Ui_Render_Panel_Height)
                );
                string title = (!this.IsLocalized) switch
                {
                    true => GameConfiguration.Text(
                        TextId.Calibration_Realigning
                    ),
                    false when !this._pauseInside => GameConfiguration.Text(
                        TextId.Pause_Outside
                    ),
                    false => GameConfiguration.Text(TextId.Pause_Active),
                };
                string message = (!this.IsLocalized) switch
                {
                    true => GameConfiguration.Text(TextId.Calibration_Wait),
                    false when !this._pauseInside =>
                        this._pauseZone.ReturnMessage(this.Head()),
                    false => GameConfiguration.Text(TextId.Pause_FindSpace),
                };
                this._hudView.TextAt(
                    title,
                    new Rect(
                        0,
                        GameConfiguration.Integer(SettingId.Ui_Render_Title_Y),
                        GameConfiguration.Integer(
                            SettingId.Ui_Render_Title_Width
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Render_Title_Height
                        )
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Render_Title_FontSize
                    ),
                    true
                );
                this._pauseStatusLabel = this._hudView.TextAt(
                    message,
                    new Rect(
                        0,
                        GameConfiguration.Integer(
                            SettingId.Ui_Render_PauseStatus_Y
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Render_PauseStatus_Width
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Render_PauseStatus_Height
                        )
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Render_PauseStatus_FontSize
                    )
                );
                this.MarkHudDirty();
            }
            else if (!this.IsHudPage)
            {
                this._hudView.gameObject.SetActive(false);
            }

            this.Display.Begin(
                this._highContrast,
                !this._reducedMotion,
                this.IsHudPage
            );
            this._clockLabel = this._objectiveLabel = null;
            this._clockSecond = -1;
            switch (this._page)
            {
                case GrimoirePage.Home:
                    this.Home();
                    break;
                case GrimoirePage.Preparation:
                    this.Preparation();
                    break;
                case GrimoirePage.Launch:
                    this.Launch();
                    break;
                case GrimoirePage.Hint:
                    this.RenderSingleHint();
                    break;
                case GrimoirePage.Pause:
                    this.PausePage();
                    break;
                case GrimoirePage.Settings:
                    this.SettingsPage();
                    break;
                case GrimoirePage.Help:
                    this.HelpPage();
                    break;
                case GrimoirePage.Confirm:
                    this.ConfirmPage();
                    break;
                case GrimoirePage.Result:
                    this.ResultPage();
                    break;
            }

            this.MarkHudDirty();
        }

        /// <summary>Renders both leaves of the existing bound book.</summary>
        private void RenderJournal()
        {
            this._view.Begin(this._highContrast, !this._reducedMotion);
            Vector2 page = this._view.PageSize;
            EscapeMechanism station = this._escape.JournalEntry(
                this._journalPage
            );
            Rect footer = ScaleJournalRect(page, JournalButtons);
            Rect close = ScaleJournalRect(page, JournalClose);
            this._view.TextAt(
                station.Title,
                ScaleJournalRect(page, JournalHeading),
                JournalHeadingFont,
                true
            );
            this._view.EngravingAt(
                ScaleJournalRect(page, JournalArt),
                Illustration(station.Folio)
            );
            this._view.TextAt(
                GameConfiguration.Format(
                    TextId.Escape_Folio,
                    this._journalPage + 1,
                    this._escape.Total
                ),
                ScaleJournalRect(page, JournalNumber),
                JournalNotesFont,
                true
            );
            this._objectiveLabel = this._view.TextAt(
                this.CurrentObjective,
                ScaleJournalRect(page, JournalObjective),
                JournalNotesFont
            );
            if (station is AlchemyLab lab)
            {
                this._view.DrawRecipe(lab.Recipe);
            }
            else
            {
                string notes = station.JournalClues;
                this._view.TextAt(
                    GameConfiguration.Text(TextId.Escape_Method),
                    ScaleJournalRect(page, JournalMethod),
                    JournalNotesFont,
                    true
                );
                (float X, float Y, float W, float H) instructions =
                    string.IsNullOrEmpty(notes)
                        ? JournalFullInstructions
                        : JournalInstructions;
                this._view.TextAt(
                    station.Instructions,
                    ScaleJournalRect(page, instructions),
                    JournalNotesFont,
                    alignment: TextAnchor.MiddleLeft
                );
                if (!string.IsNullOrEmpty(notes))
                {
                    this._view.TextAt(
                        notes,
                        ScaleJournalRect(page, JournalNotes),
                        JournalNotesFont,
                        alignment: TextAnchor.MiddleLeft
                    );
                }
            }

            this.B(
                GameConfiguration.Text(TextId.Escape_CloseFolio),
                close.position,
                this.OpenHud,
                height: close.height,
                width: close.width
            );
            this.B(
                GameConfiguration.Text(TextId.Escape_Previous),
                ScaleJournalRect(page, JournalPrevious).position,
                () => this.TurnJournal(-1),
                enabled: this._journalPage > 0,
                height: footer.height,
                width: footer.width
            );
            this.B(
                GameConfiguration.Text(TextId.Escape_Next),
                footer.position,
                () => this.TurnJournal(1),
                enabled: this._journalPage + 1 < this._escape.Total,
                height: footer.height,
                width: footer.width
            );
            this.DrawRunActions();
        }

        /// <summary>Adds session controls below the journal's notes.</summary>
        private void DrawRunActions()
        {
            this.LeafButton(
                TextId.Menu_Settings,
                JournalSettings,
                this.OpenRunSettings
            );
            this.LeafButton(
                TextId.Pause_Restart,
                JournalRestart,
                this.ConfirmRestart
            );
        }

        /// <summary>Turns the physical page to the adjacent puzzle.</summary>
        /// <param name="direction">One page forward or backward.</param>
        private void TurnJournal(int direction)
        {
            this._journalPage += direction;
            this.Show(GrimoirePage.Journal, direction < 0, true);
        }

        /// <summary>Shows the entry action and a few gameplay tips.</summary>
        private void Home()
        {
            this.OpeningSpread(TextId.Menu_Title);
            this.LeafButton(
                TextId.Menu_Play,
                MenuAction,
                () => this.Show(GrimoirePage.Preparation),
                primary: true
            );
            this.LeafButton(
                TextId.Menu_Settings,
                MenuOptions,
                () => this.OpenSettings(GrimoirePage.Home)
            );
            this.LeafButton(TextId.Menu_Quit, MenuFooter, this.ConfirmQuit);
        }

        /// <summary>Lets a difficulty choice turn the physical page.</summary>
        private void Preparation()
        {
            this.OpeningSpread(TextId.Prepare_Title);
            int i = 0;
            foreach (Difficulty choice in Enum.GetValues(typeof(Difficulty)))
            {
                (float x, float y, float width, float height) = MenuDifficulty;
                Rect line = ScaleJournalRect(
                    this._view.PageSize,
                    (x, y - (DifficultySpacing * i++), width, height)
                );
                this.B(
                    DifficultyName(choice),
                    line.position,
                    () =>
                    {
                        this._difficulty = choice;
                        this.Show(GrimoirePage.Launch);
                    },
                    height: line.height,
                    width: line.width
                );
            }

            this.LeafButton(
                TextId.Menu_Back,
                MenuFooter,
                () => this.Show(GrimoirePage.Home, true)
            );
        }

        /// <summary>
        /// Shows the selected mode and the explicit start action.
        /// </summary>
        private void Launch()
        {
            this.OpeningSpread(TextId.Menu_Play);
            Vector2 page = this._view.PageSize;
            this._view.TextAt(
                DifficultyName(this._difficulty),
                ScaleJournalRect(page, MenuSelection),
                MenuBodyFont,
                true
            );
            this.LeafButton(
                TextId.Menu_Start,
                MenuAction,
                this.StartGame,
                primary: true,
                enabled: this.IsLocalized && ConfigurationReady
            );
            this._view.TextAt(
                this.PreparationStatus(),
                ScaleJournalRect(page, MenuStatus),
                MenuBodyFont
            );
            this.LeafButton(
                TextId.Menu_Back,
                MenuFooter,
                () => this.Show(GrimoirePage.Preparation, true)
            );
        }

        /// <summary>
        /// Typesets the shared left leaf and the current heading.
        /// </summary>
        /// <param name="heading">Localized heading of the right leaf.</param>
        private void OpeningSpread(TextId heading)
        {
            Vector2 page = this._view.PageSize;
            this._view.TextAt(
                GameConfiguration.Text(TextId.Menu_TipsTitle),
                ScaleJournalRect(page, MenuTipsTitle),
                MenuTitleFont,
                true
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Menu_Tips),
                ScaleJournalRect(page, MenuTips),
                MenuBodyFont,
                alignment: TextAnchor.MiddleLeft
            );
            this._view.TextAt(
                GameConfiguration.Text(heading),
                ScaleJournalRect(page, MenuRightTitle),
                MenuTitleFont,
                true
            );
        }

        /// <summary>Fits an opening-menu action to the right leaf.</summary>
        /// <param name="label">The localized button caption.</param>
        /// <param name="layout">
        /// Position and size relative to the spread.
        /// </param>
        /// <param name="click">The action selected by the hand.</param>
        /// <param name="primary">Whether to emphasize this action.</param>
        /// <param name="enabled">Whether the action is available.</param>
        private void LeafButton(
            TextId label,
            (float X, float Y, float W, float H) layout,
            Action click,
            bool primary = false,
            bool enabled = true
        )
        {
            Rect rect = ScaleJournalRect(this._view.PageSize, layout);
            this.B(
                GameConfiguration.Text(label),
                rect.position,
                click,
                primary,
                enabled,
                rect.height,
                rect.width
            );
        }

        /// <summary>Computes preparation status.</summary>
        /// <returns>The resulting string.</returns>
        private string PreparationStatus()
        {
            if (!ConfigurationReady)
            {
                return GameConfiguration.Text(
                    GameConfiguration.InitializationFailed
                        ? TextId.Configuration_Failed
                        : TextId.Configuration_Loading
                );
            }

            return GameConfiguration.Text(
                this.IsLocalized ? TextId.Prepare_Ready : TextId.Prepare_Realign
            );
        }

        /// <summary>
        /// Shows a single hint inside the book in smaller rooms.
        /// </summary>
        private void RenderSingleHint()
        {
            Vector2 page = this._view.PageSize;
            this._view.TextAt(
                string.IsNullOrEmpty(this._hint)
                    ? GameConfiguration.Text(TextId.Hud_NoHint)
                    : this._hint,
                ScaleJournalRect(page, JournalFullInstructions),
                JournalNotesFont
            );
            Rect close = ScaleJournalRect(page, JournalClose);
            this.B(
                GameConfiguration.Text(TextId.Escape_CloseFolio),
                close.position,
                this.OpenHud,
                height: close.height,
                width: close.width
            );
            this.DrawRunActions();
        }

        /// <summary>Pauses page.</summary>
        private void PausePage()
        {
            this._view.Heading(GameConfiguration.Text(TextId.Pause_Title));
            this._view.TextAt(
                this._localizationPause switch
                {
                    true => this.IsLocalized switch
                    {
                        true => GameConfiguration.Text(
                            TextId.Pause_Relocalized
                        ),
                        false => GameConfiguration.Text(
                            TextId.Pause_CalibrationLost
                        ),
                    },
                    false => GameConfiguration.Text(TextId.Pause_StayInside),
                },
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Relocalized_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Relocalized_Y),
                    GameConfiguration.Integer(
                        SettingId.Ui_Pause_Relocalized_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Pause_Relocalized_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Pause_Relocalized_FontSize
                )
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Pause_Elapsed),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Elapsed_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Elapsed_Y),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Elapsed_Width),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Elapsed_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Pause_Elapsed_FontSize)
            );
            this._clockLabel = this._view.TextAt(
                this.FormatTime(),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Clock_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Clock_Y),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Clock_Width),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Clock_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Pause_Clock_FontSize),
                true
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Resume),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Resume_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Resume_Y)
                ),
                this.Resume,
                true,
                this.CanResume
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Settings),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Settings_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Settings_Y)
                ),
                this.OpenRunSettings
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Quit),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Quit_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Quit_Y)
                ),
                this.ConfirmQuit
            );
            this.B(
                GameConfiguration.Text(TextId.Pause_Restart),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Restart_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Restart_Y)
                ),
                this.ConfirmRestart
            );
            this.B(
                GameConfiguration.Text(TextId.Pause_MainMenu),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_MainMenu_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_MainMenu_Y)
                ),
                () =>
                    this.Confirm(
                        GameConfiguration.Text(TextId.Pause_LeaveConfirm),
                        () => this.Abandon(GrimoirePage.Home)
                    )
            );
        }

        /// <summary>Computes settings page.</summary>
        private void SettingsPage()
        {
            this._view.Heading(GameConfiguration.Text(TextId.Menu_Settings));
            this.B(
                GameConfiguration.Text(TextId.Options_Audio),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Options_Audio_X),
                    GameConfiguration.Integer(SettingId.Ui_Options_Audio_Y)
                ),
                () =>
                {
                    this._audioSettings = true;
                    this.Render();
                },
                this._audioSettings
            );
            this.B(
                GameConfiguration.Text(TextId.Options_Interface),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Options_Interface_X),
                    GameConfiguration.Integer(SettingId.Ui_Options_Interface_Y)
                ),
                () =>
                {
                    this._audioSettings = false;
                    this.Render();
                },
                !this._audioSettings
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Back),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Options_Back_X),
                    GameConfiguration.Integer(SettingId.Ui_Options_Back_Y)
                ),
                () => this.Show(this._returnPage, true)
            );
            if (this._audioSettings)
            {
                this._view.TextAt(
                    GameConfiguration.Text(TextId.Options_Volume),
                    new Rect(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Volume_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Volume_Y
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Volume_Width
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Volume_Height
                        )
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_Volume_FontSize
                    ),
                    true
                );
                this._view.TextAt(
                    GameConfiguration.Format(
                        TextId.Options_Percent,
                        Mathf.RoundToInt(this._volume * UnitConstants.Percent)
                    ),
                    new Rect(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Percent_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Percent_Y
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Percent_Width
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Percent_Height
                        )
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_Percent_FontSize
                    ),
                    true
                );
                this.B(
                    GameConfiguration.Text(TextId.Options_Decrease),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Decrease_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Decrease_Y
                        )
                    ),
                    () =>
                        this.SetVolume(
                            this._volume
                                - GameConfiguration.Float(
                                    SettingId.Ui_Options_SetVolumeArg1
                                )
                        ),
                    false,
                    this._volume > 0f,
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_Decrease_Height
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_Decrease_Width
                    )
                );
                this.B(
                    GameConfiguration.Text(TextId.Options_Increase),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Increase_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_Increase_Y
                        )
                    ),
                    () =>
                        this.SetVolume(
                            this._volume
                                + GameConfiguration.Float(
                                    SettingId.Ui_Options_SetVolumeArg12
                                )
                        ),
                    false,
                    this._volume < 1f,
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_Increase_Height
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_Increase_Width
                    )
                );
            }
            else
            {
                this.B(
                    GameConfiguration.Format(
                        TextId.Options_HudSize,
                        this._uiScale
                    ),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_HudSize_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_HudSize_Y
                        )
                    ),
                    () =>
                    {
                        this._uiScale = (
                            this._uiScale
                            >= GameConfiguration.Float(
                                SettingId.Ui_Options_UiScale
                            )
                        ) switch
                        {
                            true => GameConfiguration.Float(
                                SettingId.Ui_Options_UiScale2
                            ),
                            false
                                when this._uiScale
                                    < GameConfiguration.Float(
                                        SettingId.Ui_Options_UiScale3
                                    ) => 1f,
                            false => GameConfiguration.Float(
                                SettingId.Ui_Options_UiScale4
                            ),
                        };
                        this.SavePreferences();
                        this.AttachHud();
                        this.Render();
                    },
                    false,
                    true,
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_HudSize_Height
                    )
                );
                this.B(
                    this._leftMenuHand
                        ? GameConfiguration.Text(TextId.Options_LeftHand)
                        : GameConfiguration.Text(TextId.Options_RightHand),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_LeftHand_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_LeftHand_Y
                        )
                    ),
                    () =>
                    {
                        this._leftMenuHand = !this._leftMenuHand;
                        this.SavePreferences();
                        this.Render();
                    },
                    false,
                    true,
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_LeftHand_Height
                    )
                );
                this.B(
                    this._highContrast
                        ? GameConfiguration.Text(TextId.Options_HighContrast)
                        : GameConfiguration.Text(TextId.Options_NormalContrast),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_HighContrast_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_HighContrast_Y
                        )
                    ),
                    () =>
                    {
                        this._highContrast = !this._highContrast;
                        this.SavePreferences();
                        this.Render();
                    },
                    false,
                    true,
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_HighContrast_Height
                    )
                );
                this.B(
                    this._reducedMotion
                        ? GameConfiguration.Text(TextId.Options_ReducedMotion)
                        : GameConfiguration.Text(TextId.Options_FullMotion),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_ReducedMotion_X
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Options_ReducedMotion_Y
                        )
                    ),
                    () =>
                    {
                        this._reducedMotion = !this._reducedMotion;
                        this.SavePreferences();
                        this.Render();
                    },
                    false,
                    true,
                    GameConfiguration.Integer(
                        SettingId.Ui_Options_ReducedMotion_Height
                    )
                );
            }
        }

        /// <summary>Computes help page.</summary>
        private void HelpPage()
        {
            this._view.Heading(GameConfiguration.Text(TextId.Menu_Help));
            this._view.TextAt(
                GameConfiguration.Text(TextId.Help_PauseGesture),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Help_PauseGesture_X),
                    GameConfiguration.Integer(SettingId.Ui_Help_PauseGesture_Y),
                    GameConfiguration.Integer(
                        SettingId.Ui_Help_PauseGesture_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Help_PauseGesture_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Help_PauseGesture_FontSize
                )
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Help_Select),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Help_Select_X),
                    GameConfiguration.Integer(SettingId.Ui_Help_Select_Y),
                    GameConfiguration.Integer(SettingId.Ui_Help_Select_Width),
                    GameConfiguration.Integer(SettingId.Ui_Help_Select_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Help_Select_FontSize),
                true
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Help_Controls),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Help_Controls_X),
                    GameConfiguration.Integer(SettingId.Ui_Help_Controls_Y),
                    GameConfiguration.Integer(SettingId.Ui_Help_Controls_Width),
                    GameConfiguration.Integer(SettingId.Ui_Help_Controls_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Help_Controls_FontSize)
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Back),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Help_Back_X),
                    GameConfiguration.Integer(SettingId.Ui_Help_Back_Y)
                ),
                () => this.Show(this._returnPage, true),
                true
            );
        }

        /// <summary>Computes confirm page.</summary>
        private void ConfirmPage()
        {
            this._view.Heading(GameConfiguration.Text(TextId.Confirm_Accept));
            this._view.TextAt(
                this._confirmMessage,
                new Rect(
                    GameConfiguration.Integer(
                        SettingId.Ui_Confirm_ConfirmMessage_X
                    ),
                    0,
                    GameConfiguration.Integer(
                        SettingId.Ui_Confirm_ConfirmMessage_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Confirm_ConfirmMessage_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Confirm_ConfirmMessage_FontSize
                )
            );
            this.B(
                GameConfiguration.Text(TextId.Confirm_Accept),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Confirm_Accept_X),
                    GameConfiguration.Integer(SettingId.Ui_Confirm_Accept_Y)
                ),
                () =>
                {
                    Action action = this._confirmAction;
                    this._confirmAction = null;
                    action?.Invoke();
                },
                true
            );
            this.B(
                GameConfiguration.Text(TextId.Confirm_Cancel),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Confirm_Cancel_X),
                    GameConfiguration.Integer(SettingId.Ui_Confirm_Cancel_Y)
                ),
                () =>
                {
                    this._confirmAction = null;
                    this.Show(this._returnPage, true);
                }
            );
        }

        /// <summary>Computes result page.</summary>
        private void ResultPage()
        {
            this._view.Heading(
                this.State == GameState.Won
                    ? GameConfiguration.Text(TextId.Result_Win)
                    : GameConfiguration.Text(TextId.Result_Lose)
            );
            this._view.TextAt(
                this._resultReason,
                new Rect(
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_ResultReason_X
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_ResultReason_Y
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_ResultReason_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_ResultReason_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Result_ResultReason_FontSize
                )
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Pause_Elapsed),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Result_Elapsed_X),
                    GameConfiguration.Integer(SettingId.Ui_Result_Elapsed_Y),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_Elapsed_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_Elapsed_Height
                    )
                ),
                GameConfiguration.Integer(SettingId.Ui_Result_Elapsed_FontSize)
            );
            this._view.TextAt(
                this.FormatTime(),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Result_Clock_X),
                    GameConfiguration.Integer(SettingId.Ui_Result_Clock_Y),
                    GameConfiguration.Integer(SettingId.Ui_Result_Clock_Width),
                    GameConfiguration.Integer(SettingId.Ui_Result_Clock_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Result_Clock_FontSize),
                true
            );
            this._view.TextAt(
                DifficultyName(this._difficulty),
                new Rect(
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_DifficultyName_X
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_DifficultyName_Y
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_DifficultyName_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Result_DifficultyName_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Result_DifficultyName_FontSize
                ),
                true
            );
            this._view.TextAt(
                GameConfiguration.Format(
                    TextId.Result_Hints,
                    this._revealedHints
                )
                    + (this._total >= 0) switch
                    {
                        true => GameConfiguration.Format(
                            TextId.Result_Puzzles,
                            this._solved,
                            this._total
                        ),
                        false => string.Empty,
                    },
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Result_Hints_X),
                    GameConfiguration.Integer(SettingId.Ui_Result_Hints_Y),
                    GameConfiguration.Integer(SettingId.Ui_Result_Hints_Width),
                    GameConfiguration.Integer(SettingId.Ui_Result_Hints_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Result_Hints_FontSize)
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Replay),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Result_Replay_X),
                    GameConfiguration.Integer(SettingId.Ui_Result_Replay_Y)
                ),
                () => this.Abandon(GrimoirePage.Preparation),
                true
            );
            this.B(
                GameConfiguration.Text(TextId.Pause_MainMenu),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Result_MainMenu_X),
                    GameConfiguration.Integer(SettingId.Ui_Result_MainMenu_Y)
                ),
                () => this.Abandon(GrimoirePage.Home)
            );
        }

        /// <summary>
        /// Adds a grimoire button with its click sound and callback.
        /// </summary>
        /// <param name="label">The label.</param>
        /// <param name="position">The button center on the page.</param>
        /// <param name="action">The action.</param>
        /// <param name="primary">Whether to use primary.</param>
        /// <param name="enabled">Whether the feature is enabled.</param>
        /// <param name="height">The height.</param>
        /// <param name="width">The width.</param>
        private void B(
            string label,
            Vector2 position,
            Action action,
            bool primary = false,
            bool enabled = true,
            float height = GrimoireControllerConstants.BValue,
            float width = GrimoireControllerConstants.BValue2
        )
        {
            void Click()
            {
                if (this._uiAudio && this._click)
                {
                    this._uiAudio.PlayOneShot(
                        this._click,
                        GameConfiguration.Float(SettingId.Ui_B_PlayOneShotArg2)
                    );
                }

                action();
            }

            if (this._page is GrimoirePage.Journal or GrimoirePage.Hint)
            {
                if (enabled)
                {
                    this._view.PaperButton(
                        label,
                        new Rect(position, new Vector2(width, height)),
                        Click
                    );
                }

                return;
            }

            this._view.ButtonAt(
                label,
                position,
                Click,
                primary,
                enabled,
                width,
                height
            );
        }

        /// <summary>Formats time.</summary>
        /// <returns>The resulting string.</returns>
        private string FormatTime()
        {
            int seconds = (int)Math.Max(0, this._elapsed);
            return GameConfiguration.Format(
                TextId.Hud_TimeFormat,
                seconds / UnitConstants.SecondsPerMinute,
                seconds % UnitConstants.SecondsPerMinute
            );
        }

        /// <summary>Applies the saved preferences to this session.</summary>
        private void ReadPreferences()
        {
            GrimoirePreferences preferences = GrimoirePreferences.Read();
            this._volume = preferences.Volume;
            this._uiScale = preferences.Scale;
            this._leftMenuHand = preferences.LeftHand;
            this._highContrast = preferences.HighContrast;
            this._reducedMotion = preferences.ReducedMotion;
            AudioListener.volume = preferences.Volume;
        }

        /// <summary>Persists the currently visible menu choices.</summary>
        private void SavePreferences() =>
            new GrimoirePreferences(
                this._volume,
                this._uiScale,
                this._leftMenuHand,
                this._highContrast,
                this._reducedMotion
            ).Save();

        /// <summary>Sets volume.</summary>
        /// <param name="value">The value.</param>
        private void SetVolume(float value)
        {
            this._volume = Mathf.Clamp01(value);
            AudioListener.volume = this._volume;
            this.SavePreferences();
            this.Render();
        }

        /// <summary>Prepares audio.</summary>
        private void PrepareAudio()
        {
            this._uiAudio = this.gameObject.AddComponent<AudioSource>();
            this._uiAudio.spatialBlend = 0f;
            this._uiAudio.playOnAwake = false;
            this._uiAudio.ignoreListenerPause = true;
            int rate = GameConfiguration.Integer(SettingId.Ui_Audio_Rate);
            float[] samples = new float[
                GameConfiguration.Integer(SettingId.Ui_Audio_Samples)
            ];
            float frequency =
                GameConfiguration.Float(SettingId.Ui_Audio_SamplesI)
                * Mathf.PI
                * GameConfiguration.Float(SettingId.Ui_Audio_SamplesI2);
            float damping = GameConfiguration.Float(
                SettingId.Ui_Audio_SamplesI3
            );
            float gain = GameConfiguration.Float(SettingId.Ui_Audio_SamplesI4);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                samples[i] =
                    Mathf.Sin(frequency * t) * Mathf.Exp(-t * damping) * gain;
            }

            this._click = AudioClip.Create(
                GameConfiguration.Text(TextId.Book_TapSound),
                samples.Length,
                1,
                rate,
                false
            );
            this._click.SetData(samples, 0);
        }

        /// <summary>
        /// Handles the player's tracked hand gestures during gameplay and
        /// pause.
        /// </summary>
        /// <param name="head">The head.</param>
        private void PollHandGestures(Transform head)
        {
#if UNITY_EDITOR
            if (this._desktop != null && head)
            {
                this._desktop.Poll(
                    this.InteractablePage()
                        ?? this.FolioPage(this._desktop.Primary, head),
                    this.State == GameState.Playing
                );
                this.HandleHands(
                    head,
                    this._desktop.Primary,
                    this._desktop.Secondary,
                    true
                );
                return;
            }
#endif
            if (this._handInput && head)
            {
                this._handInput.Poll(
                    this._leftMenuHand,
                    head,
                    HandFinger.Middle,
                    GameConfiguration.Float(SettingId.Ui_Update_PollArg4),
                    this._menuGrab.Busy
                );
                if (this._hintHandInput)
                {
                    this._hintHandInput.Poll(
                        !this._leftMenuHand,
                        head,
                        HandFinger.Middle,
                        GameConfiguration.Float(SettingId.Ui_Update_PollArg4),
                        this._hintGrab.Busy
                    );
                }

                this.HandleHands(
                    head,
                    this._handInput,
                    this._hintHandInput ? this._hintHandInput : null,
                    false
                );
            }
        }

        /// <summary>
        /// Processes the same hand observations in both previews.
        /// </summary>
        /// <param name="head">The first-person viewpoint.</param>
        /// <param name="primary">The menu and primary hand sample.</param>
        /// <param name="secondary">The second hand sample.</param>
        /// <param name="pauseShortcut">
        /// Whether a pause command may resume.
        /// </param>
        private void HandleHands(
            Transform head,
            IGameHand primary,
            IGameHand secondary,
            bool pauseShortcut
        )
        {
            this.PollInteractions(head, primary, secondary);
            this.HandleGameplayGestures(primary, secondary, pauseShortcut);
            if (this.State == GameState.Paused)
            {
                this.UpdatePause(head);
            }
        }

        /// <summary>Routes both hands to UI or physical items.</summary>
        /// <param name="head">The tracked headset transform.</param>
        /// <param name="primary">The menu and primary hand sample.</param>
        /// <param name="secondary">The second hand sample.</param>
        private void PollInteractions(
            Transform head,
            IGameHand primary,
            IGameHand secondary
        )
        {
            RectTransform page = this.InteractablePage();
            bool playing = this.State == GameState.Playing;
            RectTransform primaryPage = page;
            RectTransform secondaryPage = page;
            if (playing && !page)
            {
                primaryPage =
                    this._menuPointer.PinnedPage
                    ?? this.FolioPage(primary, head);
                secondaryPage =
                    this._hintPointer.PinnedPage
                    ?? this.FolioPage(secondary, head);
            }

            this._menuPointer.Poll(
                primary,
                this._menuGrab.Busy ? null : primaryPage,
                head
            );
            this._hintPointer.Poll(
                secondary,
                this._hintGrab.Busy ? null : secondaryPage,
                head
            );
            this._view.SetHandInteraction(
                this._menuPointer.IsInteracting
                    || this._hintPointer.IsInteracting
            );
            if (this.State != GameState.Playing)
            {
                PreviewBookRay(primary, this._menuGrab, this._menuPointer);
                PreviewBookRay(secondary, this._hintGrab, this._hintPointer);
                return;
            }

            HandGrabInput.Poll(
                primary,
                this._menuGrab,
                this._hintGrab.Held,
                this._leftMenuHand,
                this._menuPointer
            );
            HandGrabInput.Poll(
                secondary,
                this._hintGrab,
                this._menuGrab.Held,
                !this._leftMenuHand,
                this._hintPointer
            );
            this._menuGrab.UpdateSupport();
            this._hintGrab.UpdateSupport();
        }

        /// <summary>Restores each stationary book for the next run.</summary>
        private void ResetFolios()
        {
            if (this._folios == null)
            {
                return;
            }

            foreach (PuzzleFolio folio in this._folios)
            {
                folio.ResetBook(this._highContrast, this._reducedMotion);
            }
        }

        /// <summary>Removes the station books when a run ends.</summary>
        private void HideFolios()
        {
            if (this._folios == null)
            {
                return;
            }

            foreach (PuzzleFolio folio in this._folios)
            {
                folio.gameObject.SetActive(false);
            }
        }

        /// <summary>Finds the reachable station book for this hand.</summary>
        /// <param name="hand">The hand currently reading the page.</param>
        /// <param name="head">The first-person viewpoint.</param>
        /// <returns>The best reachable page, if any.</returns>
        private RectTransform FolioPage(IGameHand hand, Transform head)
        {
            if (
                this.State != GameState.Playing
                || this._folios == null
                || hand == null
                || !hand.Tracked
            )
            {
                return null;
            }

            RectTransform page = null;
            float best = float.PositiveInfinity;
            foreach (PuzzleFolio folio in this._folios)
            {
                float distance = folio.Score(hand, head);
                if (distance < best)
                {
                    best = distance;
                    page = folio.Page;
                }
            }

            return page;
        }

        /// <summary>Returns the page when it accepts interaction.</summary>
        /// <returns>The interactive page or null.</returns>
        private RectTransform InteractablePage() =>
            this._view.IsVisible && !this._prop.IsTurningPage && !this.IsHudPage
                ? this._view.CurrentPage
                : null;

        /// <summary>Moves held items during the physics update.</summary>
        private void FixedUpdate()
        {
            this._menuGrab.Move();
            this._hintGrab.Move();
        }

        /// <summary>
        /// Handles the pause gesture from either hand.
        /// </summary>
        /// <param name="primary">The menu and primary hand sample.</param>
        /// <param name="secondary">The second hand sample.</param>
        /// <param name="pauseShortcut">
        /// Whether a pause command may resume.
        /// </param>
        private void HandleGameplayGestures(
            IGameHand primary,
            IGameHand secondary,
            bool pauseShortcut
        )
        {
            if (this.State == GameState.Playing)
            {
                bool menuGesture =
                    primary.MenuPinched || secondary?.MenuPinched == true;
                if (menuGesture)
                {
                    this.Pause(false);
                }
            }
            else if (
                this.State == GameState.Paused
                && (pauseShortcut || !this._pauseBookPlaced)
                && (primary.MenuPinched || secondary?.MenuPinched == true)
                && this.CanResume
            )
            {
                this.Resume();
            }
        }
    }
}
