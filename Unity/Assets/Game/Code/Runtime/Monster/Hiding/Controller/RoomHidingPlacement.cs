namespace Project.Monster
{
    using System.Collections.Generic;
    using Project.Spatial.Infrastructure;
    using UnityEngine;
    using static HidingGeometry;

    /// <summary>Fits optional hiding fixtures on clear floor in a fixed room.</summary>
    public static class RoomHidingPlacement
    {
        private const float Step = .52f;
        private const float InteriorStep = .32f;
        private const float FloorTolerance = .065f;
        private const float WallGap = .12f;
        private const float TestHeight = 1.95f;
        private const float FloorProbe = 2f;
        private const float ApproachWidth = .30f;
        private const string FloorPrefix = "FLOOR_EffectMesh";
        private const float CandleSide = .84f;
        private const float CandleForward = .37f;
        private const float CandleSpacing = .19f;
        private const float CandleClearance = .12f;
        private const float CandleKeepApart = .26f;
        private const int CandleChecks = 3;
        private static readonly Vector3[] _directions =
        {
            Vector3.forward,
            Vector3.right,
            Vector3.back,
            Vector3.left,
        };

        /// <summary>Loads the same authored fixture used by the workshop.</summary>
        public static HidingSpot Create(
            bool curtain,
            Transform room,
            Vector3 point,
            Quaternion rotation
        )
        {
            string key = curtain ? Curtain : Barrel;
            GameObject prefab = Resources.Load<GameObject>(
                ResourceFolder + key
            );
            return prefab
                ? Object
                    .Instantiate(prefab, point, rotation, room)
                    .GetComponent<HidingSpot>()
                : null;
        }

        /// <summary>Reuses installed covers, adding only fixtures that fit.</summary>
        public static HidingSpot[] Install(Transform room)
        {
            HidingSpot[] fixtures = room.GetComponentsInChildren<HidingSpot>();
            if (fixtures.Length != 0)
            {
                return fixtures;
            }

            MeshCollider floor = null;
            foreach (
                MeshCollider candidate in room.GetComponentsInChildren<MeshCollider>()
            )
            {
                if (
                    candidate.name.StartsWith(
                        FloorPrefix,
                        System.StringComparison.Ordinal
                    )
                    && (
                        !floor
                        || candidate.bounds.size.sqrMagnitude
                            > floor.bounds.size.sqrMagnitude
                    )
                )
                {
                    floor = candidate;
                }
            }

            if (!floor)
            {
                return fixtures;
            }

            Physics.SyncTransforms();
            Collider[] checks = new Collider[32];
            HidingSpot curtain = null;
            if (FindPose(floor, true, null, checks, null) is Pose curtainPose)
            {
                curtain = Create(
                    true,
                    room,
                    curtainPose.position,
                    curtainPose.rotation
                );
            }

            if (
                FindPose(floor, false, curtain, checks, null) is Pose barrelPose
            )
            {
                Create(false, room, barrelPose.position, barrelPose.rotation);
            }

            return room.GetComponentsInChildren<HidingSpot>();
        }

        /// <summary>Finds the safe pose closest to the workshop's intended position.</summary>
        /// <param name="floor">The measured walking surface.</param>
        /// <param name="curtain">Whether the refuge needs a clear strip behind it.</param>
        /// <param name="preferred">Preferred position in front of the player.</param>
        /// <param name="walls">Measured wall spans available in this room.</param>
        /// <param name="accept">An optional fit requirement for the surrounding stage.</param>
        /// <returns>A pose on clear floor, if the cover fits.</returns>
        public static Pose? FindWorkshopPose(
            MeshCollider floor,
            bool curtain,
            Vector3 preferred,
            IReadOnlyList<WorkshopWall> walls,
            System.Predicate<Pose> accept = null
        ) =>
            FindPose(
                floor,
                curtain,
                null,
                new Collider[32],
                preferred,
                walls,
                accept
            );

        private static Pose? FindPose(
            MeshCollider floor,
            bool curtain,
            HidingSpot reserved,
            Collider[] checks,
            Vector3? preferred,
            IReadOnlyList<WorkshopWall> walls = null,
            System.Predicate<Pose> accept = null
        )
        {
            Bounds bounds = floor.bounds;
            float width = curtain ? CurtainWidth * .5f : BarrelRadius;
            float depth = curtain ? CurtainHideDepth * .5f : BarrelRadius;
            Pose? best = null;
            float distance = float.PositiveInfinity;
            if (walls != null && walls.Count > 0)
            {
                foreach (WorkshopWall wall in walls)
                {
                    ScanStrip(wall);
                }
            }
            else
            {
                foreach (Vector3 inward in _directions)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, inward);
                    float halfDepth = Mathf.Abs(
                        Vector3.Dot(bounds.extents, inward)
                    );
                    float wallWidth = Mathf.Abs(Vector3.Dot(bounds.size, side));
                    ScanStrip(
                        new WorkshopWall(
                            bounds.center - inward * halfDepth,
                            inward,
                            wallWidth
                        )
                    );
                    if (best.HasValue && !preferred.HasValue)
                    {
                        return best;
                    }
                }
            }

            // A furnished room can have a clear aisle even when every wall
            // is occupied. Search the actual floor in fixed-size steps.
            if (!curtain && !best.HasValue)
            {
                for (
                    float z = bounds.min.z + depth;
                    z <= bounds.max.z - depth;
                    z += InteriorStep
                )
                {
                    for (
                        float x = bounds.min.x + width;
                        x <= bounds.max.x - width;
                        x += InteriorStep
                    )
                    {
                        Vector3 point = new(x, bounds.center.y, z);
                        if (
                            OverlapsCurtain(reserved, point, width)
                            || !OnFloor(floor, point, out float height)
                        )
                        {
                            continue;
                        }

                        point.y = height;
                        if (
                            !Fits(
                                floor,
                                point,
                                new Vector2(width, depth),
                                Quaternion.identity,
                                checks
                            )
                        )
                        {
                            continue;
                        }

                        foreach (Vector3 inward in _directions)
                        {
                            Vector3 approach =
                                point + inward * InspectionStandOff;
                            Quaternion rotation = Quaternion.LookRotation(
                                inward
                            );
                            if (
                                !OverlapsCurtain(
                                    reserved,
                                    approach,
                                    ApproachWidth
                                )
                                && Fits(
                                    floor,
                                    approach,
                                    Vector2.one * ApproachWidth,
                                    rotation,
                                    checks
                                )
                            )
                            {
                                if (!preferred.HasValue)
                                {
                                    return new Pose(point, rotation);
                                }

                                KeepCloser(point, rotation);
                            }
                        }
                    }
                }
            }

            return best;

            void ScanStrip(WorkshopWall wall)
            {
                Vector3 inward = wall.Inward;
                Vector3 side = Vector3.Cross(Vector3.up, inward);
                float span = wall.Width * .5f - width - WallGap;
                Quaternion rotation = Quaternion.LookRotation(inward);
                float inset = curtain ? depth * 2f + WallGap : depth + WallGap;
                for (float lateral = -span; lateral <= span; lateral += Step)
                {
                    Vector3 point =
                        wall.Center + inward * inset + side * lateral;
                    if (
                        !OnFloor(floor, point, out float y)
                        || OverlapsCurtain(reserved, point, width)
                    )
                    {
                        continue;
                    }

                    point.y = y;
                    Vector3 center =
                        point - (curtain ? inward * depth : Vector3.zero);
                    Vector3 approach =
                        point
                        + inward
                            * (curtain ? CurtainStandOff : InspectionStandOff)
                        + (curtain ? side * CurtainApproachX : Vector3.zero);
                    if (
                        Fits(
                            floor,
                            center,
                            new Vector2(width, depth),
                            rotation,
                            checks,
                            curtain ? CurtainHeight : TestHeight
                        )
                        && Fits(
                            floor,
                            approach,
                            Vector2.one * ApproachWidth,
                            rotation,
                            checks
                        )
                    )
                    {
                        KeepCloser(point, rotation);
                        if (!preferred.HasValue)
                        {
                            return;
                        }
                    }
                }
            }

            void KeepCloser(Vector3 point, Quaternion rotation)
            {
                Vector3 towards = preferred.GetValueOrDefault() - point;
                towards.y = 0f;
                float score = towards.sqrMagnitude;
                if (score < distance)
                {
                    Pose pose = new(point, rotation);
                    if (accept == null || accept(pose))
                    {
                        best = pose;
                        distance = score;
                    }
                }
            }
        }

        /// <summary>Seats lights next to the cover, clear of its entry route.</summary>
        /// <param name="floor">The measured walking surface.</param>
        /// <param name="cover">The fitted refuge.</param>
        /// <param name="side">Negative for the left side, positive for the right.</param>
        /// <param name="other">A candle already placed, if there is one.</param>
        /// <param name="point">Position at floor level when an opening exists.</param>
        /// <returns>Whether a clear side position was found.</returns>
        public static bool TryFindCandle(
            MeshCollider floor,
            Transform cover,
            float side,
            Vector3? other,
            out Vector3 point
        )
        {
            Collider[] checks = new Collider[32];
            for (int row = 0; row < CandleChecks; row++)
            {
                for (int i = 0; i < CandleChecks; i++)
                {
                    point = cover.TransformPoint(
                        CandleOffset(side)
                            + new Vector3(
                                side * i * CandleSpacing,
                                0f,
                                row * CandleSpacing
                            )
                    );
                    if (!OnFloor(floor, point, out float height))
                    {
                        continue;
                    }

                    point.y = height;
                    if (
                        (
                            !other.HasValue
                            || (point - other.Value).sqrMagnitude
                                >= CandleKeepApart * CandleKeepApart
                        )
                        && Fits(
                            floor,
                            point,
                            Vector2.one * CandleClearance,
                            Quaternion.identity,
                            checks
                        )
                    )
                    {
                        return true;
                    }
                }
            }

            point = default;
            return false;
        }

        /// <summary>Gets the default floor candle position in the cover frame.</summary>
        /// <param name="side">Negative for the left side, positive for the right.</param>
        /// <returns>The offset from the cover's footing.</returns>
        public static Vector3 CandleOffset(float side) =>
            new(side * CandleSide, 0f, CandleForward);

        private static bool OverlapsCurtain(
            HidingSpot curtain,
            Vector3 point,
            float radius
        )
        {
            if (!curtain)
            {
                return false;
            }

            Vector3 local = curtain.transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) < CurtainWidth * .5f + radius + WallGap
                && local.z > -CurtainHideDepth - radius
                && local.z < ApproachWidth + radius;
        }

        private static bool Fits(
            MeshCollider floor,
            Vector3 center,
            Vector2 size,
            Quaternion rotation,
            Collider[] checks,
            float clearanceHeight = TestHeight
        )
        {
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner =
                        center
                        + rotation * new Vector3(x * size.x, 0f, z * size.y);
                    if (
                        !OnFloor(floor, corner, out float height)
                        || Mathf.Abs(height - center.y) > FloorTolerance
                    )
                    {
                        return false;
                    }
                }
            }

            Vector3 half = new(size.x, clearanceHeight * .5f, size.y);
            int count = Physics.OverlapBoxNonAlloc(
                center + Vector3.up * (half.y + FloorTolerance),
                half,
                checks,
                rotation,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            if (count >= checks.Length)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                if (checks[i] != floor)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool OnFloor(
            MeshCollider floor,
            Vector3 point,
            out float height
        )
        {
            point.y = floor.bounds.max.y + FloorProbe;
            bool hit = floor.Raycast(
                new Ray(point, Vector3.down),
                out RaycastHit contact,
                floor.bounds.size.y + FloorProbe * 2f
            );
            height = contact.point.y;
            return hit;
        }
    }
}
