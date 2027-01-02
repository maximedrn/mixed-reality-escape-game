namespace Project.Monster
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Core.Configuration.SettingId;

    /// <summary>
    /// One non-hierarchical FSM; destinations only come from remembered
    /// observations and the navigation graph.
    /// </summary>
    public sealed partial class MonsterBrain : MonoBehaviour
    {
        private readonly List<Vector3> _scratchPath = new();
        private readonly List<Vector3> _visited = new();
        private readonly List<Vector3> _patrolHistory = new();
        private readonly List<BoxCollider> _tables = new();
        private BoxCollider[] _roomBoxes;

        [SerializeField]
        private Transform _eyes;

        [SerializeField]
        private MonsterAnimation _animationController;
        private MonsterOpening[] _openings = Array.Empty<MonsterOpening>();
        private MonsterNavigation _graph;
        private MonsterMovement _movement;
        private MonsterPerception _perception;
        private MonsterMemory _memory;
        private DifficultyProfile _profile;
        private Transform _room;
        private MonsterMemory.Track _activeTrack;
        private NavigationSignal? _navigationSignal;
        private bool _initialized;
        private bool _playing;
        private bool _actionFinished;
        private bool _noisePending;
        private bool _attackHit;

        private int _actionToken;
        private float _enteredAt;
        private float _nextTick;
        private float _nextEstimate;
        private float _nextRepath;
        private float _nextAttack;
        private float _lostAt = -1f;

        private float _slowUntil;
        private float _stunUntil;
        private float _pendingStunDuration;
        private float _recoveryLimit;
        private float _nextNoise;

        private Vector3 _searchCenter;
        private Vector3 _inspectionFacing;

        private bool _facingInspection;
        private Transform _approachTarget;
        private MonsterOpening _inspectedPanel;
        private bool _finalAttack;
        private bool _holdingPlayer;

        /// <summary>Raised when the monster changes state.</summary>
        public event Action<MonsterState> StateChanged;

        /// <summary>Raised when the monster hits the player.</summary>
        public event Action PlayerHit;

        /// <summary>Signals a confirmed hit or the final grip.</summary>
        public event Action<bool> PlayerContact;

#if UNITY_EDITOR
        /// <summary>Raised for noises accepted by the hearing sensor.</summary>
        public event Action<Vector3> ObservationHeard;
#endif

        /// <summary>
        /// Gets or sets a value indicating whether the next hit is fatal.
        /// </summary>
        public bool LethalHit { get; set; }

        /// <summary>Gets the state.</summary>
        public MonsterState State { get; private set; }

        /// <summary>
        /// Gets the current normalized threat level used by the HUD.
        /// </summary>
        public float Threat =>
            this.State switch
            {
                MonsterState.Attack => 1f,
                MonsterState.Chase => GameConfiguration.Float(
                    Monster_Threat_Chase
                ),
                MonsterState.Alert => GameConfiguration.Float(
                    Monster_Threat_Alert
                ),
                MonsterState.Investigate => GameConfiguration.Float(
                    Monster_Threat_Investigate
                ),
                MonsterState.Search or MonsterState.TargetLost =>
                    GameConfiguration.Float(Monster_Threat_Search),
                MonsterState.Stunned
                or MonsterState.HitReaction
                or MonsterState.Recover => GameConfiguration.Float(
                    Monster_Threat_Stunned
                ),
                _ => GameConfiguration.Float(Monster_Threat_Patrol),
            };

#if UNITY_EDITOR
        /// <summary>
        /// Gets the current vision cone before testing occlusion.
        /// </summary>
        public (
            Vector3 Eye,
            Vector3 Axis,
            float HalfAngle,
            float Range
        )? ObservationVision => this._perception?.ObservationVision;

        /// <summary>Copies world positions of the current route.</summary>
        /// <param name="points">Reusable storage owned by the observer.</param>
        public void CopyObservationPath(List<Vector3> points)
        {
            points.Clear();
            this._movement?.CopyObservationPath(points);
        }
#endif

        /// <summary>
        /// Assigns the monster's eye transform and animation adapter.
        /// </summary>
        /// <param name="eyePoint">The eye point.</param>
        /// <param name="controller">The controller.</param>
        public void Configure(Transform eyePoint, MonsterAnimation controller)
        {
            this._eyes = eyePoint;
            this._animationController = controller;
        }

        /// <summary>Applies the completed brew on direct contact.</summary>
        /// <param name="target">Collider struck by the filled flask.</param>
        /// <returns>Whether this monster received the brew.</returns>
        public bool TryPotionStun(Collider target)
        {
            if (
                !this._initialized
                || !this._playing
                || !target
                || !target.transform.IsChildOf(this.transform)
            )
            {
                return false;
            }

            float seconds = GameConfiguration.Float(Escape_PotionStun);
            float duration = this.StunDuration(seconds);
            if (this.State == MonsterState.Stunned)
            {
                this._stunUntil = Mathf.Max(
                    this._stunUntil,
                    Time.time + duration
                );
            }
            else
            {
                this._pendingStunDuration = Mathf.Max(
                    this._pendingStunDuration,
                    duration
                );
                if (this.State != MonsterState.HitReaction)
                {
                    this.Enter(MonsterState.HitReaction, Time.time);
                }
            }

            return true;
        }

        /// <summary>
        /// Initializes navigation, perception and memory for the calibrated
        /// room and enters patrol.
        /// </summary>
        /// <param name="calibratedRoom">The calibrated room.</param>
        /// <param name="playerHead">The player head.</param>
        /// <param name="navigation">The navigation.</param>
        /// <param name="difficulty">The difficulty.</param>
        public void Initialize(
            Transform calibratedRoom,
            Transform playerHead,
            MonsterNavigation navigation,
            DifficultyProfile difficulty
        )
        {
            this._room = calibratedRoom;
            this._tables.Clear();
            this._animationController.BindRoom(playerHead, this._room);
            this._openings = this._room.GetComponentsInChildren<MonsterOpening>(
                true
            );
            this._hidingSpots =
                this._room.GetComponentsInChildren<HidingSpot>();
            this._graph = navigation;
            this._profile = difficulty;
            if (this.TryGetComponent(out CapsuleCollider capsule))
            {
                capsule.radius = MonsterNavMeshBuilder.Radius;
                capsule.height = MonsterNavMeshBuilder.Height;
                Vector3 center = capsule.center;
                center.y = Mathf.Max(
                    capsule.radius,
                    capsule.height * UnitConstants.Half
                );
                capsule.center = center;
            }

            this._perception = new MonsterPerception(
                this.transform,
                this._eyes,
                playerHead,
                this._room,
                this._profile,
                this._hidingSpots
            );
            this._movement = new MonsterMovement(
                this.transform,
                this._room,
                this._graph,
                this._perception,
                this._animationController
            );
            this._memory = new MonsterMemory(this._profile);
            this._movement.Signal += this.OnNavigation;
            this._animationController.Signal += this.OnAnimation;
            this._roomBoxes = this._room.GetComponentsInChildren<BoxCollider>();
            foreach (BoxCollider table in this._roomBoxes)
            {
                if (
                    table.name.Contains(
                        MonsterBrainConstants.Table,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    this._tables.Add(table);
                }
            }

            this._initialized = true;
            this._playing = true;
            this.Enter(MonsterState.Patrol, Time.time);
        }

        /// <summary>Sets playing.</summary>
        /// <param name="active">Whether to use active.</param>
        public void SetPlaying(bool active)
        {
            this._playing = active;
            if (this._animationController)
            {
                this._animationController.SetPaused(!active);
            }
        }

        /// <summary>
        /// Registers the component with its runtime dependencies.
        /// </summary>
        private void OnEnable()
        {
            PhysicalItemEvents.Noise += this.OnNoise;
            PhysicalItemEvents.Impact += this.OnImpact;
        }

        /// <summary>
        /// Releases the component&apos;s active subscriptions or resources.
        /// </summary>
        private void OnDisable()
        {
            PhysicalItemEvents.Noise -= this.OnNoise;
            PhysicalItemEvents.Impact -= this.OnImpact;
        }

        /// <summary>Releases resources owned by the component.</summary>
        private void OnDestroy()
        {
            if (this._movement != null)
            {
                this._movement.Signal -= this.OnNavigation;
            }

            if (this._animationController)
            {
                this._animationController.Signal -= this.OnAnimation;
            }
        }

        /// <summary>Updates the monster brain for the current frame.</summary>
        private void Update()
        {
            if (!this._initialized || !this._playing || Time.deltaTime <= 0f)
            {
                return;
            }

            float now = Time.time;
            if (now >= this._nextTick)
            {
                this._nextTick =
                    now
                    + GameConfiguration.Float(Monster_Brain_DecisionInterval);
                this.Decide(now);
            }

            if (!this._playing)
            {
                return;
            }

            this._movement.BeginFrame();
            if (
                this.State == MonsterState.Alert
                && this._activeTrack != null
                && this._activeTrack.HasEstimate
            )
            {
                this._movement.Face(
                    this._activeTrack.Estimated,
                    Time.deltaTime
                );
            }

            if (this.State == MonsterState.Search && this._facingInspection)
            {
                this._movement.Face(this._inspectionFacing, Time.deltaTime);
            }

            float speed = this.State switch
            {
                MonsterState.Patrol => this._profile.PatrolSpeed,
                MonsterState.Investigate => this._profile.InvestigateSpeed,
                MonsterState.Search => this._profile.SearchSpeed,
                MonsterState.Chase => this._profile.ChaseSpeed,
                _ => 0f,
            };
            if (this._hideInspection)
            {
                // A stopped path would clear TurnAngle before the pivot clip
                // can turn the monster toward the handle.
                speed = this._hideFacing ? 0f : this._profile.InvestigateSpeed;
            }

            if (now < this._slowUntil)
            {
                speed *= this._profile.SlowSpeedMultiplier;
            }

            bool canYield =
                this.State
                is not (
                    MonsterState.Stunned
                    or MonsterState.HitReaction
                    or MonsterState.Recover
                );
            bool yielded =
                canYield && this._movement.SeparateFromPlayer(Time.deltaTime);
            if (
                this._hideFacing
                && this._hideInspection
                && (
                    !this._hideOpened
                    || (this._curtainPeek && !this._curtainClosing)
                )
                && !this._animationController.Busy
            )
            {
                Vector3 goal =
                    this.transform.position
                    + this._hideInspection.InspectionDirection(
                        this.transform.position
                    );
                this._movement.Face(
                    this._room.InverseTransformPoint(goal),
                    Time.deltaTime
                );
            }
            if (!yielded && speed > 0f && !this._animationController.Busy)
            {
                this._movement.Tick(speed, Time.deltaTime);
            }

            this._animationController.Tick(
                Time.deltaTime,
                this._movement.ActualSpeed,
                this._movement.TurnAngle
            );
        }

        /// <summary>
        /// Processes observations and animation or navigation signals, then
        /// advances the current monster state.
        /// </summary>
        /// <param name="now">The current time in seconds.</param>
        private void Decide(float now)
        {
            this.RefreshMemory(now);

            bool contact =
                this._perception.HasContact(now) && this._memory.Visual != null;
            bool chaseContact =
                contact
                && this._memory.Visual.Observation.Band >= VisualBand.Chase;
            bool canAttack =
                this._perception.MayAttack && now >= this._nextAttack;
            NavigationSignal? nav = this._navigationSignal;
            this._navigationSignal = null;
            bool finished = this._actionFinished;
            this._actionFinished = false;
            bool noise = this._noisePending;
            this._noisePending = false;
            bool failed =
                nav is NavigationSignal.Blocked or NavigationSignal.Unreachable;

            if (this.HandleActionState(now, contact, canAttack, finished))
            {
                return;
            }

            if (this.UpdateHidingInspection(now, nav, finished, canAttack))
            {
                return;
            }

            // Hearing and remembered positions cannot reveal a hiding
            // player. Keep the inspection token until the chosen exit ends.
            if (
                this._inspectedPanel
                && this._animationController.InspectBarrel(
                    this._perception.PhysicalSight
                )
            )
            {
                return;
            }

            if (this.HandlePriorityTransition(now, canAttack, chaseContact))
            {
                return;
            }

            switch (this.State)
            {
                case MonsterState.Patrol:
                    this.UpdatePatrol(now, contact, noise, failed);
                    break;
                case MonsterState.Alert:
                    if (finished)
                    {
                        this.ResumeBest(now, contact, canAttack);
                    }

                    break;
                case MonsterState.Investigate:
                    this.UpdateInvestigation(now, contact, noise, failed, nav);
                    break;
                case MonsterState.Search:
                    this.UpdateSearch(
                        now,
                        contact,
                        noise,
                        nav,
                        finished,
                        failed
                    );
                    break;
                case MonsterState.Chase:
                    this.UpdateChase(now, contact, failed);
                    break;
                case MonsterState.TargetLost:
                    this.UpdateTargetLost(now, finished);
                    break;
            }
        }

        /// <summary>
        /// Refreshes observations and expires stale monster memory.
        /// </summary>
        /// <param name="now">The now.</param>
        private void RefreshMemory(float now)
        {
            MonsterObservation? observation = this._perception.Poll(now);
            if (observation.HasValue)
            {
                MonsterMemory.Track visual = this._memory.Remember(
                    observation.Value
                );
                if (!visual.HasEstimate || now >= this._nextEstimate)
                {
                    this._nextEstimate =
                        now
                        + GameConfiguration.Float(
                            Monster_Brain_EstimateInterval
                        );
                    this.Estimate(visual);
                }
            }

            this._memory.Expire(now);
            if (!this._memory.Contains(this._activeTrack))
            {
                this._activeTrack = null;
            }
        }

        /// <summary>
        /// Handles attack, stun, hit reaction and recovery states before
        /// movement decisions.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="contact">The contact.</param>
        /// <param name="canAttack">The can attack.</param>
        /// <param name="finished">The finished.</param>
        /// <returns>Whether the current state consumed this update.</returns>
        private bool HandleActionState(
            float now,
            bool contact,
            bool canAttack,
            bool finished
        )
        {
            if (this.State == MonsterState.HitReaction)
            {
                this.FinishHitReaction(now, finished);

                return true;
            }

            if (this.State == MonsterState.Stunned)
            {
                if (now >= this._stunUntil)
                {
                    this.Enter(MonsterState.Recover, now);
                }

                return true;
            }

            if (this.State == MonsterState.Recover)
            {
                if (finished || now - this._enteredAt > this._recoveryLimit)
                {
                    this.ResumeBest(now, contact, canAttack);
                }

                return true;
            }

            if (this.State == MonsterState.Attack)
            {
                this.FinishAttack(now, contact, canAttack, finished);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Applies higher-priority perception and attack transitions before the
        /// state update.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="canAttack">The can attack.</param>
        /// <param name="chaseContact">The chase contact.</param>
        /// <returns>Whether the current state consumed this update.</returns>
        private bool HandlePriorityTransition(
            float now,
            bool canAttack,
            bool chaseContact
        )
        {
            if (
                this.State != MonsterState.Patrol
                && this.State != MonsterState.Alert
                && canAttack
            )
            {
                this.Enter(MonsterState.Attack, now);
                return true;
            }

            if (
                this.State
                    is MonsterState.Investigate
                        or MonsterState.Search
                        or MonsterState.TargetLost
                && chaseContact
            )
            {
                this.Enter(MonsterState.Chase, now);
                return true;
            }

            if (
                this.State is MonsterState.Investigate or MonsterState.Search
                && this._activeTrack == null
            )
            {
                this._activeTrack = this._memory.Best;
                this.Enter(
                    this._activeTrack == null
                        ? MonsterState.Patrol
                        : MonsterState.Investigate,
                    now
                );
                return true;
            }

            return false;
        }

        /// <summary>Advances the monster's patrol state.</summary>
        /// <param name="now">The now.</param>
        /// <param name="contact">The contact.</param>
        /// <param name="noise">The noise.</param>
        /// <param name="failed">The failed.</param>
        private void UpdatePatrol(
            float now,
            bool contact,
            bool noise,
            bool failed
        )
        {
            if (contact || noise)
            {
                this._activeTrack = this._memory.Best;
                this.Enter(MonsterState.Alert, now);
            }
            else if (!this._movement.HasPath || failed)
            {
                this.ChoosePatrol();
            }
        }

        /// <summary>Advances the monster's investigate state.</summary>
        /// <param name="now">The now.</param>
        /// <param name="contact">The contact.</param>
        /// <param name="noise">The noise.</param>
        /// <param name="failed">The failed.</param>
        /// <param name="nav">The nav.</param>
        private void UpdateInvestigation(
            float now,
            bool contact,
            bool noise,
            bool failed,
            NavigationSignal? nav
        )
        {
            if (
                contact
                && this._memory.Visual.HasEstimate
                && now >= this._nextRepath
                && (
                    this._activeTrack != this._memory.Visual
                    || Vector3.Distance(
                        this._movement.Destination,
                        this._memory.Visual.Estimated
                    )
                        > GameConfiguration.Float(
                            Monster_Brain_InvestigateRepathDistance
                        )
                )
            )
            {
                this._activeTrack = this._memory.Visual;
                this.MoveToTrack(now);
                return;
            }

            if (
                noise
                && !contact
                && this._memory.Noise != null
                && this._memory.Noise.HasEstimate
                && now >= this._nextRepath
            )
            {
                this._activeTrack = this._memory.Noise;
                this.MoveToTrack(now);
                return;
            }

            if (
                failed
                || nav == NavigationSignal.Arrived
                || now - this._enteredAt > this._profile.InvestigateDuration
            )
            {
                this.Enter(MonsterState.Search, now);
            }
        }

        /// <summary>
        /// Handles arrival, inspection animation and selection of the next
        /// search point.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="nav">The nav.</param>
        /// <param name="finished">The finished.</param>
        /// <param name="failed">The failed.</param>
        private void AdvanceSearch(
            float now,
            NavigationSignal? nav,
            bool finished,
            bool failed
        )
        {
            if (nav == NavigationSignal.Arrived)
            {
                this._visited.Add(this._movement.Position);
                Transform pending = this._approachTarget;
                this._approachTarget = null;
                if (
                    !this.TryInspectOpening(pending)
                    && !this.TryInspectTable(pending)
                )
                {
                    this.Request(
                        this._visited.Count
                            % GameConfiguration.Integer(
                                Monster_Brain_LookDownInterval
                            )
                        == 0
                            ? MonsterBrainConstants.LookDown
                            : MonsterBrainConstants.LookAround
                    );
                }
            }
            else if (
                finished
                || failed
                || (!this._movement.HasPath && !this._animationController.Busy)
            )
            {
                // Attack and chase have already had priority this frame.
                // Regrip only after the open clip has released the door.
                if (this.TryCloseInspectedLocker(finished))
                {
                    return;
                }

                this._facingInspection = false;
                this._approachTarget = null;
                if (!this.ChooseSearchPoint())
                {
                    this._memory.Forget(this._activeTrack);
                    this.Enter(MonsterState.Patrol, now);
                }
            }
        }

        /// <summary>Returns to a released door after inspection.</summary>
        /// <param name="finished">Whether the opening completed.</param>
        /// <returns>Whether a new closing action owns the arm.</returns>
        private bool TryCloseInspectedLocker(bool finished)
        {
            MonsterOpening panel = this._inspectedPanel;
            this._inspectedPanel = null;
            if (!finished || !panel || !panel.CanClose)
            {
                return false;
            }

            this._actionToken = this._animationController.RequestClosing(panel);
            return this._actionToken != 0;
        }

        /// <summary>Advances the monster's search state.</summary>
        /// <param name="now">The now.</param>
        /// <param name="contact">The contact.</param>
        /// <param name="noise">The noise.</param>
        /// <param name="nav">The nav.</param>
        /// <param name="finished">The finished.</param>
        /// <param name="failed">The failed.</param>
        private void UpdateSearch(
            float now,
            bool contact,
            bool noise,
            NavigationSignal? nav,
            bool finished,
            bool failed
        )
        {
            if (
                contact
                && this._memory.Visual.HasEstimate
                && (
                    this._activeTrack != this._memory.Visual
                    || Vector3.Distance(
                        this._searchCenter,
                        this._memory.Visual.Estimated
                    )
                        > GameConfiguration.Float(
                            Monster_Brain_SearchRepathDistance
                        )
                )
            )
            {
                this._activeTrack = this._memory.Visual;
                this.Enter(MonsterState.Investigate, now);
                return;
            }

            if (
                noise
                && !contact
                && this._memory.Noise != null
                && this._memory.Noise.HasEstimate
            )
            {
                this._activeTrack = this._memory.Noise;
                this.Enter(MonsterState.Investigate, now);
                return;
            }

            if (now - this._enteredAt > this._profile.SearchDuration)
            {
                this._memory.Forget(this._activeTrack);
                this.Enter(MonsterState.Patrol, now);
                return;
            }

            this.AdvanceSearch(now, nav, finished, failed);
        }

        /// <summary>
        /// Updates the chase destination when the visual estimate has moved or
        /// navigation failed.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="failed">The failed.</param>
        private void RepathChase(float now, bool failed)
        {
            if (
                this._activeTrack.HasEstimate
                && now >= this._nextRepath
                && (
                    !this._movement.HasPath
                    || failed
                    || Vector3.Distance(
                        this._movement.Destination,
                        this._activeTrack.Estimated
                    )
                        > GameConfiguration.Float(
                            Monster_Brain_ChaseRepathDistance
                        )
                )
            )
            {
                this.MoveToTrack(now);
            }
        }

        /// <summary>Advances the monster's chase state.</summary>
        /// <param name="now">The now.</param>
        /// <param name="contact">The contact.</param>
        /// <param name="failed">The failed.</param>
        private void UpdateChase(float now, bool contact, bool failed)
        {
            if (contact)
            {
                this._lostAt = -1f;
                this._activeTrack = this._memory.Visual;
                this.RepathChase(now, failed);
            }
            else
            {
                if (this._lostAt < 0f)
                {
                    this._lostAt = now;
                }

                if (
                    now - this._lostAt >= this._profile.ChasePersistence
                    || failed
                )
                {
                    this.Enter(MonsterState.TargetLost, now);
                }
            }
        }

        /// <summary>Advances the monster's targetlost state.</summary>
        /// <param name="now">The now.</param>
        /// <param name="finished">The finished.</param>
        private void UpdateTargetLost(float now, bool finished)
        {
            if (finished)
            {
                this.Enter(
                    this._activeTrack != null && this._activeTrack.HasEstimate
                        ? MonsterState.Search
                        : MonsterState.Patrol,
                    now
                );
            }
        }

        /// <summary>
        /// Enters a new state, resets transient movement and animation state,
        /// and requests the state-specific behavior.
        /// </summary>
        /// <param name="state">The state.</param>
        /// <param name="now">The current time in seconds.</param>
        private void Enter(MonsterState state, float now)
        {
            this.CancelHidingInspection();
            this.State = state;
            this._holdingPlayer = false;
            this._enteredAt = now;
            this._actionFinished = false;
            this._navigationSignal = null;
            this._movement.Stop();
            this._animationController.Cancel();
            this._inspectedPanel = null;
            this._facingInspection = false;
            this._approachTarget = null;
            switch (state)
            {
                case MonsterState.Patrol:
                    this._activeTrack = null;
                    this.ChoosePatrol();
                    break;
                case MonsterState.Alert:
                    this.Request(MonsterBrainConstants.Alert);
                    break;
                case MonsterState.Investigate:
                    this.MoveToTrack(now);
                    break;
                case MonsterState.Search:
                    this._activeTrack ??= this._memory.Best;
                    this._searchCenter =
                        this._activeTrack != null
                        && this._activeTrack.HasEstimate
                            ? this._activeTrack.Estimated
                            : this._movement.Position;
                    this._visited.Clear();
                    this.Request(MonsterBrainConstants.LookAround);
                    break;
                case MonsterState.Chase:
                    this._activeTrack = this._memory.Visual;
                    this._lostAt = -1f;
                    this.MoveToTrack(now);
                    break;
                case MonsterState.Attack:
                    this._attackHit = false;
                    this._nextAttack = now + this._profile.AttackCooldown;
                    this._finalAttack = this.LethalHit;
                    this.Request(
                        this._finalAttack
                            ? MonsterAnimationConstants.Final
                            : MonsterAnimationConstants.Backhand
                    );
                    break;
                case MonsterState.TargetLost:
                    this._activeTrack =
                        this._memory.Visual ?? this._activeTrack;
                    this.Request(MonsterBrainConstants.TargetLost);
                    break;
                case MonsterState.HitReaction:
                    // Only the completed sequence starts the stun timer.
                    if (this._pendingStunDuration > 0f)
                    {
                        this._actionToken =
                            this._animationController.RequestSequence(
                                new[]
                                {
                                    MonsterBrainConstants.HitReaction,
                                    MonsterBrainConstants.HitToStunned,
                                }
                            );
                    }
                    else
                    {
                        this.Request(MonsterBrainConstants.HitReaction);
                    }

                    break;
                case MonsterState.Stunned:
                    this._stunUntil = now + this._pendingStunDuration;
                    this._actionToken = this._animationController.Request(
                        MonsterBrainConstants.Stunned,
                        true
                    );
                    break;
                case MonsterState.Recover:
                    this._recoveryLimit = (
                        this._pendingStunDuration > 0f
                    ) switch
                    {
                        true => GameConfiguration.Float(
                            Monster_Brain_Recovery_StunnedTimeout
                        ),
                        false => GameConfiguration.Float(
                            Monster_Brain_Recovery_HitTimeout
                        ),
                    };
                    if (this._pendingStunDuration > 0f)
                    {
                        this.Request(MonsterBrainConstants.StunRecovery);
                    }
                    else
                    {
                        this.Request(MonsterBrainConstants.Idle);
                    }

                    this._pendingStunDuration = 0f;
                    break;
            }

            Debug.Log(
                GameConfiguration.Format(TextId.Monster_StateChanged, state)
            );
            this.StateChanged?.Invoke(state);
        }

        /// <summary>Resumes best.</summary>
        /// <param name="now">The current time in seconds.</param>
        /// <param name="contact">Whether to use contact.</param>
        /// <param name="canAttack">Whether to use can attack.</param>
        private void ResumeBest(float now, bool contact, bool canAttack)
        {
            if (canAttack)
            {
                this.Enter(MonsterState.Attack, now);
                return;
            }

            if (
                contact
                && this._memory.Visual.Observation.Band >= VisualBand.Chase
            )
            {
                this.Enter(MonsterState.Chase, now);
                return;
            }

            this._activeTrack = this._memory.Best;
            this.Enter(
                this._activeTrack == null
                    ? MonsterState.Patrol
                    : MonsterState.Investigate,
                now
            );
        }

        /// <summary>Computes estimate.</summary>
        /// <param name="track">The track.</param>
        private void Estimate(MonsterMemory.Track track)
        {
            MonsterObservation obs = track.Observation;
            if (
                obs.Direction.sqrMagnitude
                < GameConfiguration.Float(
                    Monster_Brain_Estimate_DirectionEpsilon
                )
            )
            {
                return;
            }

            float distance =
                obs.Kind == ObservationKind.Hearing
                    ? this._profile.NoiseEstimate
                    : obs.Band switch
                    {
                        VisualBand.Attack => this._profile.AttackDistance
                            * GameConfiguration.Float(
                                Monster_Brain_Estimate_AttackMultiplier
                            ),
                        VisualBand.Chase => (
                            this._profile.AttackDistance
                            + this._profile.ChaseDistance
                        )
                            * GameConfiguration.Float(
                                Monster_Brain_Estimate_ChaseMultiplier
                            ),
                        _ => (
                            this._profile.ChaseDistance
                            + this._profile.InvestigateDistance
                        )
                            * GameConfiguration.Float(
                                Monster_Brain_Estimate_InvestigateMultiplier
                            ),
                    };
            foreach (
                float factor in new[]
                {
                    1f,
                    GameConfiguration.Float(
                        Monster_Brain_Estimate_NearMultiplier
                    ),
                    GameConfiguration.Float(
                        Monster_Brain_Estimate_FarMultiplier
                    ),
                    GameConfiguration.Float(
                        Monster_Brain_Estimate_VeryNearMultiplier
                    ),
                }
            )
            {
                foreach (
                    float yaw in new[]
                    {
                        0f,
                        -GameConfiguration.Float(
                            Monster_Brain_Estimate_LeftAngle
                        ),
                        GameConfiguration.Float(
                            Monster_Brain_Estimate_RightAngle
                        ),
                        -GameConfiguration.Float(
                            Monster_Brain_Estimate_WideLeftAngle
                        ),
                        GameConfiguration.Float(
                            Monster_Brain_Estimate_WideRightAngle
                        ),
                    }
                )
                {
                    Vector3 candidate =
                        obs.Origin
                        + (
                            Quaternion.Euler(0, yaw, 0)
                            * obs.Direction
                            * (distance * factor)
                        );
                    if (
                        !this._graph.TryProject(
                            candidate,
                            GameConfiguration.Float(
                                Monster_Brain_Estimate_ProjectionRadius
                            ),
                            out Vector3 estimate
                        )
                    )
                    {
                        continue;
                    }

                    if (
                        !this._graph.TryPath(
                            this._movement.Position,
                            estimate,
                            this._scratchPath
                        )
                    )
                    {
                        continue;
                    }

                    track.Estimated = estimate;
                    track.HasEstimate = true;
                    return;
                }
            }
        }

        /// <summary>Moves to track.</summary>
        /// <param name="now">The current time in seconds.</param>
        private void MoveToTrack(float now)
        {
            this._nextRepath =
                now + GameConfiguration.Float(Monster_Brain_RepathInterval);
            if (this._activeTrack != null && this._activeTrack.HasEstimate)
            {
                this._movement.MoveTo(this._activeTrack.Estimated);
            }
            else
            {
                this._navigationSignal = NavigationSignal.Unreachable;
            }
        }

        /// <summary>
        /// Selects a reachable patrol destination while avoiding the recently
        /// visited positions.
        /// </summary>
        private void ChoosePatrol()
        {
            int iInput =
                this._graph.Count
                * MonsterBrainConstants.ChoosePatrolMinArgument2;
            for (
                int i = 0;
                i
                    < Mathf.Min(
                        MonsterBrainConstants.ChoosePatrolMinArgument1,
                        iInput
                    );
                i++
            )
            {
                Vector3 point = this._graph.Centers[
                    UnityEngine.Random.Range(0, this._graph.Count)
                ];
                if (
                    Vector3.Distance(point, this._movement.Position)
                        < GameConfiguration.Float(
                            Monster_Brain_Patrol_MinDistance
                        )
                    || this._patrolHistory.Exists(p =>
                        Vector3.Distance(p, point)
                        < GameConfiguration.Float(
                            Monster_Brain_Patrol_HistoryDistance
                        )
                    )
                )
                {
                    continue;
                }

                if (!this._movement.MoveTo(point))
                {
                    continue;
                }

                this._patrolHistory.Add(point);
                if (
                    this._patrolHistory.Count
                    > GameConfiguration.Integer(
                        Monster_Brain_Patrol_HistorySize
                    )
                )
                {
                    this._patrolHistory.RemoveAt(0);
                }

                this._navigationSignal = null;
                return;
            }

            this._patrolHistory.Clear();
        }

        /// <summary>Chooses search point.</summary>
        /// <returns>Whether the stated condition holds.</returns>
        private bool ChooseSearchPoint()
        {
            int first = UnityEngine.Random.Range(0, this._graph.Count);
            for (int i = 0; i < this._graph.Count; i++)
            {
                Vector3 point = this._graph.Centers[
                    (first + i) % this._graph.Count
                ];
                if (
                    Vector3.Distance(point, this._searchCenter)
                        > this._profile.SearchRadius
                    || Vector3.Distance(point, this._movement.Position)
                        < GameConfiguration.Float(
                            Monster_Brain_Search_MinDistance
                        )
                    || this._visited.Exists(p =>
                        Vector3.Distance(p, point)
                        < GameConfiguration.Float(
                            Monster_Brain_Search_VisitedDistance
                        )
                    )
                )
                {
                    continue;
                }

                if (!this._movement.MoveTo(point))
                {
                    continue;
                }

                this._navigationSignal = null;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Only articulated furniture exposes a usable handle.
        /// </summary>
        /// <param name="pending">Target of the completed approach.</param>
        /// <returns>Whether a pull or approach was started.</returns>
        private bool TryInspectOpening(Transform pending)
        {
            foreach (MonsterOpening grip in this._openings)
            {
                if (
                    !grip
                    || grip.Inspected
                    || !grip.isActiveAndEnabled
                    || grip.GetComponentInParent<HidingSpot>()
                )
                {
                    continue;
                }

                Vector3 point = grip.transform.position;
                Vector3 local = this._room.InverseTransformPoint(point);
                if (!this.CanInspect(grip.transform, pending, local.y))
                {
                    continue;
                }

                local.y = this._movement.Position.y;
                if (
                    this.Approach(
                        grip.transform,
                        local,
                        pending,
                        out bool ready
                    )
                )
                {
                    return true;
                }

                if (!ready)
                {
                    continue;
                }

                int token = grip.CanClose
                    ? this._animationController.RequestClosing(grip)
                    : this._animationController.RequestOpening(grip);
                if (token == 0)
                {
                    continue;
                }

                this._actionToken = token;
                this._inspectedPanel = grip;
                this._inspectionFacing = local;
                this._facingInspection = true;
                return true;
            }

            return false;
        }

        /// <summary>Attempts to inspect table.</summary>
        /// <returns>Whether the operation succeeded.</returns>
        /// <param name="pending">Target of the completed approach.</param>
        private bool TryInspectTable(Transform pending)
        {
            foreach (BoxCollider table in this._tables)
            {
                if (
                    !table
                    || !table.enabled
                    || table.isTrigger
                    || !table.gameObject.activeInHierarchy
                    || (pending && pending != table.transform)
                )
                {
                    continue;
                }

                Vector3 nearest = this._room.InverseTransformPoint(
                    table.ClosestPoint(
                        this.transform.position
                            + (
                                Vector3.up
                                * GameConfiguration.Float(
                                    Monster_Brain_InspectTable_EyeHeight
                                )
                            )
                    )
                );

                // ClosestPoint may return the query itself inside a tall box.
                // Measure the actual top in its own frame, including rotation.
                Vector3 surface = table.transform.InverseTransformPoint(
                    this._room.TransformPoint(nearest)
                );
                surface.y =
                    table.center.y + (table.size.y * UnitConstants.Half);
                nearest = this._room.InverseTransformPoint(
                    table.transform.TransformPoint(surface)
                );
                if (!this.InWorkingRange(nearest.y))
                {
                    continue;
                }

                nearest.y = this._movement.Position.y;
                if (
                    this.Approach(
                        table.transform,
                        nearest,
                        pending,
                        out bool ready,
                        true
                    )
                )
                {
                    return true;
                }

                if (
                    !ready
                    || !MonsterRoomContacts.HasInspectionSpace(
                        this.transform,
                        table,
                        this._roomBoxes
                    )
                )
                {
                    continue;
                }

                this._inspectionFacing = nearest;
                this._facingInspection = true;
                this.Request(MonsterBrainConstants.LookUnderTable);
                this._animationController.SetTableSupport(table);
                return true;
            }

            return false;
        }

        /// <summary>Keep the original grip after approaching.</summary>
        /// <param name="grip">World grip frame.</param>
        /// <param name="pending">Previous target, if any.</param>
        /// <param name="rise">Room-local contact elevation.</param>
        /// <returns>Whether a grip is eligible for inspection.</returns>
        private bool CanInspect(Transform grip, Transform pending, float rise)
        {
            if (!this.InWorkingRange(rise))
            {
                return false;
            }

            Vector3 direction = grip.position - this.transform.position;
            MonsterPanel panel = grip.GetComponentInParent<MonsterPanel>();
            if (
                panel
                && Vector3.Dot(panel.transform.parent.forward, direction) <= 0f
            )
            {
                return false;
            }

            return pending
                ? pending == grip
                : Vector3.Dot(this.transform.forward, direction) > 0f;
        }

        /// <summary>Rejects shelves outside the standing envelope.</summary>
        /// <param name="height">Room-local contact elevation.</param>
        /// <returns>Whether a standing inspection is possible.</returns>
        private bool InWorkingRange(float height)
        {
            float rise = height - this._movement.Position.y;
            return rise
                    >= GameConfiguration.Float(Monster_Animation_Reach_MinGrip)
                && rise
                    <= GameConfiguration.Float(Monster_Animation_Reach_MaxGrip);
        }

        /// <summary>
        /// Use the normal A* movement owner for one short approach. Never
        /// slide the visual root or request the same unreachable stance twice.
        /// </summary>
        /// <param name="target">Owner of the contact.</param>
        /// <param name="point">Projection on the navigation plane.</param>
        /// <param name="pending">Target of the previous approach.</param>
        /// <param name="ready">Whether to start the clip in place.</param>
        /// <param name="table">Reserve room for the inspection dip.</param>
        /// <returns>Whether a new path is running.</returns>
        private bool Approach(
            Transform target,
            Vector3 point,
            Transform pending,
            out bool ready,
            bool table = false
        )
        {
            Vector3 offset = this._movement.Position - point;
            float distance = offset.magnitude;
            float stance = GameConfiguration.Float(
                table
                    ? Monster_Animation_Contact_TableStance
                    : Monster_Animation_Reach_Stance
            );
            float slack = GameConfiguration.Float(
                Monster_Animation_Reach_StanceSlack
            );
            ready =
                (!table || Mathf.Abs(distance - stance) <= slack)
                && distance
                    >= GameConfiguration.Float(
                        Monster_Brain_InspectTable_MinDistance
                    )
                && distance
                    <= GameConfiguration.Float(
                        Monster_Brain_InspectTable_MaxDistance
                    );
            if (
                pending
                || Mathf.Abs(distance - stance) <= slack
                || distance
                    > GameConfiguration.Float(Monster_Animation_Reach_Approach)
                || distance
                    <= GameConfiguration.Float(
                        Monster_Animation_Contact_Epsilon
                    )
            )
            {
                return false;
            }

            Vector3 goal = point + (offset.normalized * stance);
            if (
                !this._graph.TryPath(
                    this._movement.Position,
                    goal,
                    this._scratchPath
                )
                || this._scratchPath.Count == 0
                || Vector3.Distance(this._scratchPath[^1], goal) > slack
                || !this._movement.MoveTo(goal)
            )
            {
                return false;
            }

            this._approachTarget = target;
            this._facingInspection = false;
            this._navigationSignal = null;
            return true;
        }

        /// <summary>Requests.</summary>
        /// <param name="clip">The clip.</param>
        private void Request(string clip) =>
            this._actionToken = this._animationController.Request(clip);

        /// <summary>Handles navigation.</summary>
        /// <param name="signal">The signal.</param>
        private void OnNavigation(NavigationSignal signal) =>
            this._navigationSignal = signal;

        /// <summary>Handles animation.</summary>
        /// <param name="signal">The signal.</param>
        private void OnAnimation(MonsterAnimationSignal signal)
        {
            if (!this._playing || signal.ActionId != this._actionToken)
            {
                return;
            }

            if (signal.Kind == AnimationSignalKind.Finished)
            {
                this._actionFinished = true;
                if (this._holdingPlayer)
                {
                    this._holdingPlayer = false;
                    this.PlayerHit?.Invoke();
                }
            }

            if (
                signal.Kind == AnimationSignalKind.AttackHit
                && this.State == MonsterState.Attack
                && !this._attackHit
            )
            {
                this._attackHit = true;
                if (!this._perception.CheckAttack())
                {
                    this._animationController.ReleaseMiss();
                    return;
                }

                if (!this._finalAttack)
                {
                    this._animationController.StrikeContact();
                }

                // Validate at impact, then keep the hand on the tracked
                // player until the death screen replaces this action.
                this._holdingPlayer = this._finalAttack;
                this.PlayerContact?.Invoke(this._finalAttack);
                if (!this._finalAttack)
                {
                    this.PlayerHit?.Invoke();
                }
            }
        }

        /// <summary>Handles noise.</summary>
        /// <param name="noise">The noise.</param>
        private void OnNoise(NoiseEvent noise)
        {
            if (
                !this._initialized
                || !this._playing
                || Time.time < this._nextNoise
            )
            {
                return;
            }

            MonsterObservation? observation = this._perception.Hear(
                noise,
                Time.time
            );
            if (!observation.HasValue)
            {
                return;
            }

            this._nextNoise =
                Time.time
                + GameConfiguration.Float(Monster_Brain_NoiseInterval);
            MonsterMemory.Track track = this._memory.Remember(
                observation.Value
            );
            track.HasEstimate = false;
            if (
                noise.Kind == NoiseKind.ThrownItem
                && this._graph.TryProject(
                    this._room.InverseTransformPoint(noise.Position),
                    GameConfiguration.Float(Items_Impact_ThrowProjection),
                    out Vector3 landing
                )
            )
            {
                // This is the location of the audible impact, never the player.
                track.Estimated = landing;
                track.HasEstimate = true;
            }
            else
            {
                this.Estimate(track);
            }

            this._noisePending = track.HasEstimate;
#if UNITY_EDITOR
            this.ObservationHeard?.Invoke(noise.Position);
#endif
        }

        /// <summary>Handles impact.</summary>
        /// <param name="impact">The impact.</param>
        private void OnImpact(ImpactEvent impact)
        {
            if (
                !this._initialized
                || !this._playing
                || !impact.Target
                || !impact.Target.transform.IsChildOf(this.transform)
                || this.State
                    is MonsterState.Stunned
                        or MonsterState.HitReaction
            )
            {
                return;
            }

            ImpactRule selected = default;
            foreach (ImpactRule rule in impact.Rules)
            {
                if (
                    rule.Effect > selected.Effect
                    && impact.Strength
                        >= rule.MinImpactStrength
                            * this._profile.ImpactThresholdMultiplier
                )
                {
                    selected = rule;
                }
            }

            if (selected.Effect == ImpactEffect.None)
            {
                return;
            }

            if (selected.Effect == ImpactEffect.Slow)
            {
                float maxInput =
                    Time.time
                    + (
                        selected.Duration * this._profile.SlowDurationMultiplier
                    );
                this._slowUntil = Mathf.Max(this._slowUntil, maxInput);
                return;
            }

            if (
                selected.Effect == ImpactEffect.Reaction
                && this.State == MonsterState.Attack
                && this._attackHit
            )
            {
                return;
            }

            this._pendingStunDuration =
                selected.Effect == ImpactEffect.Stun
                    ? this.StunDuration(selected.Duration)
                    : 0f;
            this.Enter(MonsterState.HitReaction, Time.time);
        }

        /// <summary>Applies the current difficulty to a base stun.</summary>
        /// <param name="seconds">Duration authored for the impact.</param>
        /// <returns>The effective stun duration in seconds.</returns>
        private float StunDuration(float seconds) =>
            Mathf.Max(
                GameConfiguration.Float(Monster_Brain_MinStunDuration),
                seconds * this._profile.StunDurationMultiplier
            );

        /// <summary>
        /// Selects the next attack or pursuit state when the attack animation
        /// finishes.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="contact">The contact.</param>
        /// <param name="canAttack">The can attack.</param>
        /// <param name="finished">The finished.</param>
        private void FinishAttack(
            float now,
            bool contact,
            bool canAttack,
            bool finished
        )
        {
            if (finished)
            {
                if (canAttack)
                {
                    this.Enter(MonsterState.Attack, now);
                }
                else if (contact)
                {
                    this.Enter(MonsterState.Chase, now);
                }
                else
                {
                    this.Enter(MonsterState.TargetLost, now);
                }
            }
        }

        /// <summary>
        /// Selects the stunned or recovery state after the hit reaction.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="finished">The finished.</param>
        private void FinishHitReaction(float now, bool finished)
        {
            if (finished)
            {
                if (this._pendingStunDuration > 0f)
                {
                    this.Enter(MonsterState.Stunned, now);
                }
                else
                {
                    this.Enter(MonsterState.Recover, now);
                }
            }
        }
    }
}
