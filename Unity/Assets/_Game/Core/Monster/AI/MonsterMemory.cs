using System.Collections.Generic;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MonsterPerception))]
    public sealed class MonsterMemory : MonoBehaviour
    {
        public readonly struct Track
        {
            internal Track(Observation observation)
            {
                Kind = observation.Kind;
                Origin = observation.ObserverPosition;
                Direction = observation.Direction;
                LastSeenAt = observation.Timestamp;
                VisualBand = observation.VisualBand;
            }

            public StimulusKind Kind { get; }
            public Vector3 Origin { get; }
            public Vector3 Direction { get; }
            public double LastSeenAt { get; }
            public VisualBand? VisualBand { get; }
        }

        private const float SearchPointSpacing = 0.25f;
        private const float MinDirectionSquared = 0.000001f;

        private static readonly float[] _distanceSamples = { 0.5f, 0.25f, 0.75f };
        private static readonly float[] _angleSamples = { 0f, 15f, -15f };
        private static readonly float _minimumHeadingDot = Mathf.Cos(25f * Mathf.Deg2Rad);

        private readonly List<Vector3> _visitedSearchPoints = new();
        private MonsterPerception _perception;
        private MonsterNavigation _navigation;
        private Track? _visualTrack;
        private Track? _noiseTrack;

        public Track? VisualTrack => Unexpired(_visualTrack, _perception.Difficulty.VisualMemoryDuration);
        public Track? NoiseTrack => Unexpired(_noiseTrack, _perception.Difficulty.NoiseMemoryDuration);

        internal void Initialize(MonsterNavigation navigation) => _navigation = navigation;

        public bool TryEstimateDestination(StimulusKind kind, out Vector3 destination)
        {
            destination = default;
            Track? track = kind == StimulusKind.Vision ? VisualTrack : NoiseTrack;
            if (track is not Track value || _navigation == null)
            {
                return false;
            }

            Vector3 heading = Vector3.ProjectOnPlane(value.Direction, Vector3.up);
            if (heading.sqrMagnitude < MinDirectionSquared)
            {
                return false;
            }

            heading.Normalize();
            (float near, float far) = DistanceRange(value);
            Vector3 start = transform.position;
            foreach (float angle in _angleSamples)
            {
                Vector3 ray = Quaternion.AngleAxis(angle, Vector3.up) * heading;
                foreach (float fraction in _distanceSamples)
                {
                    Vector3 candidate = value.Origin + (ray * Mathf.Lerp(near, far, fraction));
                    if (!_navigation.TryProjectReachable(start, candidate, out Vector3 projected))
                    {
                        continue;
                    }

                    Vector3 offset = Vector3.ProjectOnPlane(projected - value.Origin, Vector3.up);
                    if (Vector3.Dot(offset.normalized, heading) >= _minimumHeadingDot)
                    {
                        destination = projected;
                        return true;
                    }
                }
            }

            return false;
        }

        public bool TryGetSearchPoint(Vector3 center, out Vector3 point)
        {
            point = default;
            float radius = _perception.Difficulty.SearchRadius;
            if (_navigation == null || radius < SearchPointSpacing)
            {
                return false;
            }

            const int directions = 8;
            Vector3 start = transform.position;
            for (int ring = 1; ring <= 2; ring++)
            {
                for (int i = 0; i < directions; i++)
                {
                    float angle = (i + ((ring - 1) * 0.5f)) * (2f * Mathf.PI / directions);
                    Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 candidate = center + (direction * (radius * ring * 0.5f));
                    if (!_navigation.TryProjectReachable(start, candidate, out Vector3 projected))
                    {
                        continue;
                    }

                    float distance = (projected - center).sqrMagnitude;
                    if (
                        distance <= radius * radius
                        && distance >= SearchPointSpacing * SearchPointSpacing
                        && !WasVisited(projected)
                    )
                    {
                        point = projected;
                        return true;
                    }
                }
            }

            return false;
        }

        public void MarkSearchPointVisited(Vector3 point)
        {
            if (!WasVisited(point))
            {
                _visitedSearchPoints.Add(point);
            }
        }

        public void ResetSearch() => _visitedSearchPoints.Clear();

        public void InvalidateTrack(StimulusKind kind)
        {
            if (kind == StimulusKind.Vision)
            {
                _visualTrack = null;
            }
            else
            {
                _noiseTrack = null;
            }
        }

        private void OnEnable()
        {
            _perception = GetComponent<MonsterPerception>();
            _perception.Observed += Remember;
        }

        private void OnDisable() => _perception.Observed -= Remember;

        private void Update()
        {
            _visualTrack = VisualTrack;
            _noiseTrack = NoiseTrack;
        }

        private void Remember(Observation observation)
        {
            if (observation.Kind == StimulusKind.Vision)
            {
                _visualTrack = new Track(observation);
            }
            else
            {
                _noiseTrack = new Track(observation);
            }
        }

        private static Track? Unexpired(Track? track, float duration) =>
            track is Track value && Time.timeAsDouble - value.LastSeenAt < duration ? value : null;

        private (float Near, float Far) DistanceRange(Track track)
        {
            DifficultyProfile difficulty = _perception.Difficulty;
            float noiseDistance = difficulty.InvestigateDistanceEstimate;
            return track.VisualBand switch
            {
                VisualBand.Attack => (0f, difficulty.AttackDistance),
                VisualBand.Chase => (difficulty.AttackDistance, difficulty.ChaseDistance),
                VisualBand.Investigate => (difficulty.ChaseDistance, difficulty.InvestigateDistance),
                _ => (noiseDistance * 0.6f, noiseDistance * 1.4f),
            };
        }

        private bool WasVisited(Vector3 point)
        {
            foreach (Vector3 visited in _visitedSearchPoints)
            {
                if ((visited - point).sqrMagnitude < SearchPointSpacing * SearchPointSpacing)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            if (_navigation == null || !_perception)
            {
                return;
            }

            DrawEstimate(VisualTrack, new Color(1f, 0.9f, 0.3f));
            DrawEstimate(NoiseTrack, Color.magenta);
        }

        private void DrawEstimate(Track? track, Color color)
        {
            if (track is not Track value || !TryEstimateDestination(value.Kind, out Vector3 destination))
            {
                return;
            }

            Gizmos.color = color;
            Vector3 lift = Vector3.up * 0.12f;
            Gizmos.DrawLine(value.Origin + lift, destination + lift);
            Gizmos.DrawWireSphere(destination + lift, 0.16f);
        }
    }
}
