namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Monster;
    using UnityEngine;

    /// <summary>One recovery timer for geometry and invalid barrel routes.</summary>
    internal sealed class RoomReturnZone : System.IDisposable
    {
        private const float Radius = .29f;
        private const float FallbackHeight = 2.45f;
        private const float CeilingSearch = 5f;
        private const float OverheadClearance = .21f;
        private const string Floor = "FLOOR_EffectMesh";
        private const string Ceiling = "CEILING_EffectMesh";
        private const string Vault = "Vaulted stone ceiling";

        private readonly Transform _room;
        private readonly RoomCrossingProbe _probe;
        private readonly Collider[] _ceilings;
        private MeshCollider _floor;
        private RoomReturnMarker _marker;
        private Vector3? _safeHead;
        private BarrelHidingSpot _barrel;
        private Vector3 _return;
        private float _remaining;
        private float _height;
        private bool _active;

        internal RoomReturnZone(Transform room)
        {
            this._room = room;
            this._probe = new RoomCrossingProbe(room);
            var ceilings = new System.Collections.Generic.List<Collider>();
            foreach (
                MeshCollider shape in room.GetComponentsInChildren<MeshCollider>()
            )
            {
                if (
                    shape.name.StartsWith(
                        Floor,
                        System.StringComparison.Ordinal
                    )
                )
                {
                    if (
                        !this._floor
                        || shape.bounds.size.sqrMagnitude
                            > this._floor.bounds.size.sqrMagnitude
                    )
                    {
                        this._floor = shape;
                    }
                }
                else if (IsCeiling(shape))
                {
                    ceilings.Add(shape);
                }
            }

            this._ceilings = ceilings.ToArray();
        }

        internal float? Remaining => this._active ? this._remaining : null;

        internal TextId Warning =>
            !this._barrel ? TextId.Hiding_ReturnZone
            : this._barrel.MustClimbOut ? TextId.Hiding_ClimbOut
            : TextId.Hiding_LeaveBarrel;

        internal void UseFloor(MeshCollider floor) => this._floor = floor;

        internal bool Tick(Vector3 head, BarrelHidingSpot invalid, float dt)
        {
            if (this._active)
            {
                Vector3 center = this._room.TransformPoint(this._return);
                this._marker.Show(center, Radius, this._height);
                this._remaining = Mathf.Max(0f, this._remaining - dt);
                if (this._remaining == 0f)
                {
                    return true;
                }

                Vector3 offset = head - center;
                offset.y = 0f;
                if (!invalid && offset.sqrMagnitude <= Radius * Radius)
                {
                    this.Reset();
                    this._safeHead = head;
                    this._probe.Sample(head, this.FloorAt(head));
                }

                return false;
            }

            if (invalid)
            {
                Vector3 start =
                    this._safeHead
                    ?? invalid.transform.position + invalid.transform.forward;
                this.Begin(start, invalid, head.y);
                return false;
            }

            if (this._probe.Sample(head, this.FloorAt(head)) is Vector3 from)
            {
                this.Begin(from, null, head.y);
                return false;
            }

            this._safeHead = head;
            return false;
        }

        internal void Reset()
        {
            this._active = false;
            this._barrel = null;
            this._safeHead = null;
            this._remaining = 0f;
            this.Suspend();
        }

        internal void Suspend()
        {
            this._probe.Reset();
            this._marker?.Hide();
        }

        private void Begin(Vector3 at, BarrelHidingSpot barrel, float eyeHeight)
        {
            at.y = this.FloorAt(at);
            this._return = this._room.InverseTransformPoint(at);
            this._barrel = barrel;
            this._active = true;
            this._remaining = GameConfiguration.Float(
                SettingId.Hiding_GraceSeconds
            );
            this._height = this.CeilingAt(at, eyeHeight);
            this._marker ??= new RoomReturnMarker(this._room);
            this._marker.Show(at, Radius, this._height);
        }

        private float FloorAt(Vector3 point)
        {
            if (
                this._floor
                && this._floor.Raycast(
                    new Ray(point + Vector3.up * CeilingSearch, Vector3.down),
                    out RaycastHit hit,
                    CeilingSearch * 2f
                )
            )
            {
                return hit.point.y;
            }

            return this._floor
                ? this._floor.bounds.max.y
                : this._room.position.y;
        }

        private float CeilingAt(Vector3 center, float eyeHeight)
        {
            float minimum =
                Mathf.Max(eyeHeight - center.y, 0f) + OverheadClearance;
            float height = float.PositiveInfinity;
            Ray ray = new(center, Vector3.up);
            foreach (Collider ceiling in this._ceilings)
            {
                if (
                    ceiling
                    && ceiling.Raycast(ray, out RaycastHit hit, CeilingSearch)
                    && hit.distance >= minimum
                )
                {
                    height = Mathf.Min(height, hit.distance);
                }
            }

            // The workshop vault is fitted after the session is constructed.
            if (float.IsPositiveInfinity(height))
            {
                foreach (
                    MeshCollider ceiling in this._room.GetComponentsInChildren<MeshCollider>()
                )
                {
                    if (
                        IsCeiling(ceiling)
                        && ceiling.Raycast(
                            ray,
                            out RaycastHit hit,
                            CeilingSearch
                        )
                        && hit.distance >= minimum
                    )
                    {
                        height = Mathf.Min(height, hit.distance);
                    }
                }
            }

            return float.IsPositiveInfinity(height)
                ? Mathf.Max(FallbackHeight, minimum)
                : height;
        }

        private static bool IsCeiling(Collider shape) =>
            shape.name.StartsWith(Ceiling, System.StringComparison.Ordinal)
            || shape.name == Vault;

        public void Dispose() => this._marker?.Dispose();
    }
}
