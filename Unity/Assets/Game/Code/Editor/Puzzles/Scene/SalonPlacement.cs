namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using UnityEngine;
    using static Project.Editor.Constants.SalonEscapeLayout;

    /// <summary>Finds reachable supports in the fixed scan geometry.</summary>
    internal sealed class SalonPlacement
    {
        private readonly List<(Vector3 Position, bool Exit)> _reserved = new();
        private readonly HashSet<BoxCollider> _usedTables = new();
        private readonly MeshCollider _floor;
        private readonly BoxCollider[] _furniture;
        private readonly BoxCollider[] _tables;
        private readonly MeshFilter[] _walls;

        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="SalonPlacement"/> class.
        /// </summary>
        /// <param name="room">Root of the aligned scan.</param>
        internal SalonPlacement(Transform room)
        {
            this._floor = room.GetComponentsInChildren<MeshCollider>()
                .FirstOrDefault(floor =>
                    floor.name == Constants.RoomDecorationConstants.Floor
                );
            this._furniture = room.GetComponentsInChildren<BoxCollider>()
                .Where(box =>
                    box.transform.parent
                    && box.transform.parent.name
                        == Constants
                            .ScanSpaceSceneBuilderConstants
                            .FurnitureRootName
                )
                .ToArray();
            this._tables = this
                ._furniture.Where(box =>
                    box.name.StartsWith(
                        Constants.RoomDecorationConstants.Table,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .OrderBy(box => box.name, StringComparer.Ordinal)
                .ToArray();
            this._walls = room.GetComponentsInChildren<MeshFilter>()
                .Where(wall => wall.name == Wall && wall.sharedMesh)
                .OrderByDescending(wall => wall.sharedMesh.bounds.size.x)
                .ToArray();

            if (!this._floor || this._walls.Length == 0)
            {
                throw MissingSpace();
            }
        }

        /// <summary>
        /// Reserves a wall segment for an inward-opening exit.
        /// </summary>
        /// <returns>The door at floor height in world space.</returns>
        internal Pose Door() => this.WallStation(true);

        /// <summary>
        /// Reserves a tabletop wide and deep enough for the workshop.
        /// </summary>
        /// <param name="pose">The reachable tabletop pose.</param>
        /// <param name="size">Width and depth from the accessible edge.</param>
        /// <returns>Whether the workshop fits on a free table.</returns>
        internal bool AlchemyTable(out Pose pose, out Vector2 size)
        {
            bool found = this.TryTable(
                out pose,
                out BoxCollider table,
                AlchemyFits
            );
            size = found ? TableSize(table, pose) : Vector2.zero;
            return found;
        }

        /// <summary>
        /// Reserves a tray position clear of the actual walls.
        /// </summary>
        /// <param name="pose">The reachable tabletop pose.</param>
        /// <returns>Whether the complete tray fits on a free table.</returns>
        internal bool MazeTable(out Pose pose) =>
            this.TryTable(out pose, out _, MazeFits);

        /// <summary>
        /// Reserves a free part of the actual measured walls.
        /// </summary>
        /// <param name="pose">The wall-facing support.</param>
        /// <returns>Whether the fixture can be mounted.</returns>
        internal bool Shelf(out Pose pose)
        {
            if (
                !this.FindWall(false, StationHeight, out pose)
                && !this.FindWall(false, RaisedStationHeight, out pose)
            )
            {
                return false;
            }

            this._reserved.Add((pose.position, false));
            return true;
        }

        /// <summary>Places the paint near its potion mixing table.</summary>
        /// <param name="table">
        /// The measured location of the working area.
        /// </param>
        /// <param name="pose">The closest suitable wall mount.</param>
        /// <returns>Whether a wall is visible from the working area.</returns>
        internal bool ShelfNear(Vector3 table, out Pose pose)
        {
            if (
                this.FindWall(false, StationHeight, out pose, table)
                || this.FindWall(false, RaisedStationHeight, out pose, table)
            )
            {
                this._reserved.Add((pose.position, false));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the area of the captured floor in square meters.
        /// </summary>
        /// <returns>The measured horizontal extent.</returns>
        internal float FloorArea()
        {
            Mesh mesh = this._floor.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            int[] indices = mesh.triangles;
            float area = 0f;
            for (
                int i = 0;
                i < indices.Length;
                i += UnitConstants.IndicesPerTriangle
            )
            {
                Transform frame = this._floor.transform;
                Vector3 a = frame.TransformPoint(vertices[indices[i]]);
                Vector3 b = frame.TransformPoint(vertices[indices[i + 1]]);
                Vector3 c = frame.TransformPoint(
                    vertices[indices[i + UnitConstants.DiameterFactor]]
                );
                float upward = Vector3.Cross(b - a, c - a).y;
                area += Mathf.Max(0f, upward) * Half;
            }

            return area;
        }

        /// <summary>
        /// Chooses an accessible scanned bookcase or cabinet.
        /// </summary>
        /// <param name="pose">The accessible cabinet front.</param>
        /// <param name="volume">The measured outer cabinet collider.</param>
        /// <param name="boards">The actual shelf surfaces.</param>
        /// <returns>Whether a sufficiently wide front was found.</returns>
        internal bool Cabinet(
            out Pose pose,
            out BoxCollider volume,
            out float[] boards
        )
        {
            foreach (
                BoxCollider box in this._furniture.Where(box =>
                    box.name.Contains(
                        EscapeSetLayout.Bookcase,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            )
            {
                if (this.TryCabinetFront(box, out pose))
                {
                    boards = BookcaseShelves.Read(box, pose);
                    if (boards.Length > 0)
                    {
                        this._reserved.Add((pose.position, false));
                        volume = box;
                        return true;
                    }
                }
            }

            pose = default;
            volume = null;
            boards = Array.Empty<float>();
            return false;
        }

        /// <summary>
        /// Reserves a cluster for the three walkable hatches.
        /// </summary>
        /// <param name="tiles">The clear floor positions.</param>
        /// <returns>Whether the player has room to walk between them.</returns>
        internal bool Tiles(out Vector3[] tiles)
        {
            foreach (Vector3 center in this.FloorCandidates())
            {
                tiles = EscapeSetLayout
                    .TileOffsets.Select(offset => center + offset)
                    .ToArray();
                if (
                    tiles.All(point =>
                        this.ValidFootprint(point)
                        && !this.IsReserved(point, false)
                    )
                )
                {
                    for (int i = 0; i < tiles.Length; i++)
                    {
                        Vector3 tile = tiles[i];
                        this.HasFloor(tile, out tile.y);
                        tiles[i] = tile;
                        this._reserved.Add((tile, false));
                    }

                    return true;
                }
            }

            tiles = Array.Empty<Vector3>();
            return false;
        }

        /// <summary>Finds reachable variants away from the pulley.</summary>
        /// <param name="from">The mechanism pose.</param>
        /// <param name="count">The requested number of alternatives.</param>
        /// <returns>A set of accessible, separated floor locations.</returns>
        internal Vector3[] RemotePoints(Vector3 from, int count)
        {
            List<Vector3> chosen = new();
            foreach (
                Vector3 point in this.FloorCandidates()
                    .OrderBy(this.WallDistance)
                    .ThenByDescending(candidate =>
                        HorizontalGap(from, candidate)
                    )
            )
            {
                if (
                    this.ValidFootprint(point)
                    && !this.IsReserved(point, false)
                    && HorizontalGap(from, point)
                        > EscapeSetLayout.RemoteDistance
                    && chosen.All(previous =>
                        HorizontalGap(previous, point)
                        > EscapeSetLayout.VariantSpacing
                    )
                )
                {
                    chosen.Add(point);
                    if (chosen.Count == count)
                    {
                        break;
                    }
                }
            }

            return chosen.ToArray();
        }

        /// <summary>
        /// Checks that all props fit inside the measured top.
        /// </summary>
        /// <param name="table">The furniture supporting the workshop.</param>
        /// <param name="pose">Candidate position and local orientation.</param>
        /// <returns>Whether the complete alchemy layout fits.</returns>
        private static bool AlchemyFits(BoxCollider table, Pose pose)
        {
            Vector2 size = TableSize(table, pose);
            return size.x >= AlchemyWorkshopLayout.MinimumWidth
                && size.y >= AlchemyWorkshopLayout.MinimumDepth;
        }

        /// <summary>Measures the top relative to the reachable edge.</summary>
        /// <param name="table">The box mapped to the furniture top.</param>
        /// <param name="pose">The workshop's approach frame.</param>
        /// <returns>Widths in meters across and away from the player.</returns>
        private static Vector2 TableSize(BoxCollider table, Pose pose)
        {
            Vector3 row = table.transform.TransformVector(
                Vector3.right * table.size.x
            );
            Vector3 depth = table.transform.TransformVector(
                Vector3.forward * table.size.z
            );
            Quaternion inverse = Quaternion.Inverse(pose.rotation);
            Vector3 localRow = inverse * row;
            Vector3 localDepth = inverse * depth;
            return new Vector2(
                Mathf.Abs(localRow.x) + Mathf.Abs(localDepth.x),
                Mathf.Abs(localRow.z) + Mathf.Abs(localDepth.z)
            );
        }

        /// <summary>
        /// Tests the lifted tray envelope against walls and props.
        /// </summary>
        /// <param name="table">Furniture supporting the tray.</param>
        /// <param name="pose">Candidate position and local orientation.</param>
        /// <returns>Whether the tray and handles have clearance.</returns>
        private static bool MazeFits(BoxCollider table, Pose pose)
        {
            Vector3 center =
                pose.position + (pose.rotation * EscapeSetLayout.MazeCenter);
            Vector3 half = EscapeSetLayout.MazeStationExtent;
            center.y = table.bounds.max.y + half.y + ContactSlop;
            Collider[] clashes = Physics.OverlapBox(
                center,
                half,
                pose.rotation,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            return clashes.All(hit => hit.transform.IsChildOf(table.transform));
        }

        /// <summary>
        /// Reports a layout with insufficient reachable geometry.
        /// </summary>
        /// <returns>The editor build error.</returns>
        private static InvalidOperationException MissingSpace() =>
            new(GameConfiguration.Text(TextId.Puzzle_InstallFailed));

        /// <summary>
        /// Checks an approach point against the furniture footprint.
        /// </summary>
        /// <param name="shape">A measured furniture box.</param>
        /// <param name="point">A prospective standing location.</param>
        /// <returns>Whether that standing space is obstructed.</returns>
        private static bool Obstructs(BoxCollider shape, Vector3 point)
        {
            if (shape.bounds.size.y < ReachClearance)
            {
                return false;
            }

            Vector3 local =
                shape.transform.InverseTransformPoint(point) - shape.center;
            Vector3 radius = shape.size * Half;
            return Mathf.Abs(local.x) < radius.x + ReachClearance
                && Mathf.Abs(local.z) < radius.z + ReachClearance;
        }

        /// <summary>
        /// Measures the fixture spacing in the physical floor plane.
        /// </summary>
        /// <param name="first">The reserved fixture position.</param>
        /// <param name="second">The candidate fixture position.</param>
        /// <returns>The planar distance between them.</returns>
        private static float HorizontalGap(Vector3 first, Vector3 second) =>
            Vector2.Distance(new(first.x, first.z), new(second.x, second.z));

        /// <summary>
        /// Attaches the playable insert to a measured cabinet face.
        /// </summary>
        /// <param name="box">The scanned furniture.</param>
        /// <param name="pose">The player-facing position.</param>
        /// <returns>Whether that face and its approach are reachable.</returns>
        private bool TryCabinetFront(BoxCollider box, out Pose pose)
        {
            pose = default;
            if (box.size.x < EscapeSetLayout.CabinetWidth)
            {
                return false;
            }

            foreach (float side in EscapeSetLayout.Sides)
            {
                Vector3 outward = box.transform.forward * side;
                Vector3 front = box.transform.TransformPoint(
                    box.center + (Vector3.forward * (box.size.z * Half * side))
                );
                Vector3 foot = front + (outward * EscapeSetLayout.CabinetReach);
                if (this.HasFloor(foot, out _) && !this.Blocked(foot, box))
                {
                    front.y = box.bounds.center.y;
                    if (!this.IsReserved(front, false))
                    {
                        pose = new Pose(
                            front,
                            Quaternion.LookRotation(-outward)
                        );
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Samples the measured floor to find safe staging locations.
        /// </summary>
        /// <returns>Floor points from the center to the edges.</returns>
        private IEnumerable<Vector3> FloorCandidates()
        {
            Bounds bounds = this._floor.bounds;
            List<Vector3> samples = new();
            for (
                float x = bounds.min.x;
                x < bounds.max.x;
                x += EscapeSetLayout.Sample
            )
            {
                for (
                    float z = bounds.min.z;
                    z < bounds.max.z;
                    z += EscapeSetLayout.Sample
                )
                {
                    Vector3 point = new(x, 0f, z);
                    if (this.HasFloor(point, out float floor))
                    {
                        point.y = floor;
                        samples.Add(point);
                    }
                }
            }

            return samples.OrderBy(point =>
                HorizontalGap(point, bounds.center)
            );
        }

        /// <summary>
        /// Checks an approach with room around the planned prop.
        /// </summary>
        /// <param name="point">Its proposed floor position.</param>
        /// <returns>Whether it fits on unobstructed floor.</returns>
        private bool ValidFootprint(Vector3 point) =>
            !this.Blocked(point)
            && EscapeSetLayout.Footprint.All(edge =>
                this.HasFloor(point + edge, out _)
                && !this.Blocked(point + edge)
            );

        /// <summary>
        /// Fills the tabletop closest to a reachable open edge.
        /// </summary>
        /// <param name="pose">The reserved tabletop pose.</param>
        /// <param name="support">The selected measured table.</param>
        /// <param name="accept">Full fixture clearance test.</param>
        /// <returns>Whether a table is available.</returns>
        private bool TryTable(
            out Pose pose,
            out BoxCollider support,
            Func<BoxCollider, Pose, bool> accept
        )
        {
            pose = default;
            support = null;
            foreach (BoxCollider table in this._tables)
            {
                if (
                    !this._usedTables.Contains(table)
                    && this.TryTableEdges(table, accept, out pose)
                )
                {
                    support = table;
                    this._usedTables.Add(table);
                    this._reserved.Add((pose.position, false));
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tries each edge of a table until one is accessible.
        /// </summary>
        /// <param name="table">The measured furniture collider.</param>
        /// <param name="accept">Fixture clearance check.</param>
        /// <param name="pose">The supported position on success.</param>
        /// <returns>Whether the table has a usable side.</returns>
        private bool TryTableEdges(
            BoxCollider table,
            Func<BoxCollider, Pose, bool> accept,
            out Pose pose
        )
        {
            foreach (Vector3 side in TableSides)
            {
                if (
                    this.TryTableSide(table, side, out pose)
                    && accept(table, pose)
                )
                {
                    return true;
                }
            }

            pose = default;
            return false;
        }

        /// <summary>
        /// Checks clearance just outside the supporting table.
        /// </summary>
        /// <param name="table">The furniture supporting the fixture.</param>
        /// <param name="side">The local edge facing the player.</param>
        /// <param name="pose">The supported position on success.</param>
        /// <returns>
        /// Whether the side has room for a station and player.
        /// </returns>
        private bool TryTableSide(
            BoxCollider table,
            Vector3 side,
            out Pose pose
        )
        {
            pose = default;
            Vector3 horizontal = table.size * Half;
            float radius = Vector3.Dot(
                horizontal,
                new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z))
            );
            Vector3 outward = table.transform.TransformDirection(side);
            Vector3 edge = table.transform.TransformPoint(
                table.center + (side * radius)
            );
            Vector3 approach = edge + (outward * TableApproach);
            if (
                !this.HasFloor(approach, out _) || this.Blocked(approach, table)
            )
            {
                return false;
            }

            Vector3 anchor = edge - (outward * TableStandOffset);
            anchor.y = table.bounds.max.y + ContactSlop;
            if (this.IsReserved(anchor, false))
            {
                return false;
            }

            pose = new Pose(anchor, Quaternion.LookRotation(-outward));
            return true;
        }

        /// <summary>
        /// Scores remote mechanisms by proximity to the room edge.
        /// </summary>
        /// <param name="point">A reachable position on the floor.</param>
        /// <returns>Shortest horizontal distance to a wall.</returns>
        private float WallDistance(Vector3 point)
        {
            float best = float.PositiveInfinity;
            foreach (MeshFilter filter in this._walls)
            {
                Transform wall = filter.transform;
                Bounds bounds = filter.sharedMesh.bounds;
                Vector3 local = wall.InverseTransformPoint(point);
                local.y = bounds.center.y;
                Vector3 nearest = wall.TransformPoint(
                    bounds.ClosestPoint(local)
                );
                best = Mathf.Min(best, HorizontalGap(point, nearest));
            }

            return best;
        }

        /// <summary>
        /// Searches for an accessible band across measured walls.
        /// </summary>
        /// <param name="exit">
        /// Whether the fixture is the full-width exit.
        /// </param>
        /// <returns>The reserved fixture pose.</returns>
        private Pose WallStation(bool exit)
        {
            float height = exit ? 0f : StationHeight;
            bool found =
                this.FindWall(exit, height, out Pose pose)
                || (
                    !exit && this.FindWall(false, RaisedStationHeight, out pose)
                );
            if (!found)
            {
                throw MissingSpace();
            }

            this._reserved.Add((pose.position, exit));
            return pose;
        }

        /// <summary>Finds one fixture at an allowed support height.</summary>
        /// <param name="exit">Whether full clearance is required.</param>
        /// <param name="height">Height above the measured floor.</param>
        /// <param name="pose">The valid fixture pose.</param>
        /// <param name="near">
        /// Optional working area near the wall station.
        /// </param>
        /// <returns>Whether a wall segment was available.</returns>
        private bool FindWall(
            bool exit,
            float height,
            out Pose pose,
            Vector3? near = null
        )
        {
            IEnumerable<MeshFilter> walls = this._walls;
            if (near is Vector3 station)
            {
                walls = walls.OrderBy(wall =>
                    HorizontalGap(
                        wall.transform.TransformPoint(
                            wall.sharedMesh.bounds.center
                        ),
                        station
                    )
                );
            }

            foreach (MeshFilter wall in walls)
            {
                Bounds bounds = wall.sharedMesh.bounds;
                foreach (float sample in WallSamples)
                {
                    if (
                        this.TryWall(
                            wall.transform,
                            bounds,
                            sample,
                            height,
                            exit,
                            out pose
                        )
                    )
                    {
                        return true;
                    }
                }
            }

            pose = default;
            return false;
        }

        /// <summary>
        /// Checks wall edge clearance and the actual scanned floor.
        /// </summary>
        /// <param name="wall">The measured wall plane.</param>
        /// <param name="bounds">Its local surface extent.</param>
        /// <param name="sample">The normalized offset from its middle.</param>
        /// <param name="height">The local mounting height.</param>
        /// <param name="exit">Whether the shelf height is floor level.</param>
        /// <param name="pose">The tested location if reachable.</param>
        /// <returns>Whether there is room for the fixture and player.</returns>
        private bool TryWall(
            Transform wall,
            Bounds bounds,
            float sample,
            float height,
            bool exit,
            out Pose pose
        )
        {
            pose = default;
            float width = exit ? MinDoorWidth : MinWallWidth;
            if (
                (Half - Mathf.Abs(sample)) * bounds.size.x < width * Half
                || (!exit && height + StationHeadroom > bounds.size.y)
            )
            {
                return false;
            }

            Vector3 local =
                bounds.center + (Vector3.right * sample * bounds.size.x);
            Vector3 inward = Vector3
                .ProjectOnPlane(wall.forward, Vector3.up)
                .normalized;
            Vector3 anchor = wall.TransformPoint(local);
            if (!this.WallApproach(anchor, inward, out float floor))
            {
                return false;
            }

            anchor.y = floor + height;
            anchor += inward * (exit ? DoorOffset : WallOffset);
            if (
                this.IsReserved(anchor, exit)
                || !this.FreeFixture(anchor, inward, exit)
            )
            {
                return false;
            }

            pose = new Pose(anchor, Quaternion.LookRotation(-inward));
            return true;
        }

        /// <summary>
        /// Rejects supports overlapping a real furniture volume.
        /// </summary>
        /// <param name="anchor">The candidate closed face position.</param>
        /// <param name="inward">
        /// The direction into the room from that face.
        /// </param>
        /// <param name="exit">Whether the fixture swings into the room.</param>
        /// <returns>Whether the fixture and its travel fit.</returns>
        private bool FreeFixture(Vector3 anchor, Vector3 inward, bool exit)
        {
            float width = exit ? MinDoorWidth : MinWallWidth;
            float height = exit ? DoorHeight : StationHeadroom;
            Vector3 right = Vector3.Cross(Vector3.up, inward);
            float[] depths = exit ? DoorSweep : ShelfDepths;
            foreach (float depth in depths)
            {
                foreach (float fraction in FaceSamples)
                {
                    Vector3 point =
                        anchor
                        + (inward * depth)
                        + (right * (fraction * width));
                    if (this.FixtureHitsFurniture(point, height))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Tests the sample's vertical column against furniture.
        /// </summary>
        /// <param name="point">A point on the base of the fixture.</param>
        /// <param name="height">Height reached by its visible geometry.</param>
        /// <returns>Whether a real object occupies that column.</returns>
        private bool FixtureHitsFurniture(Vector3 point, float height) =>
            this._furniture.Any(box =>
            {
                Bounds bounds = box.bounds;
                Vector3 local =
                    box.transform.InverseTransformPoint(point) - box.center;
                Vector3 radius = box.size * Half;
                return bounds.max.y > point.y + FaceClearance
                    && bounds.min.y < point.y + height
                    && Mathf.Abs(local.x) < radius.x + FaceClearance
                    && Mathf.Abs(local.z) < radius.z + FaceClearance;
            });

        /// <summary>Checks a standing area at a comfortable reach.</summary>
        /// <param name="anchor">The candidate wall location.</param>
        /// <param name="inward">The room-facing direction.</param>
        /// <param name="height">The height of the scanned floor.</param>
        /// <returns>Whether there is room for the player.</returns>
        private bool WallApproach(
            Vector3 anchor,
            Vector3 inward,
            out float height
        )
        {
            foreach (float distance in WallApproaches)
            {
                Vector3 point = anchor + (inward * distance);
                if (this.HasFloor(point, out height) && !this.Blocked(point))
                {
                    return true;
                }
            }

            height = 0f;
            return false;
        }

        /// <summary>
        /// Allows two shelves at safe heights outside the exit.
        /// </summary>
        /// <param name="anchor">The prospective support position.</param>
        /// <param name="exit">
        /// Whether the prospective fixture is the exit.
        /// </param>
        /// <returns>Whether the footprint is already occupied.</returns>
        private bool IsReserved(Vector3 anchor, bool exit) =>
            this._reserved.Any(used =>
                exit || used.Exit
                    ? HorizontalGap(used.Position, anchor) < DoorSpacing
                    : HorizontalGap(used.Position, anchor) < StationSpacing
                        && Mathf.Abs(used.Position.y - anchor.y)
                            < ShelfSeparation
            );

        /// <summary>
        /// Looks for physical floor directly below a candidate.
        /// </summary>
        /// <param name="point">The expected standing position.</param>
        /// <param name="height">Detected floor height.</param>
        /// <returns>Whether this stand is inside the measured floor.</returns>
        private bool HasFloor(Vector3 point, out float height)
        {
            point.y = this._floor.bounds.max.y + RoomProbe;
            bool found = this._floor.Raycast(
                new Ray(point, Vector3.down),
                out RaycastHit hit,
                RoomProbe + RoomProbe
            );
            height = hit.point.y;
            return found;
        }

        /// <summary>
        /// Tests the walking approach against measured furniture.
        /// </summary>
        /// <param name="point">Prospective standing position.</param>
        /// <param name="except">The supporting table, when applicable.</param>
        /// <returns>Whether furniture is in the way.</returns>
        private bool Blocked(Vector3 point, BoxCollider except = null) =>
            this._furniture.Any(box => box != except && Obstructs(box, point));
    }
}
