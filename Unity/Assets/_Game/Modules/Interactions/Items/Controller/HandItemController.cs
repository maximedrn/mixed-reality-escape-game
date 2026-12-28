namespace Project.Interactions
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Owns the physical grab and release of one game hand.</summary>
    public sealed class HandItemController
    {
        private readonly HandPressState _press = new();
        private readonly HandPressState _contactPress = new();
        private readonly Collider[] _nearby = new Collider[
            Constants.HandItemConstants.OverlapCapacity
        ];

        private Rigidbody _held;
        private Vector3 _offset;
        private Quaternion _rotation;
        private Pose _target;
        private bool _kinematic;
        private ItemContact _contact;

        /// <summary>Gets the currently held body, if any.</summary>
        public Rigidbody Held => this._held;

        /// <summary>Updates grab intent from a classified hand.</summary>
        /// <param name="tracked">Whether tracking is valid.</param>
        /// <param name="gesture">The classified pose.</param>
        /// <param name="wrist">The current wrist pose.</param>
        /// <param name="tip">The point where a grab begins.</param>
        /// <param name="velocity">The measured wrist velocity.</param>
        /// <param name="other">The body owned by the other hand.</param>
        public void Poll(
            bool tracked,
            HandGesture gesture,
            Pose wrist,
            Vector3 tip,
            Vector3 velocity,
            Rigidbody other
        )
        {
            bool grasp =
                tracked
                && (
                    gesture == HandGesture.ClosedHand
                    || gesture == HandGesture.PinchIndex
                );
            if (this._held)
            {
                if (!grasp)
                {
                    this.Release(
                        tracked && gesture == HandGesture.OpenHand
                            ? velocity
                            : Vector3.zero
                    );
                }
                else
                {
                    this._target = wrist;
                }

                return;
            }

            if (this.PollContact(tracked, gesture, tip))
            {
                this._press.Advance(false, false, 0, 0f, 0f);
                return;
            }

            Rigidbody body = grasp ? this.FindBody(tip, other) : null;
            int identity = body ? body.GetInstanceID() : 0;
            if (
                this._press.Advance(
                    tracked && gesture != HandGesture.Unknown,
                    grasp,
                    identity,
                    Time.unscaledTime,
                    GameConfiguration.Float(SettingId.Ui_Hands_PressHold)
                )
            )
            {
                this._held = body;
                this._kinematic = body.isKinematic;
                this._offset =
                    Quaternion.Inverse(wrist.rotation)
                    * (body.position - wrist.position);
                this._rotation =
                    Quaternion.Inverse(wrist.rotation) * body.rotation;
                body.isKinematic = true;
                this._target = wrist;
            }
        }

        /// <summary>Moves held items using the physics step.</summary>
        public void Move()
        {
            if (this._held)
            {
                this._held.MovePosition(
                    this._target.position
                        + (this._target.rotation * this._offset)
                );
                this._held.MoveRotation(this._target.rotation * this._rotation);
            }
        }

        /// <summary>Releases safely on pause, death or tracking loss.</summary>
        public void Cancel()
        {
            this.Release(Vector3.zero);
            this._press.Advance(false, false, 0, 0f, 0f);
            this.ClearContact();
            this._contactPress.Advance(false, false, 0, 0f, 0f);
        }

        /// <summary>
        /// Give a nearby control priority over the body grab.
        /// </summary>
        /// <param name="tracked">Whether the sample is reliable.</param>
        /// <param name="gesture">Classified pose.</param>
        /// <param name="point">Fingertip or pinch center.</param>
        /// <returns>Whether the gesture belongs to the contact point.</returns>
        private bool PollContact(
            bool tracked,
            HandGesture gesture,
            Vector3 point
        )
        {
            bool slide = gesture == HandGesture.PinchIndex;
            if (this._contact)
            {
                if (tracked && slide && this._contact.isActiveAndEnabled)
                {
                    this._contact.Slide(point);
                    return true;
                }

                this.ClearContact();
            }

            bool precise = tracked && (slide || gesture == HandGesture.Point);
            ItemContact contact = precise
                ? this.FindContact(point, slide)
                : null;
            bool trigger = this._contactPress.Advance(
                tracked && gesture != HandGesture.Unknown,
                precise,
                contact ? contact.GetInstanceID() : 0,
                Time.unscaledTime,
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold)
            );
            if (trigger)
            {
                this.ApplyContact(contact, slide, point);
            }

            return contact;
        }

        /// <summary>
        /// Release a slide on input loss without moving the part.
        /// </summary>
        private void ClearContact()
        {
            if (this._contact)
            {
                this._contact.Release(this);
            }

            this._contact = null;
        }

        /// <summary>Start a slide or press the selected point.</summary>
        /// <param name="contact">Selected point.</param>
        /// <param name="slide">Whether a pinch controls the part.</param>
        /// <param name="point">World position of the pinch.</param>
        private void ApplyContact(
            ItemContact contact,
            bool slide,
            Vector3 point
        )
        {
            if (!slide)
            {
                contact.Press();
            }
            else if (contact.Begin(this, point))
            {
                this._contact = contact;
            }
        }

        /// <summary>
        /// Find the closest compatible item point within reach.
        /// </summary>
        /// <param name="point">Fingertip or pinch position.</param>
        /// <param name="slide">Whether the hand is pinching.</param>
        /// <returns>Closest compatible point.</returns>
        private ItemContact FindContact(Vector3 point, bool slide)
        {
            float radius = GameConfiguration.Float(
                SettingId.Ui_Hands_GrabRadius
            );
            int count = Physics.OverlapSphereNonAlloc(
                point,
                radius,
                this._nearby,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide
            );
            ItemContact nearest = null;
            float closest = radius;
            for (int i = 0; i < count; ++i)
            {
                Collider shape = this._nearby[i];
                if (
                    !shape.TryGetComponent(out ItemContact contact)
                    || !contact.Accepts(slide)
                )
                {
                    continue;
                }

                float gap = Vector3.Distance(point, shape.ClosestPoint(point));
                if (gap < closest)
                {
                    closest = gap;
                    nearest = contact;
                }
            }

            return nearest;
        }

        /// <summary>Restores the original physics state.</summary>
        /// <param name="velocity">Release velocity in world space.</param>
        private void Release(Vector3 velocity)
        {
            if (this._held)
            {
                this._held.isKinematic = this._kinematic;
                if (!this._kinematic)
                {
                    this._held.linearVelocity = Vector3.ClampMagnitude(
                        velocity,
                        GameConfiguration.Float(SettingId.Ui_Hands_ThrowSpeed)
                    );
                }
            }

            this._held = null;
        }

        /// <summary>Finds the closest playable item.</summary>
        /// <param name="tip">The grab center.</param>
        /// <param name="other">An item held by the opposite hand.</param>
        /// <returns>The closest eligible body.</returns>
        private Rigidbody FindBody(Vector3 tip, Rigidbody other)
        {
            float radius = GameConfiguration.Float(
                SettingId.Ui_Hands_GrabRadius
            );
            int count = Physics.OverlapSphereNonAlloc(
                tip,
                radius,
                this._nearby
            );
            float distance = radius;
            Rigidbody result = null;
            for (int i = 0; i < count; i++)
            {
                Collider collider = this._nearby[i];
                Rigidbody body = collider.attachedRigidbody;
                if (
                    !body
                    || body == other
                    || !body.GetComponent<ItemImpactEmitter>()
                )
                {
                    continue;
                }

                float gap = Vector3.Distance(tip, collider.ClosestPoint(tip));
                if (gap <= distance)
                {
                    result = body;
                    distance = gap;
                }
            }

            return result;
        }
    }
}
