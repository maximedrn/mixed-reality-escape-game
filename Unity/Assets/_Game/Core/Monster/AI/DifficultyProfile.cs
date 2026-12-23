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
        private float _noiseMemoryDuration = 3f;

        [SerializeField]
        [Min(0.01f)]
        private float _investigateDistanceEstimate = 3f;

        [SerializeField]
        [Min(0f)]
        private float _searchRadius = 2f;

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
    }
}
