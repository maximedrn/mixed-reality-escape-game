namespace Project.Interactions
{
    using System;
    using UnityEngine;

    /// <summary>Represents impact rule data.</summary>
    [Serializable]
    public struct ImpactRule
    {
        [SerializeField]
        private ImpactEffect _effect;

        [Min(0)]
        [SerializeField]
        private float _minImpactStrength;

        [Min(0)]
        [SerializeField]
        private float _duration;

        /// <summary>Gets or sets the effect.</summary>
        public ImpactEffect Effect
        {
            get => this._effect;
            set => this._effect = value;
        }

        /// <summary>Gets or sets the min impact strength.</summary>
        public float MinImpactStrength
        {
            get => this._minImpactStrength;
            set => this._minImpactStrength = value;
        }

        /// <summary>Gets or sets the duration.</summary>
        public float Duration
        {
            get => this._duration;
            set => this._duration = value;
        }
    }

    /// <summary>Represents noise event data.</summary>
    public readonly struct NoiseEvent
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="NoiseEvent"/> struct.
        /// </summary>
        /// <param name="position">The position used by the operation.</param>
        /// <param name="intensity">The intensity.</param>
        /// <param name="kind">The kind.</param>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="target">The destination of the operation.</param>
        public NoiseEvent(
            Vector3 position,
            float intensity,
            NoiseKind kind,
            GameObject source,
            Collider target = null
        )
        {
            this.Position = position;
            this.Intensity = intensity;
            this.Kind = kind;
            this.Source = source;
            this.Target = target;
        }

        /// <summary>Gets the position.</summary>
        public Vector3 Position { get; }

        /// <summary>Gets the intensity.</summary>
        public float Intensity { get; }

        /// <summary>Gets the kind.</summary>
        public NoiseKind Kind { get; }

        /// <summary>Gets the source.</summary>
        public GameObject Source { get; }

        /// <summary>Gets the target.</summary>
        public Collider Target { get; }
    }

    /// <summary>Represents impact event data.</summary>
    public readonly struct ImpactEvent
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ImpactEvent"/> struct.
        /// </summary>
        /// <param name="item">The item.</param>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="point">The point being evaluated.</param>
        /// <param name="speed">The speed.</param>
        /// <param name="mass">The mass.</param>
        /// <param name="rules">The rules.</param>
        public ImpactEvent(
            GameObject item,
            Collider target,
            Vector3 point,
            float speed,
            float mass,
            ImpactRule[] rules
        )
        {
            this.Item = item;
            this.Target = target;
            this.Point = point;
            this.Speed = speed;
            this.Mass = mass;
            this.Rules = rules ?? Array.Empty<ImpactRule>();
        }

        /// <summary>Gets the item.</summary>
        public GameObject Item { get; }

        /// <summary>Gets the target.</summary>
        public Collider Target { get; }

        /// <summary>Gets the point.</summary>
        public Vector3 Point { get; }

        /// <summary>Gets the speed.</summary>
        public float Speed { get; }

        /// <summary>Gets the mass.</summary>
        public float Mass { get; }

        /// <summary>Gets the rules.</summary>
        public ImpactRule[] Rules { get; }

        /// <summary>Gets the strength.</summary>
        public float Strength => this.Speed * this.Mass;
    }

    /// <summary>
    /// Physical gameplay events exist independently of the monster and
    /// difficulty.
    /// </summary>
    public static class PhysicalItemEvents
    {
        /// <summary>Raised when noise.</summary>
        public static event Action<NoiseEvent> Noise;

        /// <summary>Raised when impact.</summary>
        public static event Action<ImpactEvent> Impact;

        /// <summary>Raised when broke.</summary>
        public static event Action<GameObject> Broke;

        /// <summary>Publishes.</summary>
        /// <param name="noise">The noise.</param>
        public static void Publish(NoiseEvent noise) => Noise?.Invoke(noise);

        /// <summary>Publishes.</summary>
        /// <param name="impact">The impact.</param>
        public static void Publish(ImpactEvent impact) =>
            Impact?.Invoke(impact);

        /// <summary>Publishes break.</summary>
        /// <param name="item">The item.</param>
        public static void PublishBreak(GameObject item) => Broke?.Invoke(item);
    }
}
