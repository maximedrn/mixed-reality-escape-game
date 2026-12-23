using UnityEngine;
using MoveStatus = Tohannic.Core.Monster.MonsterController.MoveStatus;
using Track = Tohannic.Core.Monster.MonsterMemory.Track;

namespace Tohannic.Core.Monster
{
    public enum MonsterState
    {
        Patrol,
        Alert,
        Investigate,
        Search,
        Chase,
        TargetLost,
        HitReaction,
        Stunned,
        Recover,
        Attack,
    }

    [DisallowMultipleComponent]
    public sealed class MonsterBrain : MonoBehaviour
    {
        private const float DecisionInterval = 0.15f;
        private const float AlertDuration = 0.35f;
        private const float HitReactionDuration = 0.18f;
        private const float TargetLostDuration = 0.2f;
        private const float RetargetDistance = 0.6f;
        private const float BlockedRetryInterval = 0.75f;

        private static readonly float _sameTrailDot = Mathf.Cos(15f * Mathf.Deg2Rad);

        [SerializeField]
        private MonsterState _state = MonsterState.Patrol;

        private MonsterController _monster;
        private MonsterNavigation _navigation;
        private double _nextDecisionAt;
        private double _stateEndsAt;
        private double _trackTimestamp;
        private StimulusKind _trackKind;
        private Track? _abandonedVisual;
        private Vector3 _zone;
        private Vector3 _searchPoint;
        private Vector3? _lastPatrolPoint;
        private Vector3? _previousPatrolPoint;
        private Vector3? _chaseGoal;
        private double _lastSightAt;
        private double _retryChaseAt;
        private MonsterState _interruptedState;
        private double _interruptedEndsAt;
        private float _stunDuration;
        private double _attackImpactAt;

        public MonsterState State => _state;
        internal bool InterruptsMovement => isActiveAndEnabled && (_state == MonsterState.Attack || IsReactingToImpact);

        private bool IsReactingToImpact =>
            _state is MonsterState.HitReaction or MonsterState.Stunned or MonsterState.Recover;
        private MonsterCombat Combat => _monster.Combat;

        private MonsterPerception Perception => _monster.Perception;
        private MonsterMemory Memory => _monster.Memory;
        private DifficultyProfile Difficulty => Perception.Difficulty;
        private Track? FollowedTrack => _trackKind == StimulusKind.Vision ? Memory.VisualTrack : Memory.NoiseTrack;

        internal void Initialize(MonsterController monster, MonsterNavigation navigation)
        {
            _monster = monster;
            _navigation = navigation;
        }

        internal void InterruptForImpact(float stunDuration)
        {
            if (
                !isActiveAndEnabled
                || IsReactingToImpact
                || (Combat.HasCapturedPlayer && _state != MonsterState.Attack)
            )
            {
                return;
            }

            if (_state == MonsterState.Attack)
            {
                Combat.CancelAttack();
            }

            _interruptedState = _state;
            _interruptedEndsAt = _stateEndsAt;
            _stunDuration = stunDuration;
            _monster.StopMoving();
            _state = MonsterState.HitReaction;
            _stateEndsAt = Time.timeAsDouble + HitReactionDuration;
        }

        private void OnEnable()
        {
            _state = MonsterState.Patrol;
            _nextDecisionAt = 0d;
            _abandonedVisual = null;
            if (_monster)
            {
                _monster.StopMoving();
            }
        }

        private void OnDisable()
        {
            if (_monster)
            {
                Combat.CancelAttack();
                _monster.StopMoving();
            }
        }

