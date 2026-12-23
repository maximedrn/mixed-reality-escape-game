using System;
using RoomGeneration.Events;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    [DisallowMultipleComponent]
    public sealed class MonsterPerception : MonoBehaviour
    {
        private const float MinDirectionDistance = 0.00001f;

        [SerializeField]
        private DifficultyProfile _difficulty;

        private RaycastHit[] _hits = new RaycastHit[8];
        private Transform _eye;
        private Transform _playerRoot;
        private Transform _playerPoint;
        private double? _visibleSince;
        private Vector3? _sightEnd;
        private Observation? _heardForGizmos;

        public bool IsPlayerVisible { get; private set; }
        public Observation? CurrentVisualObservation { get; private set; }

        internal DifficultyProfile Difficulty => _difficulty;

        public event Action<Observation> Observed;

        internal void Initialize(
            Transform eye,
            Transform playerRoot,
            Transform playerPoint,
            DifficultyProfile difficulty
        )
        {
            _difficulty = difficulty;
            _eye = eye;
            _playerRoot = playerRoot;
            _playerPoint = playerPoint;
        }

        internal bool HasConfirmedAttackSight() =>
            IsPlayerVisible
            && CurrentVisualObservation?.VisualBand == VisualBand.Attack
            && TrySeePlayer(out _, out VisualBand currentBand)
            && currentBand == VisualBand.Attack;

        private void OnEnable() => GameEvents.Noise += Hear;

        private void OnDisable()
        {
            GameEvents.Noise -= Hear;
            _visibleSince = null;
            _sightEnd = null;
            _heardForGizmos = null;
            IsPlayerVisible = false;
            CurrentVisualObservation = null;
        }

        private void LateUpdate()
        {
            double now = Time.timeAsDouble;
            bool visible = TrySeePlayer(out Vector3 direction, out VisualBand band);
            if (
                (!visible || !IsPlayerVisible)
                && CurrentVisualObservation is Observation last
                && now - last.Timestamp >= _difficulty.VisionLoseDelay
            )
            {
                CurrentVisualObservation = null;
            }

            IsPlayerVisible = visible;
            if (!visible)
            {
                _visibleSince = null;
                return;
            }

            _visibleSince ??= now;
            if (!CurrentVisualObservation.HasValue && now - _visibleSince.Value < _difficulty.VisionAcquireDelay)
            {
                return;
            }

            var observation = new Observation(StimulusKind.Vision, transform.position, direction, now, band);
            CurrentVisualObservation = observation;
            Observed?.Invoke(observation);
        }

        private bool TrySeePlayer(out Vector3 direction, out VisualBand band)
        {
            direction = default;
            band = default;
            _sightEnd = null;
            if (!_eye || !_playerRoot || !_playerPoint || !_playerPoint.gameObject.activeInHierarchy)
            {
                return false;
            }

            Vector3 offset = _playerPoint.position - _eye.position;
            float distance = offset.magnitude;
            if (distance <= MinDirectionDistance || distance > _difficulty.InvestigateDistance)
            {
                return false;
            }

            direction = offset / distance;
            float coneThreshold = Mathf.Cos(_difficulty.VisionFov * 0.5f * Mathf.Deg2Rad);
            if (Vector3.Dot(_eye.forward, direction) < coneThreshold || IsOccluded(direction, distance))
            {
                return false;
            }

            band = VisualBand.Investigate;
            if (distance <= _difficulty.AttackDistance)
            {
                band = VisualBand.Attack;
            }
            else if (distance <= _difficulty.ChaseDistance)
            {
                band = VisualBand.Chase;
            }

            return true;
        }

        private bool IsOccluded(Vector3 direction, float distance)
        {
            Vector3 origin = _eye.position;
            int count;
            while (
                (
                    count = Physics.RaycastNonAlloc(
                        origin,
                        direction,
                        _hits,
                        distance,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore
                    )
                ) == _hits.Length
            )
            {
                // A full buffer can omit the nearest obstacle.
                Array.Resize(ref _hits, _hits.Length * 2);
            }

            float closest = distance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (
                    hit.distance < closest
                    && !hit.transform.IsChildOf(transform)
                    && !hit.transform.IsChildOf(_playerRoot)
                )
                {
                    closest = hit.distance;
                }
            }

            _sightEnd = origin + (direction * closest);
            return closest < distance;
        }

        private void Hear(NoiseEvent noise)
        {
            if (
                !float.IsFinite(noise.Intensity)
                || noise.Intensity < _difficulty.HearingThreshold
                || BelongsToMonster(noise.Origin)
                || BelongsToMonster(noise.Target)
            )
            {
                return;
            }

            Vector3 observerPosition = transform.position;
            Vector3 offset = noise.Position - observerPosition;
            float distance = offset.magnitude;
            if (!float.IsFinite(distance) || distance <= MinDirectionDistance || distance > _difficulty.HearingRange)
            {
                return;
            }

            var observation = new Observation(
                StimulusKind.Hearing,
                observerPosition,
                offset / distance,
                Time.timeAsDouble,
                intensity: noise.Intensity
            );
            _heardForGizmos = observation;
            Observed?.Invoke(observation);
        }

        private bool BelongsToMonster(GameObject source) => source && source.transform.IsChildOf(transform);

        private void OnDrawGizmosSelected()
        {
            if (!_eye)
            {
                return;
            }

            DrawBand(_difficulty.AttackDistance, new Color(1f, 0.25f, 0.2f));
            DrawBand(_difficulty.ChaseDistance, new Color(1f, 0.65f, 0.1f));
            DrawBand(_difficulty.InvestigateDistance, Color.cyan);

            if (_sightEnd is Vector3 end)
            {
                Gizmos.color = IsPlayerVisible ? Color.green : Color.red;
                Gizmos.DrawLine(_eye.position, end);
            }

            if (CurrentVisualObservation is Observation visual)
            {
                Gizmos.color = IsPlayerVisible ? Color.green : Color.gray;
                Gizmos.DrawRay(visual.ObserverPosition, visual.Direction * 1.2f);
            }

            if (_heardForGizmos is Observation heard && Time.timeAsDouble - heard.Timestamp < 2d)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawRay(heard.ObserverPosition, heard.Direction * 1.2f);
            }
        }

        private void DrawBand(float distance, Color color)
        {
            const int segments = 24;
            float halfAngle = _difficulty.VisionFov * 0.5f * Mathf.Deg2Rad;
            float radius = Mathf.Sin(halfAngle) * distance;
            Vector3 origin = _eye.position;
            Vector3 center = origin + (_eye.forward * (Mathf.Cos(halfAngle) * distance));
            Vector3 previous = center + (_eye.right * radius);
            Gizmos.color = color;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                Vector3 radial = (_eye.right * Mathf.Cos(angle)) + (_eye.up * Mathf.Sin(angle));
                Vector3 point = center + (radial * radius);
                Gizmos.DrawLine(previous, point);
                if (i % (segments / 4) == 0)
                {
                    Gizmos.DrawLine(origin, point);
                }

                previous = point;
            }
        }
    }
}
