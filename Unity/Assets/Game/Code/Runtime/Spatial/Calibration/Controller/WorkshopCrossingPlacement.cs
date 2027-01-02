namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Finds a crossing lane in the measured room's free space.</summary>
    public static class WorkshopCrossingPlacement
    {
        private const float Step = .24f;
        private const float PreferredDistance = .64f;

        // The entire .38 m setback and .29 m return ring must fit.
        private const float StandDistance = .67f;
        private const float PlayerClearance = .025f;
        private const float CenterNudge = .11f;
        private const float PassageMargin = .13f;
        private const float FurnitureMargin = .21f;
        private const float TestHeight = 1.8f;
        private const float FloorTolerance = .065f;
        private const float ApproachRadius = .20f;
        private const float DetourPenalty = .75f;
        private const float TurnStep = 15f;
        private const int TurnCount = 12;
        private const int Capacity = 48;

        /// <summary>Finds a test position with space to approach, cross and return.</summary>
        public static Pose? Find(
            MeshCollider floor,
            Transform eye,
            Vector2 wall,
            WorkshopRoomScan scan
        ) =>
            FindPose(
                floor,
                eye.position,
                eye.forward,
                wall,
                scan.Walls,
                scan.WallColliders,
                scan.Furniture
            );

        internal static Pose? FindPose(
            MeshCollider floor,
            Vector3 eye,
            Vector3 direction,
            Vector2 wall,
            IReadOnlyList<WorkshopWall> spans,
            HashSet<Collider> walls,
            HashSet<Collider> furniture
        )
        {
            if (
                !floor.Raycast(
                    new Ray(eye + Vector3.up, Vector3.down),
                    out RaycastHit ground,
                    TestHeight * 2f
                )
            )
            {
                return null;
            }

            var overlaps = new Collider[Capacity];
            var hits = new RaycastHit[Capacity];
            Vector3 look = Vector3
                .ProjectOnPlane(direction, Vector3.up)
                .normalized;
            if (look == Vector3.zero)
            {
                look = Vector3.forward;
            }

            Vector3 preferred = ground.point + look * PreferredDistance;
            Vector3 lane = new(
                wall.x * .5f + PassageMargin,
                TestHeight * .5f,
                wall.y * .5f + StandDistance
            );
            Vector3 centerOffset = Vector3.up * lane.y;
            Vector3 furniturePadding = new(
                FurnitureMargin,
                0f,
                FurnitureMargin
            );
            Pose? best = null;
            float bestScore = float.PositiveInfinity;
            Bounds bounds = floor.bounds;

            TryCenter(preferred);
            Vector3 center = new(
                bounds.center.x,
                ground.point.y,
                bounds.center.z
            );
            TryCenter(center);
            foreach (WorkshopWall span in spans)
            {
                TryCenter(center + span.Inward * CenterNudge);
            }
            for (
                float x = bounds.min.x + Step * .5f;
                x < bounds.max.x;
                x += Step
            )
            {
                for (
                    float z = bounds.min.z + Step * .5f;
                    z < bounds.max.z;
                    z += Step
                )
                {
                    TryCenter(new Vector3(x, ground.point.y, z));
                }
            }

            return best;

            void TryCenter(Vector3 point)
            {
                float distance = (point - preferred).sqrMagnitude;
                if (distance >= bestScore || !OnFloor(point))
                {
                    return;
                }

                Vector3 toEye = ground.point - point;
                foreach (WorkshopWall span in spans)
                {
                    TryDirection(span.Inward);
                }

                for (int i = 0; i < TurnCount; i++)
                {
                    int step = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                    TryDirection(
                        Quaternion.AngleAxis(step * TurnStep, Vector3.up)
                            * -look
                    );
                }

                void TryDirection(Vector3 normal)
                {
                    if (Vector3.Dot(normal, toEye) < 0f)
                    {
                        normal = -normal;
                    }

                    if (
                        Vector3.Dot(normal, toEye)
                        < wall.y * .5f + PlayerClearance
                    )
                    {
                        return;
                    }

                    float alignment = 1f - Vector3.Dot(normal, -look);
                    float score = distance + alignment * PassageMargin;
                    if (score >= bestScore)
                    {
                        return;
                    }

                    Quaternion rotation = Quaternion.LookRotation(normal);
                    Vector3 width = rotation * Vector3.right * lane.x;
                    Vector3 depth = normal * lane.z;
                    if (
                        !OnFloor(point + width + depth)
                        || !OnFloor(point - width + depth)
                        || !OnFloor(point + width - depth)
                        || !OnFloor(point - width - depth)
                        || !OnFloor(point + depth)
                        || !OnFloor(point - depth)
                        || Intersects(
                            point + centerOffset,
                            lane,
                            rotation,
                            walls
                        )
                        || Intersects(
                            point + centerOffset,
                            lane + furniturePadding,
                            rotation,
                            furniture
                        )
                    )
                    {
                        return;
                    }

                    // A table can hide the direct approach while leaving a
                    // usable route around it and a clear crossing lane.
                    if (!ApproachIsClear(point + depth))
                    {
                        score += DetourPenalty;
                    }

                    if (score >= bestScore)
                    {
                        return;
                    }

                    best = new Pose(point, rotation);
                    bestScore = score;
                }
            }

            bool OnFloor(Vector3 point) =>
                floor.Raycast(
                    new Ray(point + Vector3.up * FloorTolerance, Vector3.down),
                    out _,
                    FloorTolerance * 2f
                );

            bool Intersects(
                Vector3 point,
                Vector3 halfSize,
                Quaternion rotation,
                HashSet<Collider> shapes
            )
            {
                if (shapes.Count == 0)
                {
                    return false;
                }

                int count = Physics.OverlapBoxNonAlloc(
                    point,
                    halfSize,
                    overlaps,
                    rotation,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                );
                if (count == overlaps.Length)
                {
                    return true;
                }

                for (int i = 0; i < count; i++)
                {
                    if (shapes.Contains(overlaps[i]))
                    {
                        return true;
                    }
                }

                return false;
            }

            bool ApproachIsClear(Vector3 entry)
            {
                Vector3 travel = entry - ground.point;
                float length = travel.magnitude;
                if (length < ApproachRadius)
                {
                    return true;
                }

                int count = Physics.CapsuleCastNonAlloc(
                    ground.point + Vector3.up * ApproachRadius,
                    ground.point + Vector3.up * (TestHeight - ApproachRadius),
                    ApproachRadius,
                    travel / length,
                    hits,
                    length,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                );
                if (count == hits.Length)
                {
                    return false;
                }

                for (int i = 0; i < count; i++)
                {
                    if (
                        walls.Contains(hits[i].collider)
                        || furniture.Contains(hits[i].collider)
                    )
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }
}
