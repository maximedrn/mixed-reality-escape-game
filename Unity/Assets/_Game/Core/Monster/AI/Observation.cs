using UnityEngine;

namespace Tohannic.Core.Monster
{
    public enum StimulusKind
    {
        Vision,
        Hearing,
    }

    public enum VisualBand
    {
        Investigate,
        Chase,
        Attack,
    }

    public readonly struct Observation
    {
        internal Observation(
            StimulusKind kind,
            Vector3 observerPosition,
            Vector3 direction,
            double timestamp,
            VisualBand? visualBand = null,
            float? intensity = null
        )
        {
            Kind = kind;
            ObserverPosition = observerPosition;
            Direction = direction;
            Timestamp = timestamp;
            VisualBand = visualBand;
            Intensity = intensity;
        }

        public StimulusKind Kind { get; }
        public Vector3 ObserverPosition { get; }
        public Vector3 Direction { get; }
        public double Timestamp { get; }
        public VisualBand? VisualBand { get; }
        public float? Intensity { get; }
    }
}
