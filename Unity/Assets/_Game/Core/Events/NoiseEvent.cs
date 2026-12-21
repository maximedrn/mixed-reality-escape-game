using UnityEngine;

namespace RoomGeneration.Events
{
    public enum NoiseKind
    {
        Collision,
    }

    public readonly struct NoiseEvent
    {
        public Vector3 Position { get; }
        public float Intensity { get; }
        public NoiseKind Kind { get; }
        public GameObject Origin { get; }
        public GameObject Target { get; }

        public NoiseEvent(Vector3 position, float intensity, NoiseKind kind, GameObject origin, GameObject target)
        {
            Position = position;
            Intensity = intensity;
            Kind = kind;
            Origin = origin;
            Target = target;
        }
    }
}
