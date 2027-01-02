namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Keeps the selected placement target stable during a pinch.</summary>
    internal sealed class HeldPlacementAim
    {
        private readonly HandPressState _press = new();
        private Rigidbody _body;
        private HandPlacementTarget _target;
        private Vector3 _localPoint;
        private float _seenAt;
        private bool _pinching;

        /// <summary>Gets a value indicating whether the hand aims at a slot.</summary>
        internal bool HasTarget => this._target;

        /// <summary>Highlights the pointed slot and handles confirmation.</summary>
        /// <param name="body">The item in either hand.</param>
        /// <param name="pointing">Whether the index indicates a slot.</param>
        /// <param name="pinch">Whether the thumb and index are closed.</param>
        /// <param name="aim">The hand's ray origin and direction.</param>
        /// <param name="reach">The ray and beam shared with item pickup.</param>
        /// <returns>A target confirmed by a deliberate pinch.</returns>
        internal HandPlacementTarget Poll(
            Rigidbody body,
            bool pointing,
            bool pinch,
            Pose? aim,
            ItemReachRay reach
        )
        {
            if (this._body != body || !aim.HasValue)
            {
                this.Reset();
                this._body = body;
            }

            if (!aim.HasValue)
            {
                return null;
            }

            Pose pose = aim.Value;
            float now = Time.unscaledTime;
            bool preview = pointing && !pinch;
            RaycastHit hit = preview
                ? this.Track(pose, body, reach, now)
                : default;

            if (
                !this._target
                || !this._target.CanAccept(body)
                || (
                    !this._pinching
                    && now - this._seenAt > HandItemConstants.PlacementAimMemory
                )
            )
            {
                this.Reset();
                if (preview)
                {
                    reach.Preview(pose, hit);
                }

                return null;
            }

            if (!pinch)
            {
                this._pinching = false;
                Vector3 point = this._target.transform.TransformPoint(
                    this._localPoint
                );
                if (pointing)
                {
                    reach.ShowInterface(pose, point);
                }

                this._press.Advance(true, false, 0, 0f, 0f);
                return null;
            }

            Vector3 pinned = this._target.transform.TransformPoint(
                this._localPoint
            );
            RaycastHit retained = reach.TracePlacement(
                new Ray(pose.position, pinned - pose.position),
                body
            );
            if (ItemReachRay.PlacementTarget(retained, body) != this._target)
            {
                this.Reset();
                return null;
            }

            this._pinching = true;
            reach.ShowInterface(pose, retained.point);
            float hold = GameConfiguration.Float(SettingId.Ui_Hands_PressHold);
            if (
                !this._press.Advance(
                    true,
                    true,
                    this._target.GetInstanceID(),
                    now,
                    hold
                )
            )
            {
                return null;
            }

            HandPlacementTarget confirmed = this._target;
            this.Reset();
            return confirmed;
        }

        /// <summary>Clears the highlight and forgets the current pinch.</summary>
        internal void Reset()
        {
            this.SetTarget(null);
            this._body = null;
            this._pinching = false;
            this._press.Advance(false, false, 0, 0f, 0f);
        }

        /// <summary>Records the hit on a compatible placement target.</summary>
        /// <param name="pose">The current pointing pose.</param>
        /// <param name="body">The item waiting to be placed.</param>
        /// <param name="reach">The scoped hand ray.</param>
        /// <param name="time">The observation timestamp.</param>
        /// <returns>The hit where the beam can stop.</returns>
        private RaycastHit Track(
            Pose pose,
            Rigidbody body,
            ItemReachRay reach,
            float time
        )
        {
            Ray ray = new(pose.position, pose.rotation * Vector3.forward);
            RaycastHit hit = reach.TracePlacement(ray, body, tolerant: true);
            HandPlacementTarget target = ItemReachRay.PlacementTarget(
                hit,
                body
            );
            if (target)
            {
                this.SetTarget(target);
                this._localPoint = target.transform.InverseTransformPoint(
                    hit.point
                );
                this._seenAt = time;
            }

            return hit;
        }

        /// <summary>Balances the outline on each pointed slot.</summary>
        /// <param name="target">The newly selected opening.</param>
        private void SetTarget(HandPlacementTarget target)
        {
            if (target == this._target)
            {
                return;
            }

            if (this._target)
            {
                this._target.SetAimed(false);
            }

            this._target = target;
            if (target)
            {
                target.SetAimed(true);
            }
        }
    }
}
