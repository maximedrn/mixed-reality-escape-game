namespace Project.Interactions
{
    using System.Collections.Generic;
    using Project.Core.Constants;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Stops kinematic grabs from crossing solid surfaces.</summary>
    public sealed class HeldItemContacts
    {
        private readonly List<Collider> _parts = new();
        private readonly Collider[] _nearby = new Collider[
            HeldCollisionConstants.NearbyCapacity
        ];

        private readonly RaycastHit[] _sweepHits = new RaycastHit[
            HeldCollisionConstants.NearbyCapacity
        ];

        private Rigidbody _contained;

        /// <summary>Caches compound colliders once per grab.</summary>
        /// <param name="body">The newly held rigidbody.</param>
        /// <param name="contained">
        /// Optional body carried inside this object.
        /// </param>
        public void Bind(Rigidbody body, Rigidbody contained = null)
        {
            this._contained = contained;
            body.GetComponentsInChildren(false, this._parts);
            this._parts.RemoveAll(part =>
                part.isTrigger || part.attachedRigidbody != body
            );
        }

        /// <summary>
        /// Sweeps the held shape and checks its proposed rotation.
        /// </summary>
        /// <param name="body">The kinematic held item.</param>
        /// <param name="goal">Desired world position from the hand.</param>
        /// <param name="orientation">
        /// Desired world rotation from the hand.
        /// </param>
        /// <returns>Physical pose sent to the rigidbody.</returns>
        public Pose Move(Rigidbody body, Vector3 goal, Quaternion orientation)
        {
            goal = this.Translate(body, goal);
            Quaternion angle = body.rotation;
            if (
                Quaternion.Angle(orientation, angle)
                >= HeldCollisionConstants.RotationStep
            )
            {
                Quaternion step = Quaternion.RotateTowards(
                    angle,
                    orientation,
                    HeldCollisionConstants.TurnSpeed * Time.fixedDeltaTime
                );
                Quaternion half = Quaternion.Slerp(
                    angle,
                    step,
                    UnitConstants.Half
                );
                if (this.CanRotate(body, goal, step))
                {
                    angle = step;
                }
                else if (this.CanRotate(body, goal, half))
                {
                    angle = half;
                }

                body.MoveRotation(angle);
            }

            body.MovePosition(goal);
            return new Pose(goal, angle);
        }

        /// <summary>Drives the held pose through contacts.</summary>
        /// <param name="body">The kinematic prop owned by a hand.</param>
        /// <param name="position">The desired world-space position.</param>
        /// <param name="rotation">The desired world-space rotation.</param>
        internal static void Follow(
            Rigidbody body,
            Vector3 position,
            Quaternion rotation
        )
        {
            Vector3 motion = position - body.position;
            float distance = motion.magnitude;

            // Parked objects need a nudge because both bodies are kinematic.
            // Dynamic targets already receive forces from the actual collider.
            if (
                distance > HeldCollisionConstants.MinTravel
                && body.SweepTest(
                    motion / distance,
                    out RaycastHit hit,
                    distance,
                    QueryTriggerInteraction.Ignore
                )
                && hit.rigidbody
                && hit.rigidbody.isKinematic
            )
            {
                PushHit(body, hit, motion);
            }

            body.MovePosition(position);
            body.MoveRotation(rotation);
        }

        /// <summary>
        /// Computes impulse from the effective mass of two items.
        /// </summary>
        /// <param name="source">Mass of the driving item.</param>
        /// <param name="target">
        /// Mass of the item that receives the push.
        /// </param>
        /// <param name="speed">Approach speed along the contact normal.</param>
        /// <returns>Contact impulse in newton-seconds.</returns>
        internal static float ImpactSize(
            float source,
            float target,
            float speed
        )
        {
            float effectiveMass = source * target / (source + target);
            return effectiveMass
                * Mathf.Clamp(speed, 0f, HeldCollisionConstants.PushSpeed);
        }

        /// <summary>
        /// Transfers a hand-driven push at the contact point.
        /// </summary>
        /// <param name="source">The grabbed body.</param>
        /// <param name="hit">The first swept contact.</param>
        /// <param name="motion">The translation requested by the hand.</param>
        private static void PushHit(
            Rigidbody source,
            RaycastHit hit,
            Vector3 motion
        )
        {
            Rigidbody target = hit.rigidbody;
            if (!target)
            {
                return;
            }

            Vector3 axis = -hit.normal;
            Vector3 relative =
                (motion / Time.fixedDeltaTime) - target.linearVelocity;
            float size = ImpactSize(
                source.mass,
                target.mass,
                Vector3.Dot(relative, axis)
            );
            if (size <= 0f)
            {
                return;
            }

            Vector3 impulse = axis * size;
            if (
                target.isKinematic
                && (
                    !target.TryGetComponent(out ItemImpactEmitter rest)
                    || !rest.TryDislodge(impulse)
                )
            )
            {
                return;
            }

            target.AddForceAtPosition(impulse, hit.point, ForceMode.Impulse);
        }

        /// <summary>
        /// Attempts one tangential sweep when already at a wall.
        /// </summary>
        /// <param name="body">The object held against the surface.</param>
        /// <param name="desired">Hand movement for this step.</param>
        /// <param name="normal">Normal of the blocked surface.</param>
        /// <returns>Safe tangential displacement.</returns>
        private static Vector3 SlideAlong(
            Rigidbody body,
            Vector3 desired,
            Vector3 normal
        )
        {
            Vector3 tangent = Vector3.ProjectOnPlane(desired, normal);
            float length = tangent.magnitude;
            if (length <= HeldCollisionConstants.MinTravel)
            {
                return Vector3.zero;
            }

            Vector3 direction = tangent / length;
            if (
                body.SweepTest(
                    direction,
                    out RaycastHit hit,
                    length,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                length = Mathf.Max(
                    0f,
                    hit.distance - HeldCollisionConstants.SurfaceGap
                );
            }

            return direction * length;
        }

        /// <summary>
        /// Converts a rotated broadphase box to a world envelope.
        /// </summary>
        /// <param name="extent">
        /// Existing world-aligned extents of the part.
        /// </param>
        /// <param name="turn">Change of pose of the compound.</param>
        /// <returns>Conservative half sizes at the proposed rotation.</returns>
        private static Vector3 RotatedBounds(Vector3 extent, Quaternion turn) =>
            Abs(turn * (Vector3.right * extent.x))
            + Abs(turn * (Vector3.up * extent.y))
            + Abs(turn * (Vector3.forward * extent.z));

        /// <summary>Returns unsigned components of a projected span.</summary>
        /// <param name="axis">Signed axis projection.</param>
        /// <returns>Component-wise absolute value.</returns>
        private static Vector3 Abs(Vector3 axis) =>
            new(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));

        /// <summary>Lets a lifted tray move away from its tabletop.</summary>
        /// <param name="hit">
        /// Coarse hull contact near the starting pose.
        /// </param>
        /// <param name="envelope">Current outer bounds of the tray.</param>
        /// <param name="axis">The direction the board is being moved.</param>
        /// <returns>
        /// Whether the starting support is underneath this move.
        /// </returns>
        private static bool OverhangTouchesSupport(
            RaycastHit hit,
            Bounds envelope,
            Vector3 axis
        ) =>
            axis.y > 0f
            && hit.distance <= HeldCollisionConstants.SurfaceGap
            && hit.collider.bounds.max.y
                <= envelope.min.y + HeldCollisionConstants.SurfaceGap;

        /// <summary>
        /// Limits movement and permits sliding along existing contacts.
        /// </summary>
        /// <param name="body">The kinematic held item.</param>
        /// <param name="goal">Desired world position.</param>
        /// <returns>The reachable position from this physics step.</returns>
        private Vector3 Translate(Rigidbody body, Vector3 goal)
        {
            Vector3 motion = goal - body.position;
            float distance = motion.magnitude;
            if (
                distance <= HeldCollisionConstants.MinTravel
                || !body.SweepTest(
                    motion / distance,
                    out RaycastHit hit,
                    distance,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                return goal;
            }

            if (this._contained && hit.rigidbody == this._contained)
            {
                return this.SweepExterior(body, motion / distance, distance);
            }

            PushHit(body, hit, motion);
            float travel = Mathf.Max(
                0f,
                hit.distance - HeldCollisionConstants.SurfaceGap
            );
            Vector3 shift = motion * (travel / distance);
            if (travel <= HeldCollisionConstants.SurfaceGap)
            {
                shift = SlideAlong(body, motion, hit.normal);
            }

            return body.position + shift;
        }

        /// <summary>
        /// Looks beyond a ball carried inside its playable tray.
        /// </summary>
        /// <param name="body">The outer kinematic body.</param>
        /// <param name="direction">
        /// Direction of the commanded translation.
        /// </param>
        /// <param name="reach">Distance requested for this step.</param>
        /// <returns>Position blocked only by exterior geometry.</returns>
        private Vector3 SweepExterior(
            Rigidbody body,
            Vector3 direction,
            float reach
        )
        {
            Bounds envelope = this._parts[0].bounds;
            foreach (Collider shape in this._parts)
            {
                if (shape && shape.enabled)
                {
                    envelope.Encapsulate(shape.bounds);
                }
            }

            // Ignore the internal ball without disabling its real contacts.
            int count = Physics.BoxCastNonAlloc(
                envelope.center,
                envelope.extents,
                direction,
                this._sweepHits,
                Quaternion.identity,
                reach,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            float travel = reach;
            for (int i = 0; i < count; ++i)
            {
                RaycastHit contact = this._sweepHits[i];
                if (
                    contact.rigidbody == body
                    || contact.rigidbody == this._contained
                    || OverhangTouchesSupport(contact, envelope, direction)
                )
                {
                    continue;
                }

                travel = Mathf.Min(
                    travel,
                    Mathf.Max(
                        0f,
                        contact.distance - HeldCollisionConstants.SurfaceGap
                    )
                );
            }

            return body.position + (direction * travel);
        }

        /// <summary>
        /// Only tests solids near each proposed compound collider.
        /// </summary>
        /// <param name="body">The owner of the cached shapes.</param>
        /// <param name="goal">
        /// Position allowed by the translational sweep.
        /// </param>
        /// <param name="orientation">Requested rigidbody rotation.</param>
        /// <returns>
        /// Whether the entire compound can take the new pose.
        /// </returns>
        private bool CanRotate(
            Rigidbody body,
            Vector3 goal,
            Quaternion orientation
        )
        {
            Quaternion turn = orientation * Quaternion.Inverse(body.rotation);
            foreach (Collider shape in this._parts)
            {
                if (!shape || !shape.enabled)
                {
                    continue;
                }

                Transform frame = shape.transform;
                Vector3 at = goal + (turn * (frame.position - body.position));
                Quaternion angle = turn * frame.rotation;
                Vector3 center =
                    goal + (turn * (shape.bounds.center - body.position));
                Vector3 extent = RotatedBounds(shape.bounds.extents, turn);
                if (this.Blocked(shape, at, angle, center, extent))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks exact penetration only for nearby candidates.
        /// </summary>
        /// <param name="shape">One piece of the moving rigidbody.</param>
        /// <param name="at">Proposed collider origin.</param>
        /// <param name="angle">Proposed collider rotation.</param>
        /// <param name="center">Proposed world center of the collider.</param>
        /// <param name="extent">Conservative half sizes of this part.</param>
        /// <returns>Whether another solid blocks the rotation.</returns>
        private bool Blocked(
            Collider shape,
            Vector3 at,
            Quaternion angle,
            Vector3 center,
            Vector3 extent
        )
        {
            int count = Physics.OverlapBoxNonAlloc(
                center,
                extent,
                this._nearby,
                Quaternion.identity,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            if (count == this._nearby.Length)
            {
                return true;
            }

            for (int i = 0; i < count; ++i)
            {
                Collider other = this._nearby[i];
                if (
                    (
                        this._contained
                        && other.attachedRigidbody == this._contained
                    )
                    || other.attachedRigidbody == shape.attachedRigidbody
                    || Physics.GetIgnoreCollision(shape, other)
                    || Physics.GetIgnoreLayerCollision(
                        shape.gameObject.layer,
                        other.gameObject.layer
                    )
                )
                {
                    continue;
                }

                if (
                    Physics.ComputePenetration(
                        shape,
                        at,
                        angle,
                        other,
                        other.transform.position,
                        other.transform.rotation,
                        out _,
                        out float depth
                    )
                    && depth > HeldCollisionConstants.SurfaceGap
                )
                {
                    return true;
                }
            }

            return false;
        }
    }
}
