using RoomGeneration.Items;
using UnityEngine;

namespace RoomGeneration.Events
{
    public readonly struct ImpactEvent
    {
        public ItemInstance Item { get; }
        public GameObject Target { get; }
        public Collider TargetCollider { get; }
        public Vector3 Point { get; }
        public Vector3 PreImpactVelocity { get; }
        public float Mass { get; }
        public float ImpactSpeed { get; }
        public float ImpactStrength { get; }

        public ImpactEvent(
            ItemInstance item,
            GameObject target,
            Collider targetCollider,
            Vector3 point,
            Vector3 preImpactVelocity,
            float mass
        )
        {
            Item = item;
            Target = target;
            TargetCollider = targetCollider;
            Point = point;
            PreImpactVelocity = preImpactVelocity;
            Mass = mass;
            ImpactSpeed = preImpactVelocity.magnitude;
            ImpactStrength = mass * ImpactSpeed;
        }
    }
}
