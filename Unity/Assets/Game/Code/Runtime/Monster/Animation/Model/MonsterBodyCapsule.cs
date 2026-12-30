namespace Project.Monster
{
    using UnityEngine;

    /// <summary>Body segment in shoulder-relative model space.</summary>
    internal readonly struct MonsterBodyCapsule
    {
        private readonly Vector3 _base;
        private readonly Vector3 _axis;
        private readonly float _inverse;
        private readonly float _radius;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterBodyCapsule"/>
        /// struct. A zero length axis defines a sphere.
        /// </summary>
        /// <param name="start">First endpoint.</param>
        /// <param name="end">Second endpoint.</param>
        /// <param name="radius">Outer radius including clearance.</param>
        internal MonsterBodyCapsule(Vector3 start, Vector3 end, float radius)
        {
            this._base = start;
            this._axis = end - start;
            float length = this._axis.sqrMagnitude;
            this._inverse = length > 0f ? 1f / length : 0f;
            this._radius = radius;
        }

        /// <summary>Checks the nearest point of the finite axis.</summary>
        /// <param name="point">Hand probe centre.</param>
        /// <param name="radius">Probe radius.</param>
        /// <returns>Whether the probe intersects the body.</returns>
        internal bool Overlaps(Vector3 point, float radius)
        {
            Vector3 offset = point - this._base;
            float t = Mathf.Clamp01(
                Vector3.Dot(offset, this._axis) * this._inverse
            );
            float limit = this._radius + radius;
            return (offset - (this._axis * t)).sqrMagnitude < limit * limit;
        }
    }
}