        private void Update()
        {
            if (!_monster)
            {
                return;
            }

            if (_state == MonsterState.Alert && BestTrack() is Track stimulus)
            {
                _monster.LookAlong(stimulus.Direction);
            }

            double now = Time.timeAsDouble;
            if (_state == MonsterState.Attack)
            {
                UpdateAttack(now);
                return;
            }

            if (IsReactingToImpact)
            {
                UpdateImpactReaction(now);
                return;
            }

            if (Combat.HasCapturedPlayer || now < _nextDecisionAt)
            {
                return;
            }

            _nextDecisionAt = now + DecisionInterval;
            Observation? contact = Perception.CurrentVisualObservation;
            if (!contact.HasValue)
            {
                _abandonedVisual = null;
            }

            bool seesPlayer = Perception.IsPlayerVisible && contact.HasValue;
            bool canChase = seesPlayer && contact.Value.VisualBand is VisualBand.Chase or VisualBand.Attack;
            if (canChase && _state is MonsterState.Investigate or MonsterState.Search)
            {
                StartChase(now, contact.Value);
                return;
            }

            switch (_state)
            {
                case MonsterState.Patrol:
                    Patrol(now);
                    break;
                case MonsterState.Alert:
                    Alert(now, canChase ? contact : null);
                    break;
                case MonsterState.Investigate:
                    Investigate(now);
                    break;
                case MonsterState.Search:
                    Search(now);
                    break;
                case MonsterState.Chase:
                    Chase(now, contact, seesPlayer);
                    break;
                case MonsterState.TargetLost:
                    TargetLost(now);
                    break;
            }
        }

        private void UpdateImpactReaction(double now)
        {
            if (now < _stateEndsAt)
            {
                return;
            }

            switch (_state)
            {
                case MonsterState.HitReaction when _stunDuration > 0f:
                    _state = MonsterState.Stunned;
                    _stateEndsAt = now + _stunDuration;
                    break;
                case MonsterState.HitReaction:
                case MonsterState.Stunned:
                    _state = MonsterState.Recover;
                    _stateEndsAt = now + Difficulty.RecoveryDuration;
                    break;
                case MonsterState.Recover:
                    ResumeAfterImpact(now);
                    break;
            }
        }

        private void ResumeAfterImpact(double now)
        {
            if (Combat.HasCapturedPlayer)
            {
                ReturnToPatrol();
                return;
            }

            if (
                Perception.IsPlayerVisible
                && Perception.CurrentVisualObservation is Observation sight
                && sight.VisualBand is VisualBand.Chase or VisualBand.Attack
            )
            {
                StartChase(now, sight);
                return;
            }

            Track? priority = BestTrack();
            if (
                _interruptedState == MonsterState.Search
                && FollowedTrack is Track searched
                && priority is Track best
                && best.Kind == searched.Kind
                && best.LastSeenAt <= _trackTimestamp
            )
            {
                if (now < _interruptedEndsAt)
                {
                    _state = MonsterState.Search;
                    _stateEndsAt = _interruptedEndsAt;
                    return;
                }

                Discard(searched);
                priority = BestTrack();
            }

            if (
                !Perception.IsPlayerVisible
                && _interruptedState is MonsterState.Chase or MonsterState.TargetLost or MonsterState.Attack
                && Memory.VisualTrack is Track visual
                && _chaseGoal is Vector3 lastGoal
            )
            {
                StartSearch(now, visual, lastGoal);
                return;
            }

            if (priority is Track track)
            {
                if (Memory.TryEstimateDestination(track.Kind, out Vector3 destination))
                {
                    StartInvestigation(now, track, destination);
                    return;
                }

                Discard(track);
            }

            ReturnToPatrol();
        }

        private void Patrol(double now)
        {
            if (BestTrack().HasValue)
            {
                _monster.StopMoving();
                _state = MonsterState.Alert;
                _stateEndsAt = now + AlertDuration;
                return;
            }

            if (_monster.Status == MoveStatus.Moving)
            {
                return;
            }

            var triangles = _navigation.Graph.Triangles;
            const int attempts = 16;
            Vector3 start = transform.position;
            for (int i = 0; i < attempts; i++)
            {
                Vector3 candidate = triangles[Random.Range(0, triangles.Count)].Center;
                if (
                    (candidate - start).sqrMagnitude < 1.5f * 1.5f
                    || (_lastPatrolPoint is Vector3 last && !HasMoved(candidate, last))
                    || (_previousPatrolPoint is Vector3 previous && !HasMoved(candidate, previous))
                    || !_navigation.TryProjectReachable(start, candidate, out Vector3 destination)
                )
                {
                    continue;
                }

                _previousPatrolPoint = _lastPatrolPoint;
                _lastPatrolPoint = destination;
                _monster.SetDestination(destination, Difficulty.PatrolSpeed);
                return;
            }
        }

