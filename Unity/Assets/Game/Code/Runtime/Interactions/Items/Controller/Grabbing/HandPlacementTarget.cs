namespace Project.Interactions
{
    using UnityEngine;

    /// <summary>A destination that accepts a specific held prop.</summary>
    public abstract class HandPlacementTarget : MonoBehaviour
    {
        /// <summary>Checks whether this target can accept the item now.</summary>
        /// <param name="body">The item currently in the hand.</param>
        /// <returns>Whether placement is available.</returns>
        public abstract bool CanAccept(Rigidbody body);

        /// <summary>Places an item released by the hand.</summary>
        /// <param name="body">The item handed off by the controller.</param>
        public abstract void Place(Rigidbody body);

        /// <summary>Changes the highlight for one pointing hand.</summary>
        /// <param name="aimed">Whether this hand is now aiming here.</param>
        public abstract void SetAimed(bool aimed);
    }
}
