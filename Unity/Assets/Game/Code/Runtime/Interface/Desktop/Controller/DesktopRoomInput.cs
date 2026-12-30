#if UNITY_EDITOR
namespace Project.Interface
{
    using System;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using static Project.Interface.Constants.DesktopRoomConstants;
    using static Project.Interface.Constants.FrameBenchmarkConstants;
    using static Project.Interface.Constants.MonsterObservationConstants;

    /// <summary>
    /// Adapts PC controls to the same hand samples used by the game.
    /// </summary>
    public sealed class DesktopRoomInput : IDisposable
    {
        private readonly Camera _camera;
        private readonly DesktopRoomWalker _walker;
        private readonly DesktopBenchmarkRoute _benchmark;
        private readonly DesktopMonsterObserver _observer;
        private readonly DesktopHand _primary = new();
        private readonly DesktopHand _secondary = new();
        private readonly CursorLockMode _previousLock = Cursor.lockState;
        private readonly bool _previousVisibility = Cursor.visible;

        private Vector2 _angles;
        private float _depth = IdleHand;
        private float _pinchUntil;
        private bool _pinching;
        private bool _supportHeld;
        private bool _supportGrip;
        private float _capTurn;
        private Pose _supportPose;

        /// <summary>
        /// Initializes a new instance of the <see cref="DesktopRoomInput"/>
        /// class.
        /// </summary>
        /// <param name="camera">The active single-eye preview camera.</param>
        /// <param name="room">The fixed room geometry.</param>
        /// <param name="benchmark">
        /// Whether to replay the measured route.
        /// </param>
        /// <param name="observation">
        /// The observation difficulty, if any.
        /// </param>
        private DesktopRoomInput(
            Camera camera,
            Transform room,
            bool benchmark,
            Difficulty? observation = null
        )
        {
            this._camera = camera;
            this._benchmark = benchmark ? new DesktopBenchmarkRoute() : null;
            this._walker = new DesktopRoomWalker(camera.transform, room);
            this.ObservationDifficulty = observation;
            this._observer = observation.HasValue
                ? new DesktopMonsterObserver(camera.transform, room)
                : null;
            Vector3 angles = camera.transform.eulerAngles;
            this._angles = new Vector2(
                angles.y,
                Mathf.DeltaAngle(0f, angles.x)
            );
            if (!camera.TryGetComponent(out AudioListener _))
            {
                camera.gameObject.AddComponent<AudioListener>();
            }

            Debug.Log(GameConfiguration.Text(TextId.Desktop_Controls));
        }

        /// <summary>
        /// Gets the name of the physical floor used by desktop movement.
        /// </summary>
        public static string PracticeFloorName => Floor;

        /// <summary>
        /// Gets a value indicating whether the benchmark route is active.
        /// </summary>
        internal bool IsBenchmark => this._benchmark != null;

        /// <summary>
        /// Gets the difficulty of a scripted observation, if requested.
        /// </summary>
        internal Difficulty? ObservationDifficulty { get; }

        /// <summary>
        /// Gets the simulated player used by perception.
        /// </summary>
        internal Transform ObservationTarget => this._observer?.Target;

        /// <summary>Gets the pointer and primary pinch sample.</summary>
        internal IGameHand Primary => this._primary;

        /// <summary>Gets the stationary second pinch sample.</summary>
        internal IGameHand Secondary => this._secondary;

        /// <summary>
        /// Arms the desktop controls for the next Salon Play run.
        /// </summary>
        public static void RequestLaunch() =>
            SessionState.SetBool(PreviewTicket, true);

        /// <summary>
        /// Cancels a pending launch if Play mode was cancelled.
        /// </summary>
        public static void ClearLaunch()
        {
            SessionState.EraseBool(PreviewTicket);
            SessionState.EraseBool(BenchmarkTicket);
            SessionState.EraseInt(ObservationTicket);
        }

        /// <summary>
        /// Arms an automatic measured run for the next preview.
        /// </summary>
        public static void RequestBenchmark()
        {
            RequestLaunch();
            SessionState.SetBool(BenchmarkTicket, true);
        }

        /// <summary>Arms a scripted observation on the next play run.</summary>
        /// <param name="difficulty">
        /// The production difficulty to inspect.
        /// </param>
        public static void RequestObservation(Difficulty difficulty)
        {
            RequestLaunch();
            SessionState.SetInt(ObservationTicket, (int)difficulty);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            this.CancelHands();
            this._observer?.Dispose();
            Cursor.lockState = this._previousLock;
            Cursor.visible = this._previousVisibility;
        }