        private void Alert(double now, Observation? chaseContact)
        {
            if (now < _stateEndsAt)
            {
                return;
            }

            if (chaseContact is Observation sight)
            {
                StartChase(now, sight);
                return;
            }

            if (BestTrack() is Track track)
            {
                if (Memory.TryEstimateDestination(track.Kind, out Vector3 destination))
                {
                    StartInvestigation(now, track, destination);
                    return;
                }

                Discard(track);
            }

            ReturnToPatrol();
        }

        private void StartInvestigation(double now, Track track, Vector3 destination)
        {
            if (_state != MonsterState.Investigate)
            {
                _stateEndsAt = now + Difficulty.InvestigateDuration;
            }

            _zone = destination;
            _trackKind = track.Kind;
            _trackTimestamp = track.LastSeenAt;
            _state = MonsterState.Investigate;
            _monster.SetDestination(destination, Difficulty.InvestigateSpeed);
        }

        private void Investigate(double now)
        {
            if (now >= _stateEndsAt)
            {
                FinishTrack();
                return;
            }

            if (TryRedirect(now))
            {
                return;
            }

            switch (_monster.Status)
            {
                case MoveStatus.Arrived when FollowedTrack is Track track:
                    StartSearch(now, track, _zone);
                    break;
                case MoveStatus.Unreachable:
                case MoveStatus.Blocked:
                    FinishTrack();
                    break;
                default:
                    if (!FollowedTrack.HasValue)
                    {
                        FinishTrack();
                    }

                    break;
            }
        }

        private void StartSearch(double now, Track track, Vector3 center)
        {
            _zone = center;
            _trackKind = track.Kind;
            _trackTimestamp = track.LastSeenAt;
            _state = MonsterState.Search;
            _stateEndsAt = now + Difficulty.SearchDuration;
            _monster.StopMoving();
            Memory.ResetSearch();
        }

        private void Search(double now)
        {
            if (TryRedirect(now))
            {
                return;
            }

            if (!FollowedTrack.HasValue || now >= _stateEndsAt)
            {
                FinishTrack();
                return;
            }

            switch (_monster.Status)
            {
                case MoveStatus.Moving:
                    return;
                case MoveStatus.Arrived:
                case MoveStatus.Blocked:
                case MoveStatus.Unreachable:
                    // Skip stalled points as well as inspected points for this search.
                    Memory.MarkSearchPointVisited(_searchPoint);
                    break;
            }

            if (Memory.TryGetSearchPoint(_zone, out _searchPoint))
            {
                _monster.SetDestination(_searchPoint, Difficulty.SearchSpeed);
            }
            else
            {
                FinishTrack();
            }
        }

        private bool TryRedirect(double now)
        {
            if (BestTrack() is not Track track || track.LastSeenAt <= _trackTimestamp)
            {
                return false;
            }

            if (!Memory.TryEstimateDestination(track.Kind, out Vector3 destination))
            {
                if (track.Kind == _trackKind)
                {
                    _trackTimestamp = track.LastSeenAt;
                }
                else
                {
                    Discard(track);
                }

                return false;
            }

            if (!HasMoved(destination, _zone))
            {
                _trackKind = track.Kind;
                _trackTimestamp = track.LastSeenAt;
                return false;
            }

            StartInvestigation(now, track, destination);
            return true;
        }

