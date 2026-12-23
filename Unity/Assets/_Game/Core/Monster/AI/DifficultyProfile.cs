using System;
using UnityEngine;

namespace Tohannic.Core.Monster
{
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
