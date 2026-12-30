namespace Project.Interface
{
    using Project.Interactions;
    using UnityEngine;
    using static Project.Interface.Constants.WorkshopGalleryControlsConstants;

    /// <summary>Reads one precise button pointer from a tracked hand.</summary>
    internal sealed class AssetGalleryHandPointer
    {
        private readonly HandPressState _press = new();
        private AssetGalleryCommand _repeatTarget;
        private float _repeatAt;
        private int _panelRevision;
        private bool _pinching;

        /// <summary>Gets the button shown under this pointer.</summary>
        internal AssetGalleryCommand Target { get; private set; }

        /// <summary>Gets the exact direction of the visible laser.</summary>
        internal Ray? Ray { get; private set; }

        /// <summary>Gets the distance to the ray contact.</summary>
        internal float Distance { get; private set; }

        /// <summary>Reads the shared button-pinch state.</summary>
        /// <param name="hand">The current tracked hand.</param>
        /// <param name="panel">The gallery buttons.</param>
        /// <param name="now">Time of the hand sample.</param>
        /// <param name="hold">Minimum stable press in seconds.</param>
        /// <returns>The action confirmed on this frame.</returns>
        internal AssetGalleryCommand Poll(
            IGameHand hand,
            AssetGalleryPanel panel,
            float now,
            float hold
        )
        {
            if (panel.Revision != this._panelRevision)
            {
                this._panelRevision = panel.Revision;
                this._repeatTarget = AssetGalleryCommand.None;
            }

            if (hand == null || !hand.Tracked)
            {
                this._press.Advance(false, false, 0, now, hold);
                this._pinching = false;
                this._repeatTarget = AssetGalleryCommand.None;
                this.Target = AssetGalleryCommand.None;
                this.Ray = null;
                return AssetGalleryCommand.None;
            }

            this.Ray = ReadRay(hand);
            this.Target = panel.Find(this.Ray, out float distance);
            this.Distance = distance;
            this._pinching = HandButtonPinch.IsPinching(
                hand,
                this._pinching,
                PinchRelease
            );
            return this.ReadCommand(now, hold);
        }

        /// <summary>Reads the aim directly from the tracked hand.</summary>
        /// <param name="hand">The current tracked hand.</param>
        /// <returns>The same ray for the laser and selection.</returns>
        private static Ray? ReadRay(IGameHand hand)
        {
            if ((hand.Aim ?? hand.NearAim) is Pose aim)
            {
                return new Ray(aim.position, aim.rotation * Vector3.forward);
            }

            Vector3 index = hand.IndexTip - hand.Wrist.position;
            return index.sqrMagnitude > Mathf.Epsilon
                ? new Ray(hand.IndexTip, index.normalized)
                : null;
        }

        /// <summary>Accepts a press or repeats a resize.</summary>
        /// <param name="now">Time of the hand sample.</param>
        /// <param name="hold">Minimum stable press in seconds.</param>
        /// <returns>The action confirmed on this frame.</returns>
        private AssetGalleryCommand ReadCommand(float now, float hold)
        {
            if (!this._pinching || this.Target != this._repeatTarget)
            {
                this._repeatTarget = AssetGalleryCommand.None;
            }

            bool pressed = this._press.Advance(
                true,
                this._pinching,
                (int)this.Target,
                now,
                hold
            );
            if (pressed)
            {
                if (AssetGalleryPanel.IsScale(this.Target))
                {
                    this._repeatTarget = this.Target;
                    this._repeatAt = now + ScaleRepeatDelay;
                }

                return this.Target;
            }

            if (
                this._repeatTarget != AssetGalleryCommand.None
                && now >= this._repeatAt
            )
            {
                this._repeatAt = now + ScaleRepeatInterval;
                return this._repeatTarget;
            }

            return AssetGalleryCommand.None;
        }
    }
}