        /// <summary>
        /// Creates input for an isolated editor-only rehearsal.
        /// </summary>
        /// <param name="camera">The practice viewpoint.</param>
        /// <param name="room">The practice floor and supports.</param>
        /// <returns>The desktop simulation of the player's hands.</returns>
        internal static DesktopRoomInput StartPractice(
            Camera camera,
            Transform room
        ) => new(camera, room, false);

        /// <summary>Consumes the editor launch request once.</summary>
        /// <param name="camera">The active preview camera in the room.</param>
        /// <param name="room">The fixed room geometry.</param>
        /// <returns>
        /// The desktop source, or null during ordinary scene tests.
        /// </returns>
        internal static DesktopRoomInput TryStart(Camera camera, Transform room)
        {
            if (!camera || !room || !SessionState.GetBool(PreviewTicket, false))
            {
                return null;
            }

            bool benchmark = SessionState.GetBool(BenchmarkTicket, false);
            int requested = SessionState.GetInt(
                ObservationTicket,
                NoObservation
            );
            Difficulty? observation = Enum.IsDefined(
                typeof(Difficulty),
                requested
            )
                ? (Difficulty)requested
                : null;
            ClearLaunch();
            return new DesktopRoomInput(camera, room, benchmark, observation);
        }

        /// <summary>Samples movement, camera aim and both hands.</summary>
        /// <param name="menu">
        /// Whether the grimoire has an interactive page.
        /// </param>
        /// <param name="playing">Whether physical gestures are allowed.</param>
        internal void Poll(bool menu, bool playing)
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, MaxFrame);
            if (this._observer != null)
            {
                this._observer.Tick(playing, delta);
                return;
            }