        private void StartChase(double now, Observation sight)
        {
            _state = MonsterState.Chase;
            _chaseGoal = null;
            _retryChaseAt = now;
            _monster.StopMoving();
            Chase(now, sight, true);
        }

        private void Chase(double now, Observation? contact, bool seesPlayer)
        {
            if (contact is Observation sample)
            {
                _lastSightAt = sample.Timestamp;
            }

            if (!seesPlayer)
            {
                // The retained observation already represents the vision-loss grace period.
                if (!contact.HasValue && now >= _lastSightAt + Difficulty.VisionLoseDelay + Difficulty.ChasePersistence)
                {
                    _monster.StopMoving();
                    _state = MonsterState.TargetLost;
                    _stateEndsAt = now + TargetLostDuration;
                }

                return;
            }

            if (Combat.TryBeginAttack(now))
            {
                _monster.StopMoving();
                _state = MonsterState.Attack;
                _stateEndsAt = now + Difficulty.AttackDuration;
                _attackImpactAt = now + Difficulty.AttackImpactTime;
                return;
            }

            if (!Memory.TryEstimateDestination(StimulusKind.Vision, out Vector3 destination))
            {
                return;
            }

            bool stalled = _monster.Status is MoveStatus.Blocked or MoveStatus.Unreachable;
            if (
                _chaseGoal is not Vector3 previous
                || HasMoved(destination, previous)
                || (stalled && now >= _retryChaseAt)
            )
            {
                _chaseGoal = destination;
                _retryChaseAt = now + BlockedRetryInterval;
                _monster.SetDestination(destination, Difficulty.ChaseSpeed);
            }
        }

        private void UpdateAttack(double now)
        {
            if (Combat.HasPendingImpact && now >= _attackImpactAt)
            {
                Combat.ApplyAttackImpact();
            }

            if (_state != MonsterState.Attack || now < _stateEndsAt)
            {
                return;
            }

            if (Combat.HasCapturedPlayer)
            {
                ReturnToPatrol();
            }
            else if (Perception.IsPlayerVisible && Perception.CurrentVisualObservation is Observation sight)
            {
                StartChase(now, sight);
            }
            else
            {
                _state = MonsterState.TargetLost;
                _stateEndsAt = now + TargetLostDuration;
            }
        }

        private void TargetLost(double now)
        {
            if (now < _stateEndsAt)
            {
                return;
            }

            if (Memory.VisualTrack is Track visual && _chaseGoal is Vector3 lastGoal)
            {
                StartSearch(now, visual, lastGoal);
                return;
            }

            if (BestTrack() is Track track)
            {
                if (Memory.TryEstimateDestination(track.Kind, out Vector3 destination))
                {
                    StartSearch(now, track, destination);
                    return;
                }

                Discard(track);
            }

            ReturnToPatrol();
        }

        private Track? BestTrack()
        {
            if (
                Memory.VisualTrack is Track visual
                && (
                    _abandonedVisual is not Track abandoned
                    || visual.VisualBand != abandoned.VisualBand
                    || HasMoved(visual.Origin, abandoned.Origin)
                    || Vector3.Dot(visual.Direction, abandoned.Direction) < _sameTrailDot
                )
            )
            {
                return visual;
            }

            return Memory.NoiseTrack;
        }

        private void FinishTrack()
        {
            if (FollowedTrack is Track track)
            {
                Discard(track);
            }

            ReturnToPatrol();
        }

        private void Discard(Track track)
        {
            if (track.Kind == StimulusKind.Vision)
            {
                _abandonedVisual = track;
            }

            Memory.InvalidateTrack(track.Kind);
        }

        private void ReturnToPatrol()
        {
            _monster.StopMoving();
            Memory.ResetSearch();
            _state = MonsterState.Patrol;
        }

        private static bool HasMoved(Vector3 a, Vector3 b) =>
            (a - b).sqrMagnitude >= RetargetDistance * RetargetDistance;
    }
}
