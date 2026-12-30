namespace Project.Interactions
{
    using UnityEngine;

    /// <summary>
    /// A point a hand can acquire before attempting a free grab.
    /// </summary>
    public abstract class HandContact : MonoBehaviour
    {
        /// <summary>
        /// Gets the visible part to outline during selection.
        /// </summary>
        public virtual GameObject GrabHighlight => null;

        /// <summary>Checks whether the given gesture is supported.</summary>
        /// <param name="pinch">Whether the player pinches the point.</param>
        /// <returns>Whether the hand can acquire the point.</returns>
        public abstract bool Accepts(bool pinch);

        /// <summary>Performs an intentional touch with the index.</summary>
        public abstract void Press();

        /// <summary>Reserves the moving control for a hand.</summary>
        /// <param name="owner">The hand attempting acquisition.</param>
        /// <param name="point">The world-space pinch center.</param>
        /// <returns>Whether acquisition succeeded.</returns>
        public abstract bool Begin(object owner, Vector3 point);

        /// <summary>Updates the owned control from a tracked pinch.</summary>
        /// <param name="point">The world-space pinch center.</param>
        public abstract void Slide(Vector3 point);

        /// <summary>Updates a grip with its wrist orientation.</summary>
        /// <param name="point">The world-space pinch center.</param>
        /// <param name="rotation">The world-space wrist rotation.</param>
        public virtual void Track(Vector3 point, Quaternion rotation) =>
            this.Slide(point);

        /// <summary>Releases the control after input loss or release.</summary>
        /// <param name="owner">The hand releasing its reservation.</param>
        public abstract void Release(object owner);
    }
}
