namespace Project.Interface
{
    using UnityEngine;

    /// <summary>Detects a complete physical passage through room geometry.</summary>
    internal sealed class RoomCrossingProbe
    {
        private const float MinTravel = .004f;
        private const float MaxSampleGap = .75f;
        private const float ExitClearance = .065f;
        private const float ReturnOffset = .38f;
        private const float HeadToTorso = .69f;
        private const float HeadToHip = .45f;
        private const float HorizontalFace = .65f;
        private const int HitCapacity = 24;
        private const string Wall = "WALL_FACE_EffectMesh";

        private readonly Transform _room;
        private readonly RaycastHit[] _hits = new RaycastHit[HitCapacity];
        private readonly Passage[] _probes = new Passage[3];
        private Vector3? _previous;

        private struct Passage
        {
            public Collider Collider;
            public Vector3 Entry;
            public Vector3 Normal;
            public Vector3 Start;
            public Vector3 Return;
            public Vector3? Exit;
        }

        internal RoomCrossingProbe(Transform room) => this._room = room;

        internal void Reset()
        {
            this._previous = null;
            System.Array.Clear(this._probes, 0, this._probes.Length);
        }

        internal Vector3? Sample(Vector3 head, float floor)
        {
            Vector3 from = this._previous.GetValueOrDefault(head);
            this._previous = head;
            Vector3 motion = head - from;
            motion.y = 0f;
            float distance = motion.magnitude;
            if (distance > MaxSampleGap)
            {
                this.Reset();
                this._previous = head;
                return null;
            }

            if (distance < MinTravel)
            {
                // Accumulate small steps from a slow walk.
                this._previous = from;
                return null;
            }

            float height = Mathf.Max(head.y - floor, 0f);
            return this.Cross(0, head, motion, distance)
                ?? this.Cross(
                    1,
                    new Vector3(head.x, floor + height * HeadToTorso, head.z),
                    motion,
                    distance
                )
                ?? this.Cross(
                    2,
                    new Vector3(head.x, floor + height * HeadToHip, head.z),
                    motion,
                    distance
                );
        }

        private Vector3? Cross(
            int probe,
            Vector3 end,
            Vector3 motion,
            float length
        )
        {
            ref Passage passage = ref this._probes[probe];
            Vector3 direction = motion / length;
            Vector3 start = end - motion;
            if (!passage.Collider)
            {
                RaycastHit entry = this.FindSide(
                    start,
                    direction,
                    length,
                    false
                );
                bool fromBack = !entry.collider;
                if (fromBack)
                {
                    entry = this.FindSide(end, -direction, length, true);
                }

                if (!entry.collider)
                {
                    return null;
                }

                Vector3 normal = fromBack ? -entry.normal : entry.normal;
                Vector3 away = Vector3
                    .ProjectOnPlane(normal, Vector3.up)
                    .normalized;
                passage = new Passage
                {
                    Collider = entry.collider,
                    Entry = entry.point,
                    Normal = normal,
                    Start = entry.point - direction * ReturnOffset,
                    Return = entry.point + away * ReturnOffset,
                    Exit = IsWallPlane(entry.collider) ? entry.point : null,
                };
            }

            float progress = Vector3.Dot(end - passage.Entry, passage.Normal);
            if (progress >= ExitClearance)
            {
                passage = default;
                return null;
            }

            if (!passage.Exit.HasValue && progress < 0f)
            {
                // Cast from the current point back towards the original side.
                // A solid collider only supplies its far face once exited.
                Vector3 target = passage.Start;
                target.y = end.y;
                Vector3 back = target - end;
                if (
                    passage.Collider.Raycast(
                        new Ray(end, back.normalized),
                        out RaycastHit leave,
                        back.magnitude
                    )
                    && Vector3.Dot(leave.normal, passage.Normal) < -.15f
                )
                {
                    passage.Exit = leave.point;
                }
            }

            if (
                passage.Exit is Vector3 exit
                && Vector3.Dot(end - exit, passage.Normal) < -ExitClearance
            )
            {
                Vector3 anchor = passage.Return;
                this.Reset();
                this._previous = end;
                return anchor;
            }

            // Walking around an edge before reaching the far face cancels
            // the candidate. A true exit is handled by the test above.
            Bounds bounds = passage.Collider.bounds;
            bounds.Expand(ExitClearance * 2f);
            if (!bounds.Contains(end))
            {
                passage = default;
            }

            return null;
        }

        private RaycastHit FindSide(
            Vector3 origin,
            Vector3 direction,
            float distance,
            bool wallOnly
        )
        {
            int count = Physics.RaycastNonAlloc(
                origin,
                direction,
                this._hits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            RaycastHit nearest = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = this._hits[i];
                Collider shape = hit.collider;
                if (
                    hit.distance < best
                    && Mathf.Abs(hit.normal.y) < HorizontalFace
                    && (!wallOnly || IsWallPlane(shape))
                    && !shape.attachedRigidbody
                    && shape.transform.IsChildOf(this._room)
                    && !shape.GetComponentInParent<Project.Monster.HidingSpot>()
                )
                {
                    nearest = hit;
                    best = hit.distance;
                }
            }

            return nearest;
        }

        private static bool IsWallPlane(Collider collider) =>
            collider is MeshCollider
            && collider.name.StartsWith(Wall, System.StringComparison.Ordinal);
    }
}