            if (this._benchmark != null)
            {
                this._benchmark.Tick(
                    this._camera.transform,
                    this._walker,
                    playing,
                    delta
                );
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (
                !Application.isFocused
                || EditorWindow.focusedWindow?.GetType().Name != GameViewType
                || keyboard == null
                || mouse == null
            )
            {
                this.CancelHands();
                return;
            }

            bool looking = mouse.rightButton.isPressed;
            this.Aim(looking, mouse.delta.ReadValue());
            this._walker.Move(
                new Vector2(
                    Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed),
                    Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed)
                ),
                keyboard.cKey.isPressed,
                delta
            );
            Ray ray = looking switch
            {
                true => this._camera.ViewportPointToRay(
                    new Vector3(UnitConstants.Half, UnitConstants.Half, 0f)
                ),
                false => this._camera.ScreenPointToRay(
                    mouse.position.ReadValue()
                ),
            };
            this.SampleHands(keyboard, mouse, ray, menu, playing);
        }

        /// <summary>
        /// Translates opposite movement keys into one signed axis.
        /// </summary>
        /// <param name="positive">Whether the positive key is held.</param>
        /// <param name="negative">Whether the opposite key is held.</param>
        /// <returns>The horizontal or forward movement intent.</returns>
        private static float Axis(bool positive, bool negative) =>
            (positive ? 1f : 0f) - (negative ? 1f : 0f);

        /// <summary>
        /// Allows free pointing or mouse-look while holding right click.
        /// </summary>
        /// <param name="looking">Whether to move the first-person view.</param>
        /// <param name="delta">The mouse's relative screen movement.</param>
        private void Aim(bool looking, Vector2 delta)
        {
            Cursor.lockState = looking
                ? CursorLockMode.Locked
                : CursorLockMode.None;
            Cursor.visible = !looking;
            if (!looking)
            {
                return;
            }

            float sensitivity = GameConfiguration.Float(
                SettingId.Desktop_MouseLook
            );
            this._angles.x += delta.x * sensitivity;
            this._angles.y = Mathf.Clamp(
                this._angles.y - (delta.y * sensitivity),
                -MaxPitch,
                MaxPitch
            );
            float pitch = this._angles.y;
            float yaw = this._angles.x;
            this._camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        /// <summary>
        /// Routes PC gestures through the ordinary interaction path.
        /// </summary>
        /// <param name="keyboard">The current keyboard.</param>
        /// <param name="mouse">The current mouse.</param>
        /// <param name="ray">The ray from the cursor into the room.</param>
        /// <param name="menu">
        /// Whether there is an interactive grimoire page.
        /// </param>
        /// <param name="playing">Whether physical grips are accepted.</param>
        private void SampleHands(
            Keyboard keyboard,
            Mouse mouse,
            Ray ray,
            bool menu,
            bool playing
        )
        {
            float now = Time.unscaledTime;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                this._pinchUntil =
                    now
                    + MousePulseMargin
                    + GameConfiguration.Float(SettingId.Ui_Hands_PressHold);
            }

            bool pinch = mouse.leftButton.isPressed || now < this._pinchUntil;
            if (!playing)
            {
                this._supportHeld = false;
            }

            float depth = menu ? IdleHand : this.HandDepth(mouse, ray, pinch);
            bool manipulating = playing && !menu && pinch;
            Quaternion orientation = this.GripRotation(
                keyboard,
                ray,
                manipulating
            );
            Pose aim = new(ray.GetPoint(depth), orientation);
            this.UpdateSupport(keyboard, playing, aim);
            bool pressed = !menu && keyboard.eKey.isPressed;
            HandGesture released = pressed
                ? HandGesture.Point
                : HandGesture.OpenHand;
            bool fullGrip = !menu && playing && keyboard.gKey.isPressed;
            HandGesture held = fullGrip
                ? HandGesture.ClosedHand
                : HandGesture.PinchIndex;
            HandGesture gesture = pinch ? held : released;
            this._primary.Sample(
                aim,
                gesture,
                keyboard.escapeKey.wasPressedThisFrame
            );
            HandGesture support = this._supportGrip
                ? HandGesture.ClosedHand
                : HandGesture.PinchIndex;
            HandGesture supportGesture = this._supportHeld
                ? support
                : HandGesture.OpenHand;
            this._secondary.Sample(
                this._supportPose,
                supportGesture,
                keyboard.hKey.wasPressedThisFrame
            );
            this._pinching = pinch;
        }

        /// <summary>Simulates tilting the bottle or turning its cap.</summary>
        /// <param name="keyboard">The current keyboard.</param>
        /// <param name="ray">The world-space pointer.</param>
        /// <param name="held">Whether the mouse hand is manipulating.</param>
        /// <returns>The simulated orientation of the wrist.</returns>
        private Quaternion GripRotation(Keyboard keyboard, Ray ray, bool held)
        {
            Quaternion aim = Quaternion.LookRotation(ray.direction);
            if (!held)
            {
                this._capTurn = 0f;
                return aim;
            }

            if (keyboard.tKey.isPressed)
            {
                this._capTurn -=
                    Time.unscaledDeltaTime
                    * GameConfiguration.Float(SettingId.Escape_DesktopCapSpeed);
            }

            Quaternion twist = Quaternion.AngleAxis(this._capTurn, Vector3.up);
            if (keyboard.rKey.isPressed)
            {
                float tilt = GameConfiguration.Float(
                    SettingId.Escape_DesktopPourTilt
                );
                twist =
                    Quaternion.AngleAxis(tilt, this._camera.transform.right)
                    * twist;
            }

            return twist * aim;
        }

        /// <summary>
        /// Keeps depth stable during a drag and lets scroll adjust it.
        /// </summary>
        /// <param name="mouse">The mouse scroll and pinch input.</param>
        /// <param name="ray">The current cursor world ray.</param>
        /// <param name="pinch">Whether this sample keeps the grip.</param>
        /// <returns>How far the virtual fingers are from the camera.</returns>
        private float HandDepth(Mouse mouse, Ray ray, bool pinch)
        {
            float reach = GameConfiguration.Float(SettingId.Desktop_Reach);
            if (!this._pinching)
            {
                this._depth = Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    reach,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide
                )
                    ? hit.distance
                    : reach;
            }
            else if (pinch)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (
                    Application.platform == RuntimePlatform.WindowsEditor
                    && InputSystem.settings.scrollDeltaBehavior
                        == InputSettings
                            .ScrollDeltaBehavior
                            .KeepPlatformSpecificInputRange
                )
                {
                    scroll /= ScrollUnit;
                }

                float step = GameConfiguration.Float(
                    SettingId.Desktop_DepthStep
                );
                this._depth -= scroll * step;
            }

            return Mathf.Clamp(this._depth, NearHand, reach);
        }

        /// <summary>
        /// Holds the other hand in place for a two-hand mechanism.
        /// </summary>
        /// <param name="keyboard">The current keyboard.</param>
        /// <param name="playing">Whether physical grips are available.</param>
        /// <param name="aim">The world pose the cursor indicates.</param>
        private void UpdateSupport(Keyboard keyboard, bool playing, Pose aim)
        {
            if (playing && keyboard.fKey.wasPressedThisFrame)
            {
                this._supportHeld = !this._supportHeld;
                this._supportGrip = keyboard.gKey.isPressed;
                this._supportPose = aim;
            }

            if (!this._supportHeld)
            {
                Transform head = this._camera.transform;
                this._supportPose = new Pose(
                    head.position - head.forward,
                    head.rotation
                );
            }
        }

        /// <summary>
        /// Releases both hands safely when leaving the Game window.
        /// </summary>
        private void CancelHands()
        {
            this._primary.LoseTracking();
            this._secondary.LoseTracking();
            this._supportHeld = false;
            this._capTurn = 0f;
            this._pinchUntil = 0f;
            this._pinching = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
#endif
