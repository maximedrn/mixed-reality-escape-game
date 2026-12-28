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
    using Project.Spatial.Infrastructure;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Session navigation, player-relative placement and actual game data for
    /// the grimoire.
    /// </summary>
    public sealed class GrimoireController : MonoBehaviour
    {
        private readonly GrimoireHeartGraphic[] _hearts =
            new GrimoireHeartGraphic[GrimoireControllerConstants.HeartsHearts];

        private readonly GrimoirePauseZone _pauseZone = new();
        private readonly GrimoirePointerController _menuPointer = new();
        private readonly GrimoirePointerController _hintPointer = new();
        private readonly HandItemController _menuGrab = new();
        private readonly HandItemController _hintGrab = new();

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

        private GameSession _session;
        private GrimoirePage _page;
        private GrimoirePage _returnPage;
        private Action _confirmAction;
        private string _confirmMessage;
        private Difficulty _difficulty = Difficulty.Normal;
        private double _elapsed;
        private int _revealedHints;
        private string _objective = string.Empty;
        private string _hint = string.Empty;
        private string _health = string.Empty;
        private string _threat = string.Empty;
        private float _healthFraction = -1f;
        private float _threatFraction = -1f;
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
        private TMP_Text _healthLabel;
        private TMP_Text _threatLabel;
        private Image _threatMeter;
        private int _clockSecond = -1;
        private AudioSource _uiAudio;
        private AudioClip _click;
        private bool _pauseBookPlaced;
        private bool _pauseInside = true;
        private float _nextPausePlacement;
        private TMP_Text _pauseStatusLabel;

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

        /// <summary>Gets the HUD gold.</summary>
        private static Color HudGold =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_HudGold_R),
                GameConfiguration.Float(SettingId.Ui_Colors_HudGold_G),
                GameConfiguration.Float(SettingId.Ui_Colors_HudGold_B)
            );

        /// <summary>
        /// Gets a value indicating whether configuration ready.
        /// </summary>
        private static bool ConfigurationReady =>
            Application.isEditor || GameConfiguration.DatabaseReady;

        /// <summary>Gets a value indicating whether HUD page.</summary>
        private bool IsHudPage =>
            this._page is GrimoirePage.Hud or GrimoirePage.Hint;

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

            if (this._page == GrimoirePage.Hint)
            {
                this.OpenHud();
                return;
            }

            if (this._page != GrimoirePage.Hud)
            {
                return;
            }

            if (!this._hintRevealed && !string.IsNullOrEmpty(this._hint))
            {
                this._hintRevealed = true;
                this._revealedHints++;
                this.WhenHintRevealed?.Invoke();
            }

            this.Show(GrimoirePage.Hint);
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

            this._elapsed = 0;
            this._revealedHints = 0;
            this._hintRevealed = false;
            this._localizationPause = false;
            this._resultReason = string.Empty;
            this._solved = this._total = -1;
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
            this._resultReason = reason ?? string.Empty;
            this._solved = solvedPuzzles;
            this._total = totalPuzzles;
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
            if (this.Display && this.Display.IsVisible)
            {
                if (this._page == GrimoirePage.Hud && this._objectiveLabel)
                {
                    this._objectiveLabel.text = this.CurrentObjective;
                }
                else if (this._page == GrimoirePage.Hint)
                {
                    this.OpenHud();
                }

                this.MarkHudDirty();
            }
        }

        /// <summary>Sets player status.</summary>
        /// <param name="healthOrLives">The health or lives.</param>
        /// <param name="monsterThreat">The monster threat.</param>
        public void SetPlayerStatus(string healthOrLives, string monsterThreat)
        {
            this._health = healthOrLives ?? string.Empty;
            this._threat = monsterThreat ?? string.Empty;
            this.RefreshVitals();
        }

        /// <summary>
        /// Updates real, normalized health and threat values supplied by
        /// gameplay.
        /// </summary>
        /// <param name="healthValue">The health value.</param>
        /// <param name="threatValue">The threat value.</param>
        /// <param name="lives">The lives.</param>
        public void SetPlayerVitals(
            float? healthValue,
            float? threatValue,
            int? lives = null
        )
        {
            this._healthFraction = healthValue.HasValue
                ? Mathf.Clamp01(healthValue.Value)
                : -1f;
            this._threatFraction = threatValue.HasValue
                ? Mathf.Clamp01(threatValue.Value)
                : -1f;
            this._health = lives.HasValue switch
            {
                true => GameConfiguration.Format(TextId.Hud_Lives, lives.Value),
                false when this._healthFraction >= 0f =>
                    GameConfiguration.Format(
                        TextId.Hud_Health,
                        Mathf.RoundToInt(
                            this._healthFraction * UnitConstants.Percent
                        )
                    ),
                false => string.Empty,
            };
            this._threat = (this._threatFraction >= 0f) switch
            {
                true => GameConfiguration.Format(
                    TextId.Hud_Threat,
                    Mathf.RoundToInt(
                        this._threatFraction * UnitConstants.Percent
                    )
                ),
                false => string.Empty,
            };
            this.RefreshVitals();
        }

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

        /// <summary>Passes a hand sample to the item controller.</summary>
        /// <param name="input">The hand observation.</param>
        /// <param name="grab">The item controller for that hand.</param>
        /// <param name="other">The body held by the opposite hand.</param>
        private static void PollGrab(
            GrimoireHandInput input,
            HandItemController grab,
            Rigidbody other
        )
        {
            if (!input || input.MenuPinched)
            {
                grab.Cancel();
                return;
            }

            Vector3 pinch = Vector3.Lerp(
                input.IndexTip,
                input.ThumbTip,
                UnitConstants.Half
            );
            Vector3 center = input.Gesture switch
            {
                HandGesture.PinchIndex => pinch,
                HandGesture.Point => input.IndexTip,
                _ => input.Wrist.position,
            };
            grab.Poll(
                input.Tracked,
                input.Gesture,
                input.Wrist,
                center,
                input.Velocity,
                other
            );
        }

        /// <summary>
        /// Starts the grimoire controller after initialization.
        /// </summary>
        private void Start()
        {
            this.ReadPreferences();
            this._prop.Bind(this._alignment);
            this.AttachHud();
            QuestInteractionSource.DisableGameInteractions();

            this.PrepareAudio();
            this._lastLocalized = this.IsLocalized;
            this._lastConfigurationReady = ConfigurationReady;
            this._lastConfigurationFailed =
                GameConfiguration.InitializationFailed;
            this.Show(GrimoirePage.Home);
        }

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
            this.PollHandGestures(head);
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

        /// <summary>Refreshes vitals.</summary>
        private void RefreshVitals()
        {
            if (!this._hudView || !this._hudView.IsVisible || !this.IsHudPage)
            {
                return;
            }

            if (this._healthLabel)
            {
                this._healthLabel.text = string.IsNullOrEmpty(this._health)
                    ? GameConfiguration.Text(TextId.Hud_HealthUnavailable)
                    : this._health;
            }

            if (this._threatLabel)
            {
                this._threatLabel.text = (
                    !DifficultyProfile.AllowsMonster((int)this._difficulty)
                ) switch
                {
                    true => GameConfiguration.Text(TextId.Hud_Peaceful),
                    false when string.IsNullOrEmpty(this._threat) =>
                        GameConfiguration.Text(TextId.Hud_ThreatUnavailable),
                    false => this._threat,
                };
            }

            int remaining = Mathf.CeilToInt(
                Mathf.Clamp01(this._healthFraction) * this._hearts.Length
            );
            for (int i = 0; i < this._hearts.Length; i++)
            {
                if (!this._hearts[i])
                {
                    continue;
                }

                this._hearts[i]
                    .gameObject.SetActive(this._healthFraction >= 0f);
                this._hearts[i].SetFilled(i < remaining);
            }

            float setMeterInput = !DifficultyProfile.AllowsMonster(
                (int)this._difficulty
            )
                ? -1f
                : this._threatFraction;
            GrimoireView.SetMeter(this._threatMeter, setMeterInput);
            this.MarkHudDirty();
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
                this.WhenSessionStateChanged?.Invoke(GameState.Ready);
            }

            this._objective =
                this._hint =
                this._health =
                this._threat =
                    string.Empty;
            this._healthFraction = this._threatFraction = -1f;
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
        private void Show(GrimoirePage next, bool reverse = false)
        {
            if (this._deathOverlay && this._deathOverlay.gameObject.activeSelf)
            {
                this._deathOverlay.Hide();
            }

            bool changed = this._page != next;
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
            this._hudView.gameObject.SetActive(
                this.IsHudPage || !this.IsLocalized
            );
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
            this._clockLabel =
                this._objectiveLabel =
                this._healthLabel =
                this._threatLabel =
                    null;
            Array.Clear(this._hearts, 0, this._hearts.Length);
            this._threatMeter = null;
            this._clockSecond = -1;
            switch (this._page)
            {
                case GrimoirePage.Home:
                    this.Home();
                    break;
                case GrimoirePage.Preparation:
                    this.Preparation();
                    break;
                case GrimoirePage.Hud:
                case GrimoirePage.Hint:
                    this.Hud();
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

        /// <summary>Computes home.</summary>
        private void Home()
        {
            this._view.Heading(
                GameConfiguration.Text(TextId.Menu_Title),
                GameConfiguration.Text(TextId.Menu_Subtitle)
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Menu_Intro),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Home_Intro_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_Intro_Y),
                    GameConfiguration.Integer(SettingId.Ui_Home_Intro_Width),
                    GameConfiguration.Integer(SettingId.Ui_Home_Intro_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Home_Intro_FontSize)
            );
            this._view.TextAt(
                this.IsLocalized
                    ? GameConfiguration.Text(TextId.Calibration_Aligned)
                    : GameConfiguration.Text(TextId.Calibration_Scanning),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Home_Aligned_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_Aligned_Y),
                    GameConfiguration.Integer(SettingId.Ui_Home_Aligned_Width),
                    GameConfiguration.Integer(SettingId.Ui_Home_Aligned_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Home_Aligned_FontSize),
                true
            );
            this._view.TextAt(
                GameConfiguration.Text(TextId.Menu_SelectHint),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Home_SelectHint_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_SelectHint_Y),
                    GameConfiguration.Integer(
                        SettingId.Ui_Home_SelectHint_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Home_SelectHint_Height
                    )
                ),
                GameConfiguration.Integer(SettingId.Ui_Home_SelectHint_FontSize)
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Play),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Home_Play_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_Play_Y)
                ),
                () => this.Show(GrimoirePage.Preparation),
                true
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Settings),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Home_Settings_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_Settings_Y)
                ),
                () => this.OpenSettings(GrimoirePage.Home)
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Help),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Home_Help_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_Help_Y)
                ),
                () => this.OpenHelp(GrimoirePage.Home)
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Quit),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Home_Quit_X),
                    GameConfiguration.Integer(SettingId.Ui_Home_Quit_Y)
                ),
                () =>
                    this.Confirm(
                        GameConfiguration.Text(TextId.Menu_QuitConfirm),
                        () =>
                        {
                            this.Unfreeze();
                            Application.Quit();
                        }
                    )
            );
        }

        /// <summary>Computes preparation.</summary>
        private void Preparation()
        {
            this._view.TextAt(
                GameConfiguration.Text(TextId.Prepare_Title),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Title_X),
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Title_Y),
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Title_Width),
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Title_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Prepare_Title_FontSize),
                true
            );
            for (
                int i = 0;
                i
                    < GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyCount
                    );
                i++
            )
            {
                Difficulty choice = (Difficulty)i;
                float bInput =
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyButton_Y
                    )
                    - (
                        i
                        * GameConfiguration.Integer(
                            SettingId.Ui_Prepare_DifficultyButton_Y2
                        )
                    );
                this.B(
                    DifficultyName(choice),
                    new Vector2(
                        GameConfiguration.Integer(
                            SettingId.Ui_Prepare_DifficultyButton_X
                        ),
                        bInput
                    ),
                    () =>
                    {
                        this._difficulty = choice;
                        this.Render();
                    },
                    choice == this._difficulty,
                    true,
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyButton_Height
                    )
                );
            }

            this._view.TextAt(
                DifficultyName(this._difficulty),
                new Rect(
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyName_X
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyName_Y
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyName_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyName_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Prepare_DifficultyName_FontSize
                ),
                true
            );
            this._view.TextAt(
                this.DifficultyDescription(),
                new Rect(
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyDescription_X
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyDescription_Y
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyDescription_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_DifficultyDescription_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Prepare_DifficultyDescription_FontSize
                )
            );
            this._view.TextAt(
                this.PreparationStatus(),
                new Rect(
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_CalibrationStatus_X
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_CalibrationStatus_Y
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_CalibrationStatus_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Prepare_CalibrationStatus_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Prepare_CalibrationStatus_FontSize
                ),
                true
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Start),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Start_X),
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Start_Y)
                ),
                this.StartGame,
                true,
                this.IsLocalized && ConfigurationReady
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Back),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Back_X),
                    GameConfiguration.Integer(SettingId.Ui_Prepare_Back_Y)
                ),
                () => this.Show(GrimoirePage.Home, true)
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

        /// <summary>Computes HUD.</summary>
        private void Hud()
        {
            this.Display.HudPanelAt(
                0,
                GameConfiguration.Integer(SettingId.Ui_Hud_ObjectivePanel_Y),
                GameConfiguration.Integer(
                    SettingId.Ui_Hud_ObjectivePanel_Width
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Hud_ObjectivePanel_Height
                )
            );
            this.Display.TextAt(
                GameConfiguration.Format(
                    TextId.Hud_Objective,
                    DifficultyName(this._difficulty)
                ),
                new Rect(
                    0,
                    GameConfiguration.Integer(
                        SettingId.Ui_Hud_ObjectiveTitle_Y
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Hud_ObjectiveTitle_Width
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Hud_ObjectiveTitle_Height
                    )
                ),
                GameConfiguration.Integer(
                    SettingId.Ui_Hud_ObjectiveTitle_FontSize
                ),
                true,
                HudGold
            );
            this._objectiveLabel = this.Display.TextAt(
                this.CurrentObjective,
                new Rect(
                    0,
                    GameConfiguration.Integer(SettingId.Ui_Hud_Objective_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Objective_Width),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Objective_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Hud_Objective_FontSize)
            );

            this.Display.HudPanelAt(
                0,
                GameConfiguration.Integer(SettingId.Ui_Hud_StatusPanel_Y),
                GameConfiguration.Integer(SettingId.Ui_Hud_StatusPanel_Width),
                GameConfiguration.Integer(SettingId.Ui_Hud_StatusPanel_Height)
            );
            this.Display.TextAt(
                GameConfiguration.Text(TextId.Hud_Time),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Hud_Time_X),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Time_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Time_Width),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Time_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Hud_Time_FontSize),
                true,
                HudGold
            );
            this._clockLabel = this.Display.TextAt(
                this.FormatTime(),
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Hud_Clock_X),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Clock_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Clock_Width),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Clock_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Hud_Clock_FontSize),
                true
            );
            for (int i = 0; i < this._hearts.Length; i++)
            {
                this._hearts[i] = this.Display.HeartAt(
                    (i - 1)
                        * GameConfiguration.Float(
                            SettingId.Ui_Hud_Hearts_Spacing
                        ),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Hearts_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Hearts_Size)
                );
            }

            this._healthLabel = this.Display.TextAt(
                string.Empty,
                new Rect(
                    0,
                    GameConfiguration.Integer(SettingId.Ui_Hud_Health_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Health_Width),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Health_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Hud_Health_FontSize)
            );
            this._threatLabel = this.Display.TextAt(
                string.Empty,
                new Rect(
                    GameConfiguration.Integer(SettingId.Ui_Hud_Threat_X),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Threat_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Threat_Width),
                    GameConfiguration.Integer(SettingId.Ui_Hud_Threat_Height)
                ),
                GameConfiguration.Integer(SettingId.Ui_Hud_Threat_FontSize)
            );
            this._threatMeter = this.Display.MeterAt(
                GameConfiguration.Integer(SettingId.Ui_Hud_ThreatMeter_X),
                GameConfiguration.Integer(SettingId.Ui_Hud_ThreatMeter_Y),
                new Color(
                    GameConfiguration.Float(SettingId.Ui_Hud_ThreatMeter_R),
                    GameConfiguration.Float(SettingId.Ui_Hud_ThreatMeter_G),
                    GameConfiguration.Float(SettingId.Ui_Hud_ThreatMeter_B)
                ),
                GameConfiguration.Integer(SettingId.Ui_Hud_ThreatMeter_Width),
                GameConfiguration.Integer(SettingId.Ui_Hud_ThreatMeter_Height)
            );
            this.RefreshVitals();
            if (this._page == GrimoirePage.Hint)
            {
                this.Display.HudPanelAt(
                    0,
                    GameConfiguration.Integer(SettingId.Ui_Hud_HintPanel_Y),
                    GameConfiguration.Integer(SettingId.Ui_Hud_HintPanel_Width),
                    GameConfiguration.Integer(SettingId.Ui_Hud_HintPanel_Height)
                );
                this.Display.TextAt(
                    string.IsNullOrEmpty(this._hint)
                        ? GameConfiguration.Text(TextId.Hud_NoHint)
                        : this._hint,
                    new Rect(
                        0,
                        GameConfiguration.Integer(SettingId.Ui_Hud_NoHint_Y),
                        GameConfiguration.Integer(
                            SettingId.Ui_Hud_NoHint_Width
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Hud_NoHint_Height
                        )
                    ),
                    GameConfiguration.Integer(SettingId.Ui_Hud_NoHint_FontSize)
                );
            }
            else
            {
                string pauseHand = this._leftMenuHand
                    ? GameConfiguration.Text(TextId.Hud_Left)
                    : GameConfiguration.Text(TextId.Hud_Right);
                string hintHand = this._leftMenuHand
                    ? GameConfiguration.Text(TextId.Hud_Right)
                    : GameConfiguration.Text(TextId.Hud_Left);
                this.Display.TextAt(
                    GameConfiguration.Format(
                        TextId.Hud_Gestures,
                        pauseHand,
                        hintHand
                    ),
                    new Rect(
                        0,
                        GameConfiguration.Integer(SettingId.Ui_Hud_Gestures_Y),
                        GameConfiguration.Integer(
                            SettingId.Ui_Hud_Gestures_Width
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_Hud_Gestures_Height
                        )
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_Hud_Gestures_FontSize
                    ),
                    color: HudGold
                );
            }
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
                () => this.OpenSettings(GrimoirePage.Pause)
            );
            this.B(
                GameConfiguration.Text(TextId.Menu_Help),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Help_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Help_Y)
                ),
                () => this.OpenHelp(GrimoirePage.Pause)
            );
            this.B(
                GameConfiguration.Text(TextId.Pause_Restart),
                new Vector2(
                    GameConfiguration.Integer(SettingId.Ui_Pause_Restart_X),
                    GameConfiguration.Integer(SettingId.Ui_Pause_Restart_Y)
                ),
                () =>
                    this.Confirm(
                        GameConfiguration.Text(TextId.Pause_RestartConfirm),
                        () => this.Abandon(GrimoirePage.Preparation)
                    )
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
            this._view.ButtonAt(
                label,
                position,
                () =>
                {
                    if (this._uiAudio && this._click)
                    {
                        this._uiAudio.PlayOneShot(
                            this._click,
                            GameConfiguration.Float(
                                SettingId.Ui_B_PlayOneShotArg2
                            )
                        );
                    }

                    action();
                },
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

        /// <summary>Computes difficulty description.</summary>
        /// <returns>The resulting string.</returns>
        private string DifficultyDescription() =>
            this._difficulty switch
            {
                Difficulty.Peaceful => GameConfiguration.Text(
                    TextId.Difficulty_Peaceful_Description
                ),
                Difficulty.Easy => GameConfiguration.Text(
                    TextId.Difficulty_Easy_Description
                ),
                Difficulty.Normal => GameConfiguration.Text(
                    TextId.Difficulty_Normal_Description
                ),
                Difficulty.Hard => GameConfiguration.Text(
                    TextId.Difficulty_Hard_Description
                ),
                _ => GameConfiguration.Text(
                    TextId.Difficulty_Hardcore_Description
                ),
            };

        /// <summary>Reads preferences.</summary>
        private void ReadPreferences()
        {
            this._volume = Mathf.Clamp01(
                PlayerPrefs.GetFloat(
                    GrimoireControllerConstants.TohannicUIVolume,
                    GameConfiguration.Float(SettingId.Ui_Preferences_Volume)
                )
            );
            AudioListener.volume = this._volume;
            this._uiScale = Mathf.Clamp(
                PlayerPrefs.GetFloat(
                    GrimoireControllerConstants.TohannicUIScale,
                    GameConfiguration.Float(SettingId.Ui_Preferences_HudScale)
                ),
                GameConfiguration.Float(SettingId.Ui_Preferences_UiScale),
                GameConfiguration.Float(SettingId.Ui_Preferences_UiScale2)
            );
            this._leftMenuHand =
                PlayerPrefs.GetInt(
                    GrimoireControllerConstants.TohannicUILeftHand,
                    GameConfiguration.Integer(SettingId.Ui_Preferences_LeftHand)
                ) != 0;
            this._highContrast =
                PlayerPrefs.GetInt(
                    GrimoireControllerConstants.TohannicUIContrast,
                    GameConfiguration.Integer(
                        SettingId.Ui_Preferences_HighContrast
                    )
                ) != 0;
            this._reducedMotion =
                PlayerPrefs.GetInt(
                    GrimoireControllerConstants.TohannicUIReduceMotion,
                    GameConfiguration.Integer(
                        SettingId.Ui_Preferences_ReducedMotion
                    )
                ) != 0;
        }

        /// <summary>Saves preferences.</summary>
        private void SavePreferences()
        {
            PlayerPrefs.SetFloat(
                GrimoireControllerConstants.TohannicUIVolume,
                this._volume
            );
            PlayerPrefs.SetFloat(
                GrimoireControllerConstants.TohannicUIScale,
                this._uiScale
            );
            PlayerPrefs.SetInt(
                GrimoireControllerConstants.TohannicUILeftHand,
                this._leftMenuHand ? 1 : 0
            );
            PlayerPrefs.SetInt(
                GrimoireControllerConstants.TohannicUIContrast,
                this._highContrast ? 1 : 0
            );
            PlayerPrefs.SetInt(
                GrimoireControllerConstants.TohannicUIReduceMotion,
                this._reducedMotion ? 1 : 0
            );
            PlayerPrefs.Save();
        }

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
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                samples[i] =
                    Mathf.Sin(
                        GameConfiguration.Float(SettingId.Ui_Audio_SamplesI)
                            * Mathf.PI
                            * GameConfiguration.Float(
                                SettingId.Ui_Audio_SamplesI2
                            )
                            * t
                    )
                    * Mathf.Exp(
                        -t
                            * GameConfiguration.Float(
                                SettingId.Ui_Audio_SamplesI3
                            )
                    )
                    * GameConfiguration.Float(SettingId.Ui_Audio_SamplesI4);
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
            if (this._handInput && head)
            {
                this._handInput.Poll(
                    this._leftMenuHand,
                    head,
                    HandFinger.Middle,
                    GameConfiguration.Float(SettingId.Ui_Update_PollArg4),
                    this._menuGrab.Held
                );
                if (this._hintHandInput)
                {
                    this._hintHandInput.Poll(
                        !this._leftMenuHand,
                        head,
                        holding: this._hintGrab.Held
                    );
                }

                this.PollInteractions(head);
                this.HandleGameplayGestures();

                if (this.State == GameState.Paused)
                {
                    this.UpdatePause(head);
                }
            }
        }

        /// <summary>Routes both hands to UI or physical items.</summary>
        /// <param name="head">The tracked headset transform.</param>
        private void PollInteractions(Transform head)
        {
            this._menuPointer.Poll(
                this._handInput,
                this.InteractablePage(),
                head
            );
            this._hintPointer.Poll(
                this._hintHandInput,
                this.InteractablePage(),
                head
            );
            this._view.SetHandInteraction(
                this._menuPointer.IsInteracting
                    || this._hintPointer.IsInteracting
            );
            if (this.State != GameState.Playing)
            {
                this._menuGrab.Cancel();
                this._hintGrab.Cancel();
                return;
            }

            PollGrab(this._handInput, this._menuGrab, this._hintGrab.Held);
            PollGrab(this._hintHandInput, this._hintGrab, this._menuGrab.Held);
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
        /// Handles pause and hint gestures in the playing state.
        /// </summary>
        private void HandleGameplayGestures()
        {
            if (this.State == GameState.Playing)
            {
                if (this._handInput.MenuPinched && !this._view.IsInteracting)
                {
                    this.Pause(false);
                }
                else if (this._hintHandInput && this._hintHandInput.MenuPinched)
                {
                    this.ToggleHint();
                }
            }
            else if (
                this.State == GameState.Paused
                && !this._pauseBookPlaced
                && this._handInput.MenuPinched
                && this.CanResume
            )
            {
                this.Resume();
            }
        }
    }
}
