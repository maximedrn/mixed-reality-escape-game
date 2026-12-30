namespace Project.Interactions
{
    using UnityEngine;

    /// <summary>
    /// Limits the reach and release speed of a portable prop.
    /// </summary>
    public sealed class GrabBoundary : MonoBehaviour
    {
        [SerializeField]
        private Transform _anchor;

        [SerializeField]
        private float _radius;

        [SerializeField]
        private float _speed;

        /// <summary>Gets the anchor point in the measured room.</summary>
        public Vector3 Center => this._anchor.position;

        /// <summary>Gets the allowed movement radius in meters.</summary>
        public float Radius => this._radius;

        /// <summary>Assigns the fixed center and allowed travel.</summary>
        /// <param name="anchor">The room-local support.</param>
        /// <param name="radius">The distance the item may travel.</param>
        /// <param name="speed">The maximum intentional release speed.</param>
        public void Bind(Transform anchor, float radius, float speed)
        {
            this._anchor = anchor;
            this._radius = radius;
            this._speed = speed;
        }

        /// <summary>Limits how fast an item can be released.</summary>
        /// <param name="velocity">The estimated release velocity.</param>
        /// <returns>The impulse velocity after limiting.</returns>
        public Vector3 ClampVelocity(Vector3 velocity) =>
            Vector3.ClampMagnitude(velocity, this._speed);
    }
}
