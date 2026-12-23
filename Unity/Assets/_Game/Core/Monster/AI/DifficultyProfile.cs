using System;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    public enum DifficultyLevel
    {
        Peaceful,
        Easy,
        Normal,
        Hard,
        Hardcore,
    }

    [Serializable]
    public sealed class DifficultyProfile
    {
        [SerializeField]
        [Range(1f, 360f)]
        private float _visionFov = 90f;

        [SerializeField]
        [Min(0.01f)]
        private float _investigateDistance = 7.5f;

        [SerializeField]
        [Min(0.01f)]
        private float _chaseDistance = 4f;

        [SerializeField]
        [Min(0.01f)]
        private float _attackDistance = 1.5f;

        [SerializeField]
        [Min(0f)]
        private float _visionAcquireDelay = 0.25f;

        [SerializeField]
        [Min(0f)]
        private float _visionLoseDelay = 0.45f;

        [SerializeField]
        [Min(0f)]
        private float _hearingRange = 6f;

        [SerializeField]
        [Min(0f)]
        private float _hearingThreshold = 0.75f;

        [SerializeField]
        [Min(0f)]
        private float _visualMemoryDuration = 5f;

        [SerializeField]
        [Min(0f)]
        private float _noiseMemoryDuration = 7f;

        [SerializeField]
        [Min(0.01f)]
        private float _investigateDistanceEstimate = 3f;

        [SerializeField]
        [Min(0f)]
        private float _searchRadius = 2f;

        [SerializeField]
        [Min(0f)]
        private float _investigateDuration = 8f;

        [SerializeField]
        [Min(0f)]
        private float _searchDuration = 5f;

        [SerializeField]
        [Min(0f)]
        private float _chasePersistence = 1.2f;

        [SerializeField]
        [Min(0.1f)]
        private float _patrolSpeed = 1.1f;

        [SerializeField]
        [Min(0.1f)]
        private float _investigateSpeed = 1.35f;

        [SerializeField]
        [Min(0.1f)]
        private float _searchSpeed = 1f;

        [SerializeField]
        [Min(0.1f)]
        private float _chaseSpeed = 1.85f;

        [SerializeField]
        [Min(0f)]
        private float _impactThresholdMultiplier = 1f;

        [SerializeField]
        [Range(0.05f, 1f)]
        private float _slowSpeedMultiplier = 0.55f;

        [SerializeField]
        [Min(0.01f)]
        private float _slowDurationMultiplier = 1f;

        [SerializeField]
        [Min(0.01f)]
        private float _stunDurationMultiplier = 1f;

        [SerializeField]
        [Min(0f)]
        private float _recoveryDuration = 0.35f;

        [SerializeField]
        [Min(0.01f)]
        private float _attackRange = 0.85f;

        [SerializeField]
        [Min(0f)]
        private float _attackCooldown = 1.2f;

        [SerializeField]
        [Min(0.01f)]
        private float _attackDuration = 0.65f;

        [SerializeField]
        [Min(0f)]
        private float _attackImpactTime = 0.28f;

        // The default initializers define Normal and the shared strike geometry and timings.
        public static DifficultyProfile Create(DifficultyLevel level) =>
            level switch
            {
                DifficultyLevel.Peaceful => null,
                DifficultyLevel.Normal => new DifficultyProfile(),
                DifficultyLevel.Easy => new DifficultyProfile
                {
                    _visionFov = 75f,
                    _investigateDistance = 6f,
                    _chaseDistance = 3.2f,
                    _attackDistance = 1.25f,
                    _visionAcquireDelay = 0.4f,
                    _visionLoseDelay = 0.3f,
                    _hearingRange = 4.5f,
                    _hearingThreshold = 1.05f,
                    _visualMemoryDuration = 4f,
                    _noiseMemoryDuration = 5.5f,
                    _searchRadius = 1.6f,
                    _investigateDuration = 7f,
                    _searchDuration = 4f,
                    _chasePersistence = 0.85f,
                    _patrolSpeed = 0.95f,
                    _investigateSpeed = 1.15f,
                    _searchSpeed = 0.9f,
                    _chaseSpeed = 1.55f,
                    _impactThresholdMultiplier = 0.85f,
                    _slowSpeedMultiplier = 0.45f,
                    _slowDurationMultiplier = 1.2f,
                    _stunDurationMultiplier = 1.2f,
                    _attackCooldown = 1.5f,
                },
                DifficultyLevel.Hard => new DifficultyProfile
                {
                    _visionFov = 105f,
                    _investigateDistance = 8.5f,
                    _chaseDistance = 4.7f,
                    _attackDistance = 1.65f,
                    _visionAcquireDelay = 0.19f,
                    _visionLoseDelay = 0.55f,
                    _hearingRange = 7.1f,
                    _hearingThreshold = 0.62f,
                    _visualMemoryDuration = 6.5f,
                    _noiseMemoryDuration = 8.5f,
                    _searchRadius = 2.35f,
                    _investigateDuration = 9f,
                    _searchDuration = 6.2f,
                    _chasePersistence = 1.55f,
                    _patrolSpeed = 1.2f,
                    _investigateSpeed = 1.48f,
                    _searchSpeed = 1.12f,
                    _chaseSpeed = 1.98f,
                    _impactThresholdMultiplier = 1.08f,
                    _slowSpeedMultiplier = 0.64f,
                    _slowDurationMultiplier = 0.88f,
                    _stunDurationMultiplier = 0.88f,
                    _attackCooldown = 1.05f,
                },
                DifficultyLevel.Hardcore => new DifficultyProfile
                {
                    _visionFov = 120f,
                    _investigateDistance = 9.5f,
                    _chaseDistance = 5.4f,
                    _attackDistance = 1.8f,
                    _visionAcquireDelay = 0.14f,
                    _visionLoseDelay = 0.65f,
                    _hearingRange = 8.2f,
                    _hearingThreshold = 0.5f,
                    _visualMemoryDuration = 8f,
                    _noiseMemoryDuration = 10f,
                    _searchRadius = 2.7f,
                    _investigateDuration = 10f,
                    _searchDuration = 7.4f,
                    _chasePersistence = 1.9f,
                    _patrolSpeed = 1.3f,
                    _investigateSpeed = 1.6f,
                    _searchSpeed = 1.24f,
                    _chaseSpeed = 2.1f,
                    _impactThresholdMultiplier = 1.14f,
                    _slowSpeedMultiplier = 0.73f,
                    _slowDurationMultiplier = 0.75f,
                    _stunDurationMultiplier = 0.75f,
                    _attackCooldown = 0.9f,
                },
                _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
            };

        public float VisionFov => _visionFov;
        public float InvestigateDistance => Mathf.Max(ChaseDistance, _investigateDistance);
        public float ChaseDistance => Mathf.Max(AttackDistance, _chaseDistance);
        public float AttackDistance => Mathf.Max(0.01f, _attackDistance);
        public float VisionAcquireDelay => _visionAcquireDelay;
        public float VisionLoseDelay => _visionLoseDelay;
        public float HearingRange => _hearingRange;
        public float HearingThreshold => _hearingThreshold;
        public float VisualMemoryDuration => _visualMemoryDuration;
        public float NoiseMemoryDuration => _noiseMemoryDuration;
        public float InvestigateDistanceEstimate => _investigateDistanceEstimate;
        public float SearchRadius => _searchRadius;
        public float InvestigateDuration => _investigateDuration;
        public float SearchDuration => _searchDuration;
        public float ChasePersistence => _chasePersistence;
        public float PatrolSpeed => _patrolSpeed;
        public float InvestigateSpeed => _investigateSpeed;
        public float SearchSpeed => _searchSpeed;
        public float ChaseSpeed => _chaseSpeed;
        public float ImpactThresholdMultiplier => _impactThresholdMultiplier;
        public float SlowSpeedMultiplier => _slowSpeedMultiplier;
        public float SlowDurationMultiplier => _slowDurationMultiplier;
        public float StunDurationMultiplier => _stunDurationMultiplier;
        public float RecoveryDuration => _recoveryDuration;
        public float AttackRange => _attackRange;
        public float AttackCooldown => _attackCooldown;
        public float AttackDuration => _attackDuration;
        public float AttackImpactTime => Mathf.Min(_attackImpactTime, _attackDuration);
    }
}
