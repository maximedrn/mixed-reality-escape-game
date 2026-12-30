#if UNITY_EDITOR
namespace Project.Interface
{
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Monster;
    using UnityEngine;
    using static Project.Interface.Constants.DesktopRoomConstants;

    /// <summary>Moves the preview viewpoint inside the measured room.</summary>
    internal sealed class DesktopRoomWalker
    {
        private readonly Transform _head;
        private readonly Transform _room;
        private readonly MeshCollider _floor;
        private readonly RaycastHit[] _hits = new RaycastHit[HitCapacity];
        private readonly float _standingHeight;

        /// <summary>
        /// Initializes a new instance of the <see cref="DesktopRoomWalker"/>
        /// class.
        /// </summary>
        /// <param name="head">The captured preview camera transform.</param>
        /// <param name="room">The fixed room geometry.</param>
        internal DesktopRoomWalker(Transform head, Transform room)
        {
            this._head = head;
            this._room = room;
            this._floor = room.GetComponentsInChildren<MeshCollider>()
                .FirstOrDefault(candidate => candidate.name == Floor);
            Physics.SyncTransforms();
            this._standingHeight = this.TryFloor(head.position, out float floor)
                ? head.position.y - floor
                : GameConfiguration.Float(SettingId.Desktop_EyeHeight);
            this.PlaceInOpenSpace();
        }

        /// <summary>
        /// Moves and crouches using the same fixed scene colliders.
        /// </summary>
        /// <param name="input">Forward and horizontal intent.</param>
        /// <param name="crouch">Whether to lower the simulated head.</param>
        /// <param name="delta">Unscaled frame time capped for physics.</param>
        internal void Move(Vector2 input, bool crouch, float delta)
        {
            Vector3 forward = Vector3
                .ProjectOnPlane(this._head.forward, Vector3.up)
                .normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float speed = GameConfiguration.Float(SettingId.Desktop_Speed);
            Vector3 distance =
                Vector3.ClampMagnitude(
                    (forward * input.y) + (right * input.x),
                    1f
                ) * (speed * delta);

            // Test each axis so a diagonal stride can slide along a wall.
            this.TryStep(Vector3.right * distance.x);
            this.TryStep(Vector3.forward * distance.z);
            this.UpdateHeight(crouch, delta);
        }

        /// <summary>
        /// Starts near the captured viewpoint on the room's walkable region.
        /// </summary>
        private void PlaceInOpenSpace()
        {
            MonsterNavigation layout = MonsterNavMeshBuilder.Build(this._room);
            if (layout == null || layout.MainRegion.Count == 0)
            {
                return;
            }

            Vector3 localHead = this._room.InverseTransformPoint(
                this._head.position
            );
            Vector3 closest = layout
                .MainRegion.OrderBy(point => (point - localHead).sqrMagnitude)
                .First();
            Vector3 feet = this._room.TransformPoint(closest);
            if (this.TryFloor(feet, out float floor))
            {
                feet.y = floor;
            }

            this._head.position = feet + (Vector3.up * this._standingHeight);
        }

        /// <summary>
        /// Moves through free space above the scanned floor only.
        /// </summary>
        /// <param name="step">
        /// One horizontal component of the displacement.
        /// </param>
        private void TryStep(Vector3 step)
        {
            float distance = step.magnitude;
            Vector3 current = this._head.position;
            if (
                distance <= 0f
                || !this.TryFloor(current + step, out float floor)
            )
            {
                return;
            }

            Vector3 basePoint = new(
                current.x,
                floor + BodyRadius + SurfaceMargin,
                current.z
            );
            Vector3 top = current - (Vector3.up * BodyRadius);
            int count = Physics.CapsuleCastNonAlloc(
                basePoint,
                top,
                BodyRadius,
                step / distance,
                this._hits,
                distance + SurfaceMargin,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            if (!this.Blocked(count))
            {
                this._head.position = current + step;
            }
        }

        /// <summary>
        /// Adopts the configured stance within overhead clearance.
        /// </summary>
        /// <param name="crouch">Whether the lower stance is requested.</param>
        /// <param name="delta">Unscaled frame time.</param>
        private void UpdateHeight(bool crouch, float delta)
        {
            Vector3 head = this._head.position;
            if (!this.TryFloor(head, out float floor))
            {
                return;
            }

            float eye = crouch
                ? GameConfiguration.Float(SettingId.Desktop_CrouchHeight)
                : this._standingHeight;
            float height = Mathf.MoveTowards(
                head.y,
                floor + eye,
                GameConfiguration.Float(SettingId.Desktop_Speed) * delta
            );
            float rise = height - head.y;
            if (rise > 0f && this.CeilingBlocks(head, rise))
            {
                return;
            }

            head.y = height;
            this._head.position = head;
        }

        /// <summary>Checks head clearance when standing up.</summary>
        /// <param name="head">The current eye position.</param>
        /// <param name="rise">The proposed increase in height.</param>
        /// <returns>Whether a room collider prevents standing.</returns>
        private bool CeilingBlocks(Vector3 head, float rise)
        {
            int count = Physics.SphereCastNonAlloc(
                head - (Vector3.up * BodyRadius),
                BodyRadius,
                Vector3.up,
                this._hits,
                rise,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            return this.Blocked(count);
        }

        /// <summary>Ignores helpers outside the scanned room.</summary>
        /// <param name="count">Number of recorded collision hits.</param>
        /// <returns>
        /// Whether the step would enter a measured obstruction.
        /// </returns>
        private bool Blocked(int count)
        {
            for (int i = 0; i < count; ++i)
            {
                Collider shape = this._hits[i].collider;
                if (
                    shape
                    && shape != this._floor
                    && shape.transform.IsChildOf(this._room)
                )
                {
                    return true;
                }
            }

            return count == this._hits.Length;
        }

        /// <summary>Tests a point against the real room footprint.</summary>
        /// <param name="position">The horizontal camera location.</param>
        /// <param name="floor">The height of the scanned floor.</param>
        /// <returns>Whether the point is over the scanned floor.</returns>
        private bool TryFloor(Vector3 position, out float floor)
        {
            floor = 0f;
            if (!this._floor)
            {
                return false;
            }

            position.y = this._floor.bounds.max.y + FloorProbe;
            bool hit = this._floor.Raycast(
                new Ray(position, Vector3.down),
                out RaycastHit surface,
                FloorProbe + FloorProbe
            );
            floor = surface.point.y;
            return hit;
        }
    }
}
#endif
