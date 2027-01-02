namespace Project.Monster
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Represents monster animation signal data.</summary>
    public readonly struct MonsterAnimationSignal
    {
        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="MonsterAnimationSignal"/> struct.
        /// </summary>
        /// <param name="id">The identifier of the requested entry.</param>
        /// <param name="kind">The kind.</param>
        public MonsterAnimationSignal(int id, AnimationSignalKind kind)
        {
            this.ActionId = id;
            this.Kind = kind;
        }

        /// <summary>Gets the action ID.</summary>
        public int ActionId { get; }

        /// <summary>Gets the kind.</summary>
        public AnimationSignalKind Kind { get; }
    }

    /// <summary>
    /// Independent animation adapter. Signals are tied to the currently
    /// requested action.
    /// </summary>
    public sealed class MonsterAnimation : MonoBehaviour
    {
        private readonly Dictionary<string, float> _lengths = new();

        [SerializeField]
        private Animator _animator;

        [SerializeField]
        private MonsterSounds _sounds;
        private string _current = string.Empty;
        private string[] _sequence;
        private int _sequenceIndex;
        private int _actionId;

        private bool _hold;
        private bool _hitSent;
        private bool _awaitingStrikeStart;

        private Quaternion _turnFrom;
        private Quaternion _turnTo;
        private float _elapsed;
        private MonsterHandContact _handContact;
        private MonsterHandContact _leftContact;
        private MonsterHandContact _rightContact;
        private MonsterStrikeArm _strike;
        private MonsterStrikeTiming _strikeTiming;
        private bool _swingSent;
        private bool _contextCueSent;
        private MonsterGaitClock _gaitAudio;
        private MonsterGroundContact _ground;
        private bool _paused;
        private Transform _player;
        private MonsterOpening _opening;
        private MonsterDoorContact _passage;

        /// <summary>Raised when signal.</summary>
        public event Action<MonsterAnimationSignal> Signal;

        /// <summary>Gets a value indicating whether busy.</summary>
        public bool Busy => this._sequence != null;

        /// <summary>
        /// Gets a value indicating whether the monster is ducking.
        /// </summary>
        public bool PreparingPassage =>
            this._passage != null
            && this._passage.Active
            && this._current == MonsterContactConstants.Duck;

        /// <summary>Gets the joint that blocked the last step.</summary>
        public Transform BlockedJoint => this._passage?.BlockedJoint;

        /// <summary>Gets the current clearance needed by navigation.</summary>
        internal float StepHeight
        {
            get
            {
                if (this._passage == null || !this._passage.Active)
                {
                    return MonsterNavMeshBuilder.Height;
                }

                return GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_DoorHeight
                );
            }
        }

        /// <summary>
        /// Assigns the dependencies and settings used by the monster animation.
        /// </summary>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="audio">The audio.</param>
        public void Configure(Animator target, MonsterSounds audio)
        {
            this._passage?.Release();
            this._ground = null;
            this._passage = null;
            this._opening = null;
            this._handContact = null;
            this._leftContact = null;
            this._rightContact = null;
            this._strike?.Dispose();
            this._strike = null;
            this._animator = target;
            this._sounds = audio;
        }

        /// <summary>
        /// Connects the avatar to the tracked player and doorways.
        /// </summary>
        /// <param name="player">The tracked headset.</param>
        /// <param name="room">The calibrated scene root.</param>
        public void BindRoom(Transform player, Transform room)
        {
            this._passage?.Release();
            this._player = player;
            this._passage = null;
            if (this._animator && room)
            {
                MonsterDoorway[] doors =
                    room.GetComponentsInChildren<MonsterDoorway>(true);
                if (doors.Length > 0)
                {
                    this._passage = new MonsterDoorContact(
                        this._animator,
                        doors
                    );
                }
            }
        }

        /// <summary>
        /// Checks an intended displacement in the current room.
        /// </summary>
        /// <param name="next">Proposed world position of the root.</param>
        /// <returns>
        /// False while preparing or blocked by the frame or leaf.
        /// </returns>
        public bool AllowsStep(Vector3 next)
        {
            return this._passage == null
                || this._passage.Allows(
                    this.transform.position,
                    next,
                    this._current
                );
        }

        /// <summary>
        /// Starts a reach, grip and release on a marked prop.
        /// </summary>
        /// <param name="opening">The grip on the moving part.</param>
        /// <returns>
        /// The action token, or zero for an unavailable grip.
        /// </returns>
        public int RequestOpening(MonsterOpening opening) =>
            this.RequestPanel(opening, false);

        /// <summary>Reaches for a previously released locker door.</summary>
        /// <param name="opening">The grip on the open door.</param>
        /// <returns>The action token or zero if unavailable.</returns>
        public int RequestClosing(MonsterOpening opening) =>
            this.RequestPanel(opening, true);

        /// <summary>Sets a room surface for the current interaction.</summary>
        /// <param name="surface">The measured furniture collider.</param>
        public void SetTableSupport(BoxCollider surface)
        {
            if (this._animator)
            {
                this._handContact ??= new MonsterHandContact(this._animator);
                this.ClearContacts();
                this._handContact.SetSurface(surface);
            }
        }

        /// <summary>
        /// Adapts the current action to a contact point on a scene object.
        /// </summary>
        /// <param name="target">The moving object's transform.</param>
        /// <param name="point">The palm position in target coordinates.</param>
        /// <param name="normal">The local contact surface normal.</param>
        /// <param name="left">Whether to use the left hand.</param>
        /// <param name="start">Normalized beginning of contact.</param>
        /// <param name="end">Normalized end of contact.</param>
        public void SetHandContact(
            Transform target,
            Vector3 point,
            Vector3 normal,
            bool left,
            float start,
            float end
        )
        {
            if (!this._animator || !this.Busy)
            {
                return;
            }

            this._handContact?.Clear();
            this._leftContact ??= new MonsterHandContact(this._animator);
            this._rightContact ??= new MonsterHandContact(this._animator);
            MonsterHandContact contact = left
                ? this._leftContact
                : this._rightContact;
            contact.SetTarget(
                target,
                point,
                normal,
                left,
                this._current,
                start,
                end
            );
        }

        /// <summary>Sets paused.</summary>
        /// <param name="paused">Whether the session is paused.</param>
        public void SetPaused(bool paused)
        {
            this._paused = paused;
            if (this._sounds)
            {
                this._sounds.SetPaused(paused);
            }
        }

        /// <summary>Requests.</summary>
        /// <param name="clip">The clip.</param>
        /// <param name="holdAction">Whether to use hold action.</param>
        /// <returns>The resulting int.</returns>
        public int Request(string clip, bool holdAction = false) =>
            this.RequestSequence(new[] { clip }, holdAction);

        /// <summary>Requests sequence.</summary>
        /// <param name="clips">The clips.</param>
        /// <param name="holdAction">Whether to use hold action.</param>
        /// <returns>The resulting int.</returns>
        public int RequestSequence(string[] clips, bool holdAction = false)
        {
            this.Cancel();
            this._actionId++;
            this._sequence = clips;
            this._sequenceIndex = 0;
            this._hold = holdAction;
            this._hitSent = false;
            if (this._animator)
            {
                this._animator.speed = GameConfiguration.Float(
                    SettingId.Monster_Animation_Playback
                );
            }

            this.Play(clips[0]);
            return this._actionId;
        }

        /// <summary>Cancels.</summary>
        public void Cancel()
        {
            this.ClearContacts();
            if (this._sounds)
            {
                this._sounds.EndBreathAction();
            }

            if (this._sequence == null)
            {
                return;
            }

            int cancelled = this._actionId;
            this._sequence = null;
            this._hold = false;
            this._actionId++;
            this.Signal?.Invoke(
                new MonsterAnimationSignal(
                    cancelled,
                    AnimationSignalKind.Interrupted
                )
            );
        }

        /// <summary>Advances the monster animation by one update.</summary>
        /// <param name="dt">The elapsed time in seconds.</param>
        /// <param name="speed">The speed.</param>
        /// <param name="turnAngle">The turn angle.</param>
        public void Tick(float dt, float speed, float turnAngle)
        {
            if (this._sounds)
            {
                this._sounds.Tick(dt);
            }

            this._elapsed += dt * (this._animator ? this._animator.speed : 1f);
            float progress = this.Progress();
            this.AdvanceGaitAudio(progress);
            this.AdvanceContextAudio(progress);
            if (this._sequence != null)
            {
                if (
                    this._animator
                    && MonsterAnimationConstants.IsStrike(this._current)
                )
                {
                    this._animator.speed = this._strikeTiming.Speed(progress);
                }

                this.AdvanceSequence(progress);
                return;
            }

            if (!this._animator)
            {
                return;
            }

            if (
                this._current
                is MonsterAnimationConstants.TurnLeft
                    or MonsterAnimationConstants.TurnRight
            )
            {
                this.AdvanceTurn(progress);
                return;
            }

            if (this.UpdatePassage(progress))
            {
                return;
            }

            if (
                speed
                > GameConfiguration.Float(
                    SettingId.Monster_Animation_WalkThreshold
                )
            )
            {
                this.UpdateWalking(speed, progress);
            }
            else
            {
                this.UpdateStanding(turnAngle, progress);
            }
        }

        /// <summary>Plays and publishes animation-driven floor contacts.</summary>
        /// <param name="phase">Current normalized playback time.</param>
        private void AdvanceGaitAudio(float phase)
        {
            if (this._paused || !this._sounds)
            {
                return;
            }

            (bool plant, bool drag) = this._gaitAudio.Advance(phase);
            if (plant)
                this.PublishStep(false);
            if (drag)
                this.PublishStep(true);
        }

        /// <summary>Announces a floor contact to audio and perception.</summary>
        /// <param name="right">Whether this is the dragging foot.</param>
        private void PublishStep(bool right)
        {
            this._sounds.Step(right);
            PhysicalItemEvents.Publish(
                new NoiseEvent(
                    this.transform.position,
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_FootstepNoise
                    ),
                    NoiseKind.MonsterFootstep,
                    this.gameObject
                )
            );
            this.Signal?.Invoke(
                new MonsterAnimationSignal(0, AnimationSignalKind.Footstep)
            );
        }

        /// <summary>
        /// Retains the inspection until the release clip ends. Direct
        /// sight can trigger a drop while the lid is held up.
        /// </summary>
        /// <param name="visible">Current physical line of sight.</param>
        /// <returns>Whether the active action owns the lid.</returns>
        public bool InspectBarrel(bool visible)
        {
            if (!this._opening || !this._opening.IsBarrel || !this.Busy)
            {
                return false;
            }

            if (
                visible
                && this._current == MonsterContactConstants.Barrel
                && this._opening.BeginDrop(this.transform.right)
            )
            {
                this.Play(MonsterContactConstants.BarrelDrop);
                this._handContact.Grip(this._opening);
            }

            return true;
        }

        /// <summary>Checks which system owns the actor's rotation.</summary>
        /// <param name="angle">Remaining navigation angle.</param>
        /// <returns>Whether a pivot owns or will take the heading.</returns>
        internal bool ControlsHeading(float angle) =>
            !this.Busy
            && this._animator
            && !(this._passage?.Active ?? false)
            && (
                this._current
                    is MonsterAnimationConstants.TurnLeft
                        or MonsterAnimationConstants.TurnRight
                || Mathf.Abs(angle)
                    > GameConfiguration.Float(
                        SettingId.Monster_Animation_TurnThreshold
                    )
            );

        /// <summary>Stops following a player who escaped the grasp.</summary>
        internal void ReleaseMiss()
        {
            if (this._current != MonsterAnimationConstants.Final)
            {
                return;
            }

            this._strike?.Clear();
            this._hold = false;
            this._sequence = null;
            if (this._animator)
            {
                this._animator.speed = GameConfiguration.Float(
                    SettingId.Monster_Animation_Playback
                );
            }

            this.Signal?.Invoke(
                new MonsterAnimationSignal(
                    this._actionId,
                    AnimationSignalKind.Finished
                )
            );
            this.Play(MonsterAnimationConstants.Idle);
        }

        /// <summary>Bind the actual IK grip after choosing a clip.</summary>
        /// <param name="opening">Articulated prop.</param>
        /// <param name="closing">Whether the hinge returns to rest.</param>
        internal void BindGrip(MonsterOpening opening, bool closing)
        {
            this._opening = opening;
            opening.Begin(closing);
            this._handContact ??= new MonsterHandContact(this._animator);
            this._handContact.Grip(opening);
        }

        /// <summary>Acquires the hand only for an available clip.</summary>
        /// <param name="opening">The grip on the moving part.</param>
        /// <param name="closing">Use the return gesture.</param>
        /// <returns>The action token or zero if unavailable.</returns>
        private int RequestPanel(MonsterOpening opening, bool closing)
        {
            if (
                !this._animator
                || !opening
                || !opening.isActiveAndEnabled
                || (
                    closing
                        ? !opening.CanClose
                        : opening.Inspected || opening.Opened
                )
            )
            {
                return 0;
            }

            if (closing)
            {
                opening.SelectClosingDirection();
            }

            string clip = closing ? opening.ClosingClip : opening.Clip;
            if (
                !this._lengths.ContainsKey(clip)
                || (
                    opening.IsBarrel
                    && (
                        !this._lengths.ContainsKey(opening.ClosingClip)
                        || !this._lengths.ContainsKey(
                            MonsterContactConstants.BarrelDrop
                        )
                    )
                )
            )
            {
                return 0;
            }

            int token = this.Request(clip);
            this.BindGrip(opening, closing);
            return token;
        }

        /// <summary>
        /// Advances the explicitly requested animation sequence and emits its
        /// signals.
        /// </summary>
        /// <param name="progress">The progress.</param>
        private void AdvanceSequence(float progress)
        {
            int id = this._actionId;
            if (MonsterAnimationConstants.IsStrike(this._current))
            {
                this.PlaySwing(progress);
            }

            if (
                MonsterAnimationConstants.IsStrike(this._current)
                && !this._hitSent
                && progress >= this._strikeTiming.Impact
            )
            {
                this._hitSent = true;
                this.Signal?.Invoke(
                    new MonsterAnimationSignal(
                        id,
                        AnimationSignalKind.AttackHit
                    )
                );
                if (this._sequence == null || id != this._actionId)
                {
                    return;
                }
            }

            if (this._hold)
            {
                return;
            }

            // The bridge starts at peak recoil. Ordinary hits use the
            // complete recovery section of the same reaction clip.
            bool collapse = this.LeadsToStun();
            float exit = GameConfiguration.Float(
                collapse
                    ? SettingId.Monster_Animation_RecoilExit
                    : SettingId.Monster_Animation_SequenceEndProgress
            );
            if (
                progress < exit
                && this._elapsed
                    < (this.Length(this._current) * (collapse ? exit : 1f))
                        + GameConfiguration.Float(
                            SettingId.Monster_Animation_SequenceEndTolerance
                        )
            )
            {
                return;
            }

            // The hand remains attached between lifting and lowering.
            // A drop already switched clips and cannot enter this branch.
            if (
                this._current == MonsterContactConstants.Barrel
                && this._opening
                && this._opening.Opened
            )
            {
                this._opening.Begin(true);
                this.Play(this._opening.Clip);
                this._handContact.Grip(this._opening);
                return;
            }

            if (++this._sequenceIndex < this._sequence.Length)
            {
                this.Play(this._sequence[this._sequenceIndex]);
                return;
            }

            this._sequence = null;
            if (this._opening)
            {
                this._opening.FinishCurtainStroke();
            }

            this.ClearContacts();
            if (this._sounds)
            {
                this._sounds.EndBreathAction();
            }

            if (this._current == MonsterBrainConstants.LookUnderTable)
            {
                // The authored tail is the first idle pose. Start the
                // crossfade before notifying the owner of completion.
                this.Play(MonsterAnimationConstants.Idle);
            }

            this.Signal?.Invoke(
                new MonsterAnimationSignal(id, AnimationSignalKind.Finished)
            );
        }

        /// <summary>Plays one swing at the acceleration frame of the strike.</summary>
        /// <param name="progress">The normalized animation phase.</param>
        private void PlaySwing(float progress)
        {
            if (this._swingSent || progress < this._strikeTiming.SwingStart)
            {
                return;
            }

            this._swingSent = true;
            if (this._sounds)
            {
                this._sounds.Swing();
            }
        }

        /// <summary>Plays contextual cues at their animation phases.</summary>
        /// <param name="phase">Normalized time in the active clip.</param>
        private void AdvanceContextAudio(float phase)
        {
            if (this._contextCueSent || this._paused || !this._sounds)
            {
                return;
            }

            switch (this._current)
            {
                case MonsterAnimationConstants.TurnLeft
                or MonsterAnimationConstants.TurnRight
                    when phase
                        >= GameConfiguration.Float(
                            SettingId.Monster_Animation_TurnBegin
                        ):
                    this._sounds.Pivot();
                    break;
                case MonsterBrainConstants.TargetLost
                    when phase
                        >= GameConfiguration.Float(
                            SettingId.Monster_Sound_ListeningBreathPhase
                        ):
                    this._sounds.BreatheAfterListening();
                    break;
                case MonsterBrainConstants.StunRecovery
                    when phase
                        >= GameConfiguration.Float(
                            SettingId.Monster_Sound_RecoveryBreathPhase
                        ):
                    this._sounds.BreatheAfterStun();
                    break;
                default:
                    return;
            }

            this._contextCueSent = true;
        }

        /// <summary>Sounds the contact validated by the monster's brain.</summary>
        internal void StrikeContact()
        {
            if (this._sounds)
            {
                this._sounds.Impact();
            }
        }

        /// <summary>Checks whether recoil feeds directly into a stun.</summary>
        /// <returns>Whether to skip the ordinary return to idle.</returns>
        private bool LeadsToStun() =>
            this._current == MonsterBrainConstants.HitReaction
            && this._sequenceIndex + 1 < this._sequence.Length
            && this._sequence[this._sequenceIndex + 1]
                == MonsterBrainConstants.HitToStunned;

        /// <summary>
        /// Updates the start and loop animations and movement-dependent
        /// playback speed.
        /// </summary>
        /// <param name="speed">The speed.</param>
        /// <param name="progress">The progress.</param>
        private void UpdateWalking(float speed, float progress)
        {
            if (
                this._current != MonsterAnimationConstants.LimpWalk
                && this._current != MonsterAnimationConstants.WalkStart
            )
            {
                this.Play(MonsterAnimationConstants.WalkStart);
            }
            else if (
                this._current == MonsterAnimationConstants.WalkStart
                && (
                    progress
                        >= GameConfiguration.Float(
                            SettingId.Monster_Animation_WalkStartProgress
                        )
                    || this._elapsed > this.Length(this._current)
                )
            )
            {
                this.Play(MonsterAnimationConstants.LimpWalk);
            }

            this._animator.speed = Mathf.Clamp(
                speed
                    / GameConfiguration.Float(
                        SettingId.Monster_Animation_BaseWalkSpeed
                    ),
                GameConfiguration.Float(
                    SettingId.Monster_Animation_MinPlaybackSpeed
                ),
                GameConfiguration.Float(
                    SettingId.Monster_Animation_MaxPlaybackSpeed
                )
            );
        }

        /// <summary>Matches the yaw removed from the gameplay FBX.</summary>
        /// <param name="progress">Normalized position in the pivot.</param>
        private void AdvanceTurn(float progress)
        {
            float phase = Mathf.InverseLerp(
                GameConfiguration.Float(SettingId.Monster_Animation_TurnBegin),
                GameConfiguration.Float(SettingId.Monster_Animation_TurnEnd),
                progress
            );
            this.transform.localRotation = Quaternion.Slerp(
                this._turnFrom,
                this._turnTo,
                Mathf.SmoothStep(0f, 1f, phase)
            );
            if (
                progress
                    >= GameConfiguration.Float(
                        SettingId.Monster_Animation_SequenceEndProgress
                    )
                || this._elapsed >= this.Length(this._current)
            )
            {
                this.transform.localRotation = this._turnTo;
                this.Play(MonsterAnimationConstants.Idle);
            }
        }

        /// <summary>
        /// Updates turn, walk-stop and idle animations while the monster is
        /// stationary.
        /// </summary>
        /// <param name="turnAngle">The turn angle.</param>
        /// <param name="progress">The progress.</param>
        private void UpdateStanding(float turnAngle, float progress)
        {
            this._animator.speed = GameConfiguration.Float(
                SettingId.Monster_Animation_Playback
            );
            if (
                Mathf.Abs(turnAngle)
                > GameConfiguration.Float(
                    SettingId.Monster_Animation_TurnThreshold
                )
            )
            {
                string turn =
                    turnAngle < 0f
                        ? MonsterAnimationConstants.TurnLeft
                        : MonsterAnimationConstants.TurnRight;
                float limit = GameConfiguration.Float(
                    SettingId.Monster_Animation_TurnDegrees
                );
                this._turnFrom = this.transform.localRotation;
                this._turnTo =
                    this._turnFrom
                    * Quaternion.AngleAxis(
                        Mathf.Clamp(turnAngle, -limit, limit),
                        Vector3.up
                    );
                this.Play(turn);
            }
            else if (
                this._current
                is MonsterAnimationConstants.LimpWalk
                    or MonsterAnimationConstants.WalkStart
            )
            {
                this.Play(MonsterAnimationConstants.WalkStop);
            }
            else if (
                this._current == MonsterAnimationConstants.WalkStop
                && progress
                    < GameConfiguration.Float(
                        SettingId.Monster_Animation_WalkStopProgress
                    )
                && this._elapsed < this.Length(this._current)
            )
            {
                return;
            }
            else if (this._current != MonsterAnimationConstants.Idle)
            {
                this.Play(MonsterAnimationConstants.Idle);
            }
        }

        /// <summary>
        /// Initializes the component and resolves its required references.
        /// </summary>
        private void Awake()
        {
            if (!this._animator)
            {
                this._animator = this.GetComponentInChildren<Animator>();
            }

            if (this._animator && this._animator.runtimeAnimatorController)
            {
                foreach (
                    AnimationClip clip in this._animator
                        .runtimeAnimatorController
                        .animationClips
                )
                {
                    this._lengths[clip.name] = clip.length;
                }
            }
        }

        /// <summary>
        /// Keeps locomotion owned by navigation during ducking.
        /// </summary>
        /// <param name="progress">Normalized playback time.</param>
        /// <returns>Whether a door phase owns the gait.</returns>
        private bool UpdatePassage(float progress)
        {
            if (this._passage == null)
            {
                return false;
            }

            bool complete =
                progress
                >= GameConfiguration.Float(
                    SettingId.Monster_Animation_SequenceEndProgress
                );
            if (this._passage.Active)
            {
                if (
                    this._current != MonsterContactConstants.Duck
                    && this._current != MonsterContactConstants.Pass
                )
                {
                    this._animator.speed = GameConfiguration.Float(
                        SettingId.Monster_Animation_Playback
                    );
                    this.Play(MonsterContactConstants.Duck);
                }
                else if (
                    this._current == MonsterContactConstants.Duck
                    && complete
                )
                {
                    this.Play(MonsterContactConstants.Pass);
                }

                return true;
            }

            if (
                this._current == MonsterContactConstants.Pass
                || this._current == MonsterContactConstants.Duck
            )
            {
                this.Play(MonsterContactConstants.Stand);
                return true;
            }

            return this._current == MonsterContactConstants.Stand && !complete;
        }

        /// <summary>Restores culling when a session ends at a door.</summary>
        private void OnDisable()
        {
            this._passage?.Release();
        }

        /// <summary>Releases the strike solver buffers.</summary>
        private void OnDestroy() => this._strike?.Dispose();

        /// <summary>Releases both hands when the action stops.</summary>
        private void ClearContacts()
        {
            // If interrupted mid-swing, release at the current position.
            if (
                this._opening
                && this._current == MonsterContactConstants.BarrelDrop
            )
            {
                this._opening.DropLid();
            }

            if (this._opening && this._opening.IsCurtain)
            {
                this._opening.ReleaseCurtain();
            }

            this._opening = null;
            this._handContact?.Clear();
            this._leftContact?.Clear();
            this._rightContact?.Clear();
            this._strike?.Clear();
        }

        /// <summary>Applies IK after the Animator evaluates.</summary>
        private void LateUpdate()
        {
            if (
                !this._animator
                || !this._animator.isInitialized
                || !this._animator.isActiveAndEnabled
                || this._paused
                || Time.deltaTime <= 0f
            )
            {
                return;
            }

            this._ground ??= new MonsterGroundContact(this._animator);
            if (!this._ground.CanEvaluate(this._animator))
            {
                return;
            }

            bool dragging =
                this._current
                is MonsterAnimationConstants.WalkStart
                    or MonsterAnimationConstants.LimpWalk
                    or MonsterAnimationConstants.WalkStop
                    or MonsterAnimationConstants.TurnLeft
                    or MonsterAnimationConstants.TurnRight
                    or MonsterContactConstants.Pass;
            MonsterReach reach = default;
            if (this.Busy)
            {
                float phase = this.Progress();
                if (MonsterAnimationConstants.IsStrike(this._current))
                {
                    reach =
                        this._strike?.Prepare(
                            this._strikeTiming,
                            phase,
                            Time.deltaTime
                        ) ?? default;
                }
                else
                {
                    reach =
                        this._handContact?.Plan(this._current, phase)
                        ?? default;
                }
            }

            BoxCollider surface =
                this._current == MonsterBrainConstants.LookUnderTable
                    ? this._handContact?.Surface
                    : null;
            MonsterTableEdge edge = surface
                ? new MonsterTableEdge(surface, this.transform)
                : default;
            this._ground.Body.Bend(this.transform);
            float dip = this._ground.Body.Prepare(
                this.transform,
                reach,
                Time.deltaTime
            );
            this._ground.Apply(
                this.transform,
                Time.deltaTime,
                dragging,
                dip,
                edge
            );
            this._passage?.Fit(this.transform);
            if (this.Busy)
            {
                this.ApplyHandContacts();
            }

            // A prop may move through the avatar even during a valid grip.
            this._ground.Body.Protect(
                Time.deltaTime,
                this._passage?.Frame,
                this._ground.GroundY,
                edge
            );
            if (this._opening && this._opening.isActiveAndEnabled)
            {
                bool lockerStarted = this._opening.Pull(
                    this.Progress(),
                    this._handContact.Gap
                );
                if (lockerStarted && this._sounds)
                {
                    this._sounds.OpenLocker(this._opening.transform.position);
                }
            }
        }

        /// <summary>Places the hands on the animated prop or table.</summary>
        private void ApplyHandContacts()
        {
            float progress = this.Progress();
            this._leftContact?.Follow(this._current, progress, Time.deltaTime);
            this._rightContact?.Follow(this._current, progress, Time.deltaTime);
            this._strike?.Apply(this.transform, this._strikeTiming, progress);
            if (this._handContact == null)
            {
                return;
            }

            if (this._opening && this._opening.isActiveAndEnabled)
            {
                if (
                    this._current == MonsterContactConstants.BarrelDrop
                    && !this._opening.Carry(progress)
                )
                {
                    this._handContact.Clear();
                    return;
                }

                this._handContact.Follow(
                    this._current,
                    progress,
                    Time.deltaTime
                );
                return;
            }

            if (this._current == MonsterBrainConstants.LookUnderTable)
            {
                this._handContact.Support(progress, Time.deltaTime);
                this.PlayTableContact(progress);
            }
        }

        /// <summary>Plays once when a reachable palm actually lands.</summary>
        /// <param name="phase">Normalized time in the inspection.</param>
        private void PlayTableContact(float phase)
        {
            if (
                this._contextCueSent
                || !this._sounds
                || phase
                    < GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_PlantProgress
                    )
                || phase
                    >= GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_LiftProgress
                    )
                || !this._handContact.TryGetSupportPoint(out Vector3 position)
            )
            {
                return;
            }

            this._contextCueSent = true;
            this._sounds.TouchTable(position);
        }

        /// <summary>Plays.</summary>
        /// <param name="clip">The clip.</param>
        private void Play(string clip)
        {
            bool strike = MonsterAnimationConstants.IsStrike(clip);
            this._awaitingStrikeStart = false;
            this._contextCueSent = false;
            this._gaitAudio.Begin(clip);
            this._current = clip;
            this._strike?.Clear();
            if (strike)
            {
                this._swingSent = false;
                this._strikeTiming = new MonsterStrikeTiming(
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_AttackHitProgress
                    )
                );
                this._awaitingStrikeStart =
                    this.ReadProgress(clip) >= this._strikeTiming.Impact;
                if (this._animator)
                {
                    this._animator.speed = this._strikeTiming.Speed(0f);
                    if (this._player)
                    {
                        this._strike ??= new MonsterStrikeArm(this._animator);
                        this._strike.Begin(
                            this._player,
                            clip == MonsterAnimationConstants.Final
                        );
                    }
                }
            }

            this._elapsed = 0f;
            if (this._sounds)
            {
                this._sounds.Action(clip);
                if (strike)
                {
                    this._sounds.Charge();
                }
            }

            if (!this._animator)
            {
                return;
            }

            int hash = Animator.StringToHash(
                MonsterAnimationConstants.BaseLayer + clip
            );
            if (this._animator.HasState(0, hash))
            {
                this._animator.CrossFadeInFixedTime(
                    hash,
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Crossfade
                    ),
                    0,
                    0f
                );
            }
        }

        /// <summary>Computes length.</summary>
        /// <param name="clip">The clip.</param>
        /// <returns>The resulting float.</returns>
        private float Length(string clip) =>
            this._lengths.TryGetValue(clip, out float value) ? value : 1f;

        /// <summary>Ignores stale frames when replaying an attack.</summary>
        /// <returns>A fresh attack phase or a pending sample.</returns>
        private float Progress()
        {
            float phase = this.ReadProgress(this._current);
            if (this._awaitingStrikeStart && phase >= 0f)
            {
                if (phase >= this._strikeTiming.Impact)
                {
                    return -1f;
                }

                this._awaitingStrikeStart = false;
            }

            return phase;
        }

        /// <summary>Reads the current or incoming clip phase.</summary>
        /// <param name="clip">The animation state to sample.</param>
        /// <returns>The normalized phase, or a pending sample.</returns>
        private float ReadProgress(string clip)
        {
            if (!this._animator)
            {
                return -1f;
            }

            int hash = Animator.StringToHash(clip);
            AnimatorStateInfo state =
                this._animator.GetCurrentAnimatorStateInfo(0);
            if (this._animator.IsInTransition(0))
            {
                AnimatorStateInfo next =
                    this._animator.GetNextAnimatorStateInfo(0);
                if (next.shortNameHash == hash)
                {
                    return next.normalizedTime;
                }
            }

            return state.shortNameHash == hash ? state.normalizedTime : -1f;
        }
    }
}
