namespace Project.Interactions
{
    using UnityEngine;

    /// <summary>
    /// Temporarily removes collisions on the way to the hand.
    /// </summary>
    internal sealed class RemotePickupTransit
    {
        private Rigidbody _body;
        private bool _detectCollisions;
        private bool _arrived;

        /// <summary>
        /// Gets a value indicating whether the item is in transit.
        /// </summary>
        internal bool Active => this._body;

        /// <summary>
        /// Captures the body's collision state before flight.
        /// </summary>
        /// <param name="body">The newly selected rigidbody.</param>
        internal void Begin(Rigidbody body)
        {
            this.End();
            this._body = body;
            this._detectCollisions = body.detectCollisions;
            body.detectCollisions = false;
        }

        /// <summary>Moves the prop without sweeping for contacts.</summary>
        /// <param name="position">The calculated world position.</param>
        /// <param name="rotation">The calculated world rotation.</param>
        /// <param name="seating">Whether the prop is still approaching.</param>
        /// <returns>Whether flight enforces this physics step.</returns>
        internal bool Move(Vector3 position, Quaternion rotation, bool seating)
        {
            if (!this._body)
            {
                return false;
            }

            // MovePosition is applied by physics after the current step.
            if (this._arrived && !seating)
            {
                this.End();
                return false;
            }

            this._body.MovePosition(position);
            this._body.MoveRotation(rotation);
            this._arrived = !seating;
            return true;
        }

        /// <summary>
        /// Restores collisions after arrival or cancellation.
        /// </summary>
        internal void End()
        {
            if (this._body)
            {
                this._body.detectCollisions = this._detectCollisions;
            }

            this._body = null;
            this._arrived = false;
        }
    }
}
