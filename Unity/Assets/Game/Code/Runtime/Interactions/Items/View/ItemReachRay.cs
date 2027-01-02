namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Tests the hand ray against physical targets.</summary>
    internal sealed class ItemReachRay
    {
        private readonly RaycastHit[] _hits = new RaycastHit[
            Constants.HandItemConstants.OverlapCapacity
        ];

        private LineRenderer _beam;
        private Ray _ray;
        private RaycastHit _hovered;
        private float _aimAt;
        private bool _pinching;

        /// <summary>Resolves an opening that can receive the carried prop.</summary>
        /// <param name="hit">A collider on the ray.</param>
        /// <param name="body">The item that would be placed there.</param>
        /// <returns>The eligible destination or no match.</returns>
        internal static HandPlacementTarget PlacementTarget(
            RaycastHit hit,
            Rigidbody body
        ) =>
            hit.collider
            && hit.collider.TryGetComponent(out HandPlacementTarget target)
            && target.CanAccept(body)
                ? target
                : null;

        /// <summary>Connects the reusable, scene-owned line renderer.</summary>
        /// <param name="beam">Line used for visual reach feedback.</param>
        internal void Bind(LineRenderer beam) => this._beam = beam;

        /// <summary>Tests a held item's placement ray against the room.</summary>
        /// <param name="ray">The hand's aim or its pinned target.</param>
        /// <param name="body">The carried item to ignore in the trace.</param>
        /// <param name="tolerant">Whether a narrow miss can use an opening.</param>
        /// <returns>The first visible compatible opening.</returns>
        internal RaycastHit TracePlacement(
            Ray ray,
            Rigidbody body,
            bool tolerant = false
        )
        {
            float reach = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserReach
            );
            RaycastHit exact = this.Cast(ray, reach, false, body);
            if (tolerant && !PlacementTarget(exact, body))
            {
                RaycastHit near = this.NearPlacement(ray, body, reach);
                if (near.collider)
                {
                    return near;
                }
            }

            return exact;
        }

        /// <summary>
        /// Finds a short target and retains aim during a pinch.
        /// </summary>
        /// <param name="aim">Physical palm aim in world space.</param>
        /// <param name="alternate">The headset pointing direction.</param>
        /// <param name="pinch">Whether to preserve the preceding aim.</param>
        /// <returns>The reachable contact under the hand.</returns>
        internal RaycastHit Sample(Pose? aim, Pose? alternate, bool pinch)
        {
            float memory = GameConfiguration.Float(
                SettingId.Ui_Hands_PointerMemory
            );
            float reach = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserReach
            );
            if (pinch)
            {
                if (
                    !this._pinching
                    && (
                        !this._hovered.collider
                        || Time.unscaledTime - this._aimAt > memory
                    )
                )
                {
                    // A quick pinch can use the first visible target.
                    this._hovered = this.TryAim(aim ?? alternate, reach);
                }

                this._pinching = true;
                return this.Retain(aim, reach);
            }

            this._pinching = false;
            RaycastHit hit = this.TryAim(aim, reach);
            if (!IsTarget(hit.collider))
            {
                RaycastHit backup = this.TryAim(alternate, reach);
                if (IsTarget(backup.collider))
                {
                    hit = backup;
                }
            }

            if (IsTarget(hit.collider))
            {
                this._hovered = hit;
                this._aimAt = Time.unscaledTime;
            }
            else if (hit.collider || Time.unscaledTime - this._aimAt > memory)
            {
                this._hovered = default;
            }

            return hit;
        }

        /// <summary>
        /// Shows aim in free space while the index is pointing.
        /// </summary>
        /// <param name="aim">
        /// Current pose at the front of the palm.
        /// </param>
        /// <param name="stop">Optional physical obstruction on the ray.</param>
        internal void Preview(Pose? aim, RaycastHit stop = default)
        {
            if (this._beam && aim.HasValue)
            {
                Pose head = aim.Value;
                float reach = GameConfiguration.Float(
                    SettingId.Ui_Hands_LaserReach
                );
                this._beam.enabled = true;
                this._beam.SetPosition(0, head.position);
                this._beam.SetPosition(
                    1,
                    stop.collider
                        ? stop.point
                        : head.position
                            + (head.rotation * Vector3.forward * reach)
                );
            }
        }

        /// <summary>Shows the same laser on a grimoire control.</summary>
        /// <param name="origin">The hand's pointing origin.</param>
        /// <param name="end">The selected point on the book.</param>
        internal void ShowInterface(Pose? origin, Vector3? end)
        {
            this._hovered = default;
            this._pinching = false;
            if (this._beam)
            {
                bool visible = origin.HasValue && end.HasValue;
                this._beam.enabled = visible;
                if (visible)
                {
                    this._beam.SetPosition(0, origin.Value.position);
                    this._beam.SetPosition(1, end.Value);
                }
            }
        }

        /// <summary>Cancels old aim when changing hand mode.</summary>
        internal void Reset()
        {
            this._hovered = default;
            this._pinching = false;
            this.Show(default);
        }

        /// <summary>Shows the line only when it ends at a valid item.</summary>
        /// <param name="hit">Contact with the selected item.</param>
        internal void Show(RaycastHit hit)
        {
            if (this._beam)
            {
                this._beam.enabled = hit.collider;
                if (hit.collider)
                {
                    this._beam.SetPosition(0, this._ray.origin);
                    this._beam.SetPosition(1, hit.point);
                }
            }
        }

        /// <summary>
        /// Recognizes movable items and authored mechanism grips.
        /// </summary>
        /// <param name="surface">A surface found by the physical query.</param>
        /// <returns>
        /// Whether the surface belongs to an interactive object.
        /// </returns>
        private static bool IsTarget(Collider surface) =>
            surface
            && (
                (
                    surface.TryGetComponent(out HandContact contact)
                    && contact is not ScrewCapContact
                    && contact.Accepts(true)
                )
                || (
                    surface.attachedRigidbody
                    && surface.attachedRigidbody.TryGetComponent(
                        out ObjectGrip _
                    )
                )
            );

        /// <summary>Skips unrelated triggers and the item being carried.</summary>
        /// <param name="contact">The collider returned by the query.</param>
        /// <param name="placementBody">The carried item, if placing one.</param>
        /// <returns>Whether the contact should be ignored.</returns>
        private static bool IsIgnored(Collider contact, Rigidbody placementBody)
        {
            if (placementBody)
            {
                return contact.attachedRigidbody == placementBody
                    || (
                        contact.isTrigger
                        && !contact.TryGetComponent<HandPlacementTarget>(out _)
                    );
            }

            return contact.isTrigger && !IsTarget(contact);
        }

        /// <summary>
        /// Revalidates the target seen before closing the fingers.
        /// </summary>
        /// <param name="aim">Current palm pose.</param>
        /// <param name="reach">Maximum distance to the chosen object.</param>
        /// <returns>The same visible object, if it remains in reach.</returns>
        private RaycastHit Retain(Pose? aim, float reach)
        {
            Collider target = this._hovered.collider;
            if (!aim.HasValue || !IsTarget(target))
            {
                return default;
            }

            Vector3 origin = aim.Value.position;
            Vector3 delta = this._hovered.point - origin;
            if (delta.sqrMagnitude > reach * reach)
            {
                return default;
            }

            // Recheck occlusion without letting the pinch select a neighbor.
            Ray ray = new(origin, delta);
            RaycastHit retained = this.Trace(ray, reach);
            Collider surface = retained.collider;
            if (
                surface != target
                && (
                    !surface
                    || !surface.attachedRigidbody
                    || surface.attachedRigidbody != target.attachedRigidbody
                )
            )
            {
                return default;
            }

            this._ray = ray;
            return retained;
        }

        /// <summary>
        /// Tries an exact ray then a small angular tolerance.
        /// </summary>
        /// <param name="pose">Possible input pose.</param>
        /// <param name="reach">
        /// Maximum surface distance from the palm.
        /// </param>
        /// <returns>The closest usable contact from this pose.</returns>
        private RaycastHit TryAim(Pose? pose, float reach)
        {
            if (!pose.HasValue)
            {
                return default;
            }

            Pose input = pose.Value;
            Ray test = new(input.position, input.rotation * Vector3.forward);
            RaycastHit hit = this.Trace(test, reach);

            if (IsTarget(hit.collider))
            {
                this._ray = test;
            }

            return hit;
        }

        /// <summary>Finds the closest visible slot just off the center ray.</summary>
        /// <param name="ray">The pointing direction.</param>
        /// <param name="body">The item held by either hand.</param>
        /// <param name="reach">The maximum distance to an opening.</param>
        /// <returns>The tolerated contact, if directly visible.</returns>
        private RaycastHit NearPlacement(Ray ray, Rigidbody body, float reach)
        {
            int count = Physics.SphereCastNonAlloc(
                ray,
                HandItemConstants.PlacementRayPadding,
                this._hits,
                reach,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide
            );
            HandPlacementTarget closest = null;
            Vector3 point = Vector3.zero;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = this._hits[i];
                HandPlacementTarget slot = PlacementTarget(hit, body);
                if (!slot)
                {
                    continue;
                }

                Vector3 center = hit.collider.bounds.center;
                Vector3 delta = center - ray.origin;
                float alignment = Vector3
                    .Cross(ray.direction, delta.normalized)
                    .sqrMagnitude;
                if (alignment < best)
                {
                    closest = slot;
                    point = center;
                    best = alignment;
                }
            }

            if (!closest)
            {
                return default;
            }

            // The wider query proposes a target. A narrow one still checks walls.
            RaycastHit visible = this.Cast(
                new Ray(ray.origin, point - ray.origin),
                reach,
                false,
                body
            );
            return PlacementTarget(visible, body) == closest
                ? visible
                : default;
        }

        /// <summary>
        /// Allows a small miss without grabbing behind a solid.
        /// </summary>
        /// <param name="ray">Hand ray in world space.</param>
        /// <param name="reach">Maximum surface distance.</param>
        /// <returns>Closest eligible hit or its physical obstruction.</returns>
        private RaycastHit Trace(Ray ray, float reach)
        {
            RaycastHit exact = this.Cast(ray, reach, false);
            if (IsTarget(exact.collider))
            {
                return exact;
            }

            float limit = exact.collider ? exact.distance : reach;
            RaycastHit near = this.Cast(ray, limit, true);
            return IsTarget(near.collider) ? near : exact;
        }

        /// <summary>
        /// Traces until a real obstruction or a compatible grip.
        /// </summary>
        /// <param name="ray">Ray starting at the player's palm.</param>
        /// <param name="reach">Maximum allowable reach.</param>
        /// <param name="wide">
        /// Whether to allow a small pointing tolerance.
        /// </param>
        /// <param name="placementBody">The held item for a placement ray.</param>
        /// <returns>The nearest physical hit in reach.</returns>
        private RaycastHit Cast(
            Ray ray,
            float reach,
            bool wide,
            Rigidbody placementBody = null
        )
        {
            float radius = GameConfiguration.Float(SettingId.Ui_Hands_LaserPad);
            int layers = Physics.DefaultRaycastLayers;
            QueryTriggerInteraction triggers = QueryTriggerInteraction.Collide;
            int count;
            if (wide)
            {
                count = Physics.SphereCastNonAlloc(
                    ray,
                    radius,
                    this._hits,
                    reach,
                    layers,
                    triggers
                );
            }
            else
            {
                count = Physics.RaycastNonAlloc(
                    ray,
                    this._hits,
                    reach,
                    layers,
                    triggers
                );
            }

            RaycastHit nearest = default;
            float closest = reach;
            for (int i = 0; i < count; ++i)
            {
                RaycastHit hit = this._hits[i];
                if (
                    hit.distance > closest
                    || IsIgnored(hit.collider, placementBody)
                )
                {
                    continue;
                }

                float distance = (hit.point - ray.origin).sqrMagnitude;
                if (distance <= reach * reach)
                {
                    nearest = hit;
                    closest = hit.distance;
                }
            }

            return nearest;
        }
    }
}
