namespace Project.Puzzles
{
    using Project.Interactions;
    using UnityEngine;

    /// <summary>A lock that accepts an earned key via the hand ray.</summary>
    public sealed class DoorLockTarget : HandPlacementTarget
    {
        [SerializeField]
        private SalonEscape _exit;

        [SerializeField]
        private int _slot;

        private ItemGrabOutline _outline;

        /// <summary>Links the plate to its key seat.</summary>
        /// <param name="exit">The controller that owns the keys.</param>
        /// <param name="slot">The index of this seat on the door.</param>
        public void Bind(SalonEscape exit, int slot)
        {
            this._exit = exit;
            this._slot = slot;
        }

        /// <inheritdoc/>
        public override bool CanAccept(Rigidbody body) =>
            this.isActiveAndEnabled
            && this._exit
            && this._exit.CanAimKey(body, this._slot);

        /// <inheritdoc/>
        public override void Place(Rigidbody body) =>
            this._exit.InsertAimedKey(body, this._slot);

        /// <inheritdoc/>
        public override void SetAimed(bool aimed)
        {
            if (aimed)
            {
                this._outline = ItemGrabOutline.For(this.gameObject);
                this._outline.Show();
            }
            else if (this._outline)
            {
                this._outline.Hide();
            }
        }
    }
}
