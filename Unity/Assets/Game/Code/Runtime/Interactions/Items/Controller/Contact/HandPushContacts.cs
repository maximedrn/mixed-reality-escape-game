namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Transfers deliberate palm motion to loose props.</summary>
    internal sealed class HandPushContacts
    {
        private readonly RaycastHit[] _hits = new RaycastHit[
            HandItemConstants.OverlapCapacity
        ];

        private readonly Collider[] _overlaps = new Collider[
            HandItemConstants.OverlapCapacity
        ];

        private Vector3 _palm;
        private Vector3 _previousPalm;
        private float _sampleTime;
        private float _previousTime;
        private bool _valid;

        /// <summary>Records the palm and its acquisition time.</summary>
        /// <param name="palm">Palm center in the room.</param>
        /// <param name="time">Unscaled time of the tracking sample.</param>
        internal void Sample(Vector3 palm, float time)
        {
            this._palm = palm;
            this._sampleTime = time;
            if (!this._valid)
            {
                this._previousPalm = palm;
                this._previousTime = time;
                this._valid = true;
            }
        }

        /// <summary>Forgets motion on tracking loss or grip.</summary>
        internal void Clear() => this._valid = false;

        /// <summary>Applies palm movement on the physics step.</summary>
        internal void Move()
        {
            if (!this._valid || this._sampleTime <= this._previousTime)
            {
                return;
            }

            Vector3 origin = this._previousPalm;
            float elapsed = this._sampleTime - this._previousTime;
            this._previousPalm = this._palm;
            this._previousTime = this._sampleTime;
            if (
                elapsed
                <= GameConfiguration.Float(SettingId.Ui_Hands_ThrowSampleGap)
            )
            {
                // One physics step sets the shortest useful contact interval.
                float interval = Mathf.Max(
                    elapsed,
                    Time.fixedUnscaledDeltaTime
                );
                this.Push(origin, interval);
            }
        }

        /// <summary>
        /// Restricts hand hits to portable bodies without an owner.
        /// </summary>
        /// <param name="shape">The physical shape found by the query.</param>
        /// <returns>Whether the grip allows a physical push.</returns>
        private static bool IsPortable(Collider shape)
        {
            Rigidbody body = shape.attachedRigidbody;
            return body
                && body.TryGetComponent(out ObjectGrip grip)
                && !grip.IsHeld;
        }

        /// <summary>Pushes along the contact normal.</summary>
        /// <param name="origin">Previous center of the palm.</param>
        /// <param name="elapsed">Real elapsed time between the samples.</param>
        private void Push(Vector3 origin, float elapsed)
        {
            Vector3 end = this._palm;
            Vector3 motion = end - origin;
            float distance = motion.magnitude;
            float minimumSpeed = GameConfiguration.Float(
                SettingId.Ui_Hands_HandPushSpeed
            );
            if (
                !float.IsFinite(distance)
                || distance <= HeldCollisionConstants.MinTravel
                || distance
                    > GameConfiguration.Float(
                        SettingId.Ui_Hands_ThrowSampleDistance
                    )
                || distance <= minimumSpeed * elapsed
            )
            {
                return;
            }

            Vector3 axis = motion / distance;
            float radius = GameConfiguration.Float(
                SettingId.Ui_Hands_PalmHitRadius
            );
            (Collider target, Vector3 point, Vector3 inward) = this.FindHit(
                origin,
                end,
                radius,
                axis,
                distance
            );
            if (!target)
            {
                return;
            }

            Rigidbody body = target.attachedRigidbody;
            float handMass = GameConfiguration.Float(
                SettingId.Ui_Hands_HandPushMass
            );
            float speed = Vector3.Dot(body.linearVelocity, inward);
            float approach =
                (Vector3.Dot(motion, inward) / elapsed) - speed - minimumSpeed;
            float limit = GameConfiguration.Float(
                SettingId.Ui_Hands_HandPushMaxSpeed
            );
            float transfer = Mathf.Min(
                HeldItemContacts.ImpactSize(handMass, body.mass, approach),
                body.mass * Mathf.Max(0f, limit - speed)
            );
            Vector3 impulse = inward * transfer;
            if (
                impulse.sqrMagnitude <= 0f
                || (
                    body.isKinematic
                    && (
                        !body.TryGetComponent(out ItemImpactEmitter rest)
                        || !rest.TryDislodge(impulse)
                    )
                )
            )
            {
                return;
            }

            Vector3 contact = Vector3.Lerp(
                body.worldCenterOfMass,
                point,
                UnitConstants.Half
            );
            body.AddForceAtPosition(impulse, contact, ForceMode.Impulse);
        }

        /// <summary>
        /// Finds contact along the path and inside its starting volume.
        /// </summary>
        /// <param name="origin">The start of the sweep.</param>
        /// <param name="end">The end of the sweep.</param>
        /// <param name="radius">Radius of the sphere.</param>
        /// <param name="axis">The normalized motion direction.</param>
        /// <param name="distance">Travel in the current physics step.</param>
        /// <returns>
        /// The closest usable contact and its application point.
        /// </returns>
        private (Collider Shape, Vector3 Point, Vector3 Inward) FindHit(
            Vector3 origin,
            Vector3 end,
            float radius,
            Vector3 axis,
            float distance
        )
        {
            int count = Physics.SphereCastNonAlloc(
                origin,
                radius,
                axis,
                this._hits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            float nearest = float.PositiveInfinity;
            Collider result = null;
            Vector3 point = end;
            Vector3 inward = axis;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = this._hits[i];
                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                    result = IsPortable(hit.collider) ? hit.collider : null;
                    point = hit.point;
                    inward = -hit.normal;
                    if (result && nearest <= 0f)
                    {
                        inward = (
                            result.ClosestPoint(origin) - origin
                        ).normalized;
                    }
                }
            }

            if (float.IsFinite(nearest))
            {
                return (result, point, inward);
            }

            return this.FindOverlap(origin, end, radius, axis);
        }

        /// <summary>Finds contact when the sweep starts inside.</summary>
        /// <param name="origin">The start of the sweep.</param>
        /// <param name="end">The end of the sweep.</param>
        /// <param name="radius">Radius of the sphere.</param>
        /// <param name="axis">The normalized motion direction.</param>
        /// <returns>The contact surface, point and inward direction.</returns>
        private (Collider Shape, Vector3 Point, Vector3 Inward) FindOverlap(
            Vector3 origin,
            Vector3 end,
            float radius,
            Vector3 axis
        )
        {
            int count = Physics.OverlapSphereNonAlloc(
                end,
                radius,
                this._overlaps,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            for (int i = 0; i < count; i++)
            {
                Collider shape = this._overlaps[i];
                if (
                    !IsPortable(shape)
                    || Vector3.Dot(shape.bounds.center - origin, axis) <= 0f
                )
                {
                    continue;
                }

                // A hand already inside the shape cannot kick it.
                Vector3 surface = shape.ClosestPoint(origin);
                Vector3 inward = (surface - origin).normalized;
                if (inward != Vector3.zero)
                {
                    return (shape, shape.ClosestPoint(end), inward);
                }
            }

            return (null, end, axis);
        }
    }
}
