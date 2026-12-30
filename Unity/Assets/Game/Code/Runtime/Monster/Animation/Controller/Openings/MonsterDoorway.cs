namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Free opening in metres. Origin at the middle of the sill, local
    /// forward through the passage. An unknown leaf is closed by default.
    /// </summary>
    public sealed class MonsterDoorway : MonoBehaviour
    {
        [SerializeField]
        private float _width;

        [SerializeField]
        private float _height;

        [SerializeField]
        private float _depth;

        [SerializeField]
        private bool _open;

        [SerializeField]
        private Collider _leaf;

        /// <summary>
        /// Gets or sets a value indicating whether the leaf is open.
        /// </summary>
        public bool Open
        {
            get => this._open;
            set => this._open = value;
        }

        /// <summary>
        /// Gets a value indicating whether the frame is open and large enough.
        /// </summary>
        public bool Passable =>
            this.isActiveAndEnabled
            && this.Open
            && this._height
                >= GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_DoorHeight
                )
                    + GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_DoorMargin
                    )
            && this.HalfWidth
                >= (
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_DoorWidth
                    ) * UnitConstants.Half
                )
                    + GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_DoorMargin
                    );

        /// <summary>Gets the measured upper edge.</summary>
        internal float Height => this._height;

        /// <summary>Gets the half width of the clear opening.</summary>
        internal float HalfWidth => this._width * UnitConstants.Half;

        /// <summary>
        /// Gets the distance from the centre to a face of the frame.
        /// </summary>
        internal float HalfDepth => this._depth * UnitConstants.Half;

        /// <summary>
        /// Assigns the dimensions of the actual free passage.
        /// </summary>
        /// <param name="width">Distance between jambs in metres.</param>
        /// <param name="height">Height above the sill in metres.</param>
        /// <param name="depth">Thickness of the frame in metres.</param>
        /// <param name="open">Whether the leaf is known to be open.</param>
        /// <param name="leaf">Optional physical door panel.</param>
        public void Configure(
            float width,
            float height,
            float depth,
            bool open,
            Collider leaf = null
        )
        {
            this._width = width;
            this._height = height;
            this._depth = Mathf.Max(0f, depth);
            this.Open = open;
            this._leaf = leaf;
        }

        /// <summary>
        /// Projects into an orthonormal frame, ignoring object scale.
        /// </summary>
        /// <param name="point">World position.</param>
        /// <returns>Metric coordinates in the frame.</returns>
        internal Vector3 Local(Vector3 point) =>
            Quaternion.Inverse(this.transform.rotation)
            * (point - this.transform.position);

        /// <summary>
        /// Tests the swept sphere against the jambs and physical leaf.
        /// </summary>
        /// <param name="point">World joint position.</param>
        /// <param name="delta">Full intended displacement.</param>
        /// <param name="radius">Skin envelope including clearance.</param>
        /// <returns>Whether the complete displacement is available.</returns>
        /// <param name="lateral">Optional half-width of the shoe.</param>
        internal bool Clears(
            Vector3 point,
            Vector3 delta,
            float radius,
            float lateral = 0f
        )
        {
            Vector3 a = this.Local(point);
            Vector3 b = this.Local(point + delta);
            float slab = this.HalfDepth + radius;
            float width = lateral > 0f ? lateral : radius;
            if (
                Mathf.Min(a.z, b.z) <= slab
                && Mathf.Max(a.z, b.z) >= -slab
                && (
                    Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(b.x)) + width
                        > this.HalfWidth
                    || Mathf.Max(a.y, b.y) + radius > this.Height
                )
            )
            {
                return false;
            }

            if (
                !this._leaf
                || !this._leaf.enabled
                || !this._leaf.gameObject.activeInHierarchy
            )
            {
                return true;
            }

            // The midpoint sphere encloses the swept capsule.
            Vector3 middle = point + (delta * UnitConstants.Half);
            return Vector3.Distance(middle, this._leaf.ClosestPoint(middle))
                > radius + (delta.magnitude * UnitConstants.Half);
        }
    }
}
