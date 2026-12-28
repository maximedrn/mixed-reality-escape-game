namespace Project.Monster
{
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Vertical plane separating the actor from the measured table.
    /// Includes the empty space below the top so the free arm cannot
    /// enter a table leg or approach the tabletop from underneath.
    /// </summary>
    internal readonly struct MonsterTableEdge
    {
        private readonly Vector3 _point;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterTableEdge"/>
        /// struct from the closest face or corner, including rotated tables.
        /// </summary>
        /// <param name="box">Tabletop or whole furniture volume.</param>
        /// <param name="root">Upright actor on the floor.</param>
        internal MonsterTableEdge(BoxCollider box, Transform root)
        {
            Transform frame = box.transform;
            Vector3 local = frame.InverseTransformPoint(root.position);
            Vector3 half = box.size * UnitConstants.Half;
            Vector3 offset = local - box.center;
            offset.y = 0f;
            Vector3 edge = Vector3.Max(-half, Vector3.Min(half, offset));
            this._point = frame.TransformPoint(box.center + edge);
            Vector3 away = Vector3.ProjectOnPlane(
                frame.TransformVector(offset - edge),
                Vector3.up
            );
            this.Normal =
                away.sqrMagnitude > Mathf.Epsilon
                    ? away.normalized
                    : -root.forward;
        }

        /// <summary>Gets the outward horizontal normal.</summary>
        internal Vector3 Normal { get; }

        /// <summary>Gets a value indicating whether a table is bound.</summary>
        internal bool Active => this.Normal.sqrMagnitude > 0f;

        /// <summary>Measures the gap to the nearest furniture edge.</summary>
        /// <param name="point">Joint centre in world space.</param>
        /// <returns>Positive on the actor's side of the edge.</returns>
        internal float Distance(Vector3 point) =>
            Vector3.Dot(this.Normal, point - this._point);
    }
}
