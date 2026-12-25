using System.Collections.Generic;
using RoomGeneration.Architecture.Furniture;
using RoomGeneration.Items;
using RoomGeneration.Objects;
using UnityEngine;

namespace RoomGeneration.Architecture.Decoration
{
    internal static class DecorationGenerator
    {
        private const float ContactTolerance = 0.001f;

        // Everything is in room coordinates. A support's pose is centered on its top face.
        internal static void Generate(
            RoomGeometry room,
            Transform parent,
            IReadOnlyList<Bounds> reserved,
            ObjectCatalog catalog,
            int seed,
            bool desktopLighting
        )
        {
            ObjectCatalog.DecorationSettings settings = catalog.Decoration;
            float wallClearance = Database.Walls.StoneDepth + settings.WallPadding;
            var random = new System.Random(seed);
            int[] remaining = new int[catalog.Definitions.Length];
            for (int i = 0; i < remaining.Length; i++)
            {
                remaining[i] = catalog.Definitions[i].Placement?.MaxCount ?? 0;
            }

            PlaneGeometry floor = room.Floors[0];
            float floorHeight = floor.Frame.position.y;
            Rect footprint = FloorFootprint(floor);
            float wallHeight = float.PositiveInfinity;
            float perimeter = 0f;
            foreach (WallGeometry wall in room.Walls)
            {
                perimeter += wall.Surface.Rect.width;
                wallHeight = Mathf.Min(wallHeight, wall.Surface.ToRoom(new Vector3(0f, wall.Surface.Rect.yMax, 0f)).y);
            }

            var occupied = new List<Bounds>();
            var fixtureReservations = new List<Bounds>();
            var supports = new List<Support>();
            foreach (FurnitureVolume furniture in room.Furniture)
            {
                occupied.Add(EnclosingBounds(furniture.Frame, furniture.Size));
            }

            var passages = new DecorationPassages(
                footprint,
                room.Spawn,
                point =>
                    InsideWalls(
                        room.Walls,
                        point,
                        Vector3.zero,
                        Quaternion.identity,
                        wallClearance + DecorationPassages.PlayerRadius
                    ),
                occupied
            );
            var exclusion = new List<Bounds>(reserved);
            float playerHeight = DecorationPassages.PlayerHeight;
            exclusion.Add(
                new Bounds(
                    room.Spawn + (Vector3.up * (playerHeight * 0.5f)),
                    new Vector3(settings.SpawnClearance, playerHeight, settings.SpawnClearance)
                )
            );
            foreach (WallGeometry wall in room.Walls)
            {
                foreach (PlaneGeometry door in wall.Doors)
                {
                    Vector3 size = new(
                        door.Rect.width + settings.DoorExtraWidth,
                        door.Rect.height,
                        settings.DoorClearanceDepth
                    );
                    Vector3 center =
                        door.ToRoom(door.Rect.center)
                        + (wall.Surface.Frame.rotation * Vector3.forward * (settings.DoorClearanceDepth * 0.5f));
                    exclusion.Add(EnclosingBounds(new Pose(center, wall.Surface.Frame.rotation), size));
                    passages.ProtectAccess(center);
                }
            }

            foreach (FurnitureVolume furniture in room.Furniture)
            {
                if (furniture.Type != FurnitureType.Table)
                {
                    continue;
                }

                Vector3 top =
                    furniture.Frame.position + (furniture.Frame.rotation * Vector3.up * (furniture.Size.y * 0.5f));
                if (ProtectTableApproach(furniture, passages, settings.TableApproachPadding))
                {
                    supports.Add(
                        new Support(
                            new Pose(top, furniture.Frame.rotation),
                            new Vector2(furniture.Size.x, furniture.Size.z)
                        )
                    );
                }
            }

            var group = new GameObject("Decoration");
            group.transform.SetParent(parent, false);

            float area = footprint.width * footprint.height;
            var structure = Draw(
                catalog,
                remaining,
                PlacementMode.Floor,
                Quota(area, settings.FloorAreaPerObject, settings.MaxPerStructureMode),
                random
            );
            int wallQuota = Quota(perimeter, settings.WallLengthPerObject, settings.MaxPerStructureMode);
            structure.AddRange(Draw(catalog, remaining, PlacementMode.AgainstWall, wallQuota, random));
            structure.AddRange(Draw(catalog, remaining, PlacementMode.OnWall, wallQuota, random));
            Place(structure);
            int surfaceQuota = Mathf.Min(supports.Count * settings.ObjectsPerSupport, settings.MaxSurfaceObjects);
            Place(Draw(catalog, remaining, PlacementMode.Surface, surfaceQuota, random));

            if (desktopLighting)
            {
                PlaceFixtures();
            }

            void Place(List<Model> batch)
            {
                batch.Sort((a, b) => b.Footprint.CompareTo(a.Footprint));
                int nextSupport = 0;
                foreach (Model model in batch)
                {
                    Vector3 size = model.Bounds.size;
                    bool onSurface = model.Mode == PlacementMode.Surface;
                    for (int attempt = 0; attempt < settings.Attempts; attempt++)
                    {
                        int support = onSurface
                            ? (nextSupport + (attempt / settings.AttemptsPerSupport)) % supports.Count
                            : 0;
                        Pose pose;
                        bool found = onSurface
                            ? TrySurfacePose(model, supports[support], settings.SurfaceMargin, random, out pose)
                            : TryPose(model, room, footprint, settings, random, out pose);
                        if (!found)
                        {
                            continue;
                        }

                        Bounds box = EnclosingBounds(pose, size);
                        if (!Fits(pose, size, box) || !KeepsPassages(box))
                        {
                            continue;
                        }

                        if (desktopLighting && model.Definition.Placement.WarmLight)
                        {
                            // Reserve the original sites during decoration to preserve the seeded layout.
                            fixtureReservations.Add(box);
                        }
                        else
                        {
                            Transform item = Spawn(model, pose, group.transform, catalog.Physics);
                            if (model.Definition.Placement.WarmLight)
                            {
                                EnvironmentLighting.AddFixture(item, model.Bounds.extents);
                            }
                        }

                        occupied.Add(box);
                        if (onSurface)
                        {
                            nextSupport = support + 1;
                        }

                        if (model.Definition.Placement.ProvidesSurface)
                        {
                            Vector3 front = pose.rotation * Vector3.forward;
                            if (
                                passages.ProtectAccess(
                                    pose.position + (front * ((size.z * 0.5f) + settings.ShelfApproachDistance))
                                )
                            )
                            {
                                supports.Add(
                                    new Support(
                                        new Pose(pose.position + (Vector3.up * (size.y * 0.5f)), pose.rotation),
                                        new Vector2(size.x, size.z)
                                    )
                                );
                            }
                        }

                        break;
                    }
                }
            }

            void PlaceFixtures()
            {
                foreach (Bounds box in fixtureReservations)
                {
                    occupied.Remove(box);
                }

                for (int i = 0; i < remaining.Length; i++)
                {
                    PlacementDefinition placement = catalog.Definitions[i].Placement;
                    remaining[i] = placement is { WarmLight: true } ? placement.MaxCount : 0;
                }

                var placed = new List<Vector2>();
                int[] fixturesPerWall = new int[room.Walls.Count];
                foreach (Model model in Draw(catalog, remaining, PlacementMode.OnWall, wallQuota, random))
                {
                    Vector3 size = model.Bounds.size;
                    var candidates = new List<(Pose Pose, Bounds Box, int Wall, float Spacing)>();
                    for (int i = 0; i < room.Walls.Count; i++)
                    {
                        PlaneGeometry wall = room.Walls[i].Surface;
                        for (int attempt = 0; attempt < settings.Attempts; attempt++)
                        {
                            if (!TryWallPose(model, wall, settings, random, out Pose pose))
                            {
                                break;
                            }

                            Bounds box = EnclosingBounds(pose, size);
                            if (!Fits(pose, size, box))
                            {
                                continue;
                            }

                            float x = wall.ToLocal(pose.position).x;
                            float edge = 2f * Mathf.Min(x - wall.Rect.xMin, wall.Rect.xMax - x);
                            float spacing = edge * edge;
                            var point = new Vector2(pose.position.x, pose.position.z);
                            foreach (Vector2 fixture in placed)
                            {
                                spacing = Mathf.Min(spacing, (point - fixture).sqrMagnitude);
                            }

                            candidates.Add((pose, box, i, spacing));
                        }
                    }

                    // Cover unlit walls first, then favor the largest gaps between fixtures and corners.
                    candidates.Sort(
                        (a, b) =>
                        {
                            int order = fixturesPerWall[a.Wall].CompareTo(fixturesPerWall[b.Wall]);
                            return order != 0 ? order : b.Spacing.CompareTo(a.Spacing);
                        }
                    );
                    foreach (var candidate in candidates)
                    {
                        if (KeepsPassages(candidate.Box))
                        {
                            Transform fixture = Spawn(model, candidate.Pose, group.transform, catalog.Physics);
                            EnvironmentLighting.AddDesktopFixture(
                                fixture,
                                size,
                                model.Definition.Id == "lantern_wall",
                                placed.Count < EnvironmentLighting.ShadowedFixtureLimit
                            );
                            occupied.Add(candidate.Box);
                            fixturesPerWall[candidate.Wall]++;
                            placed.Add(new Vector2(candidate.Pose.position.x, candidate.Pose.position.z));
                            break;
                        }
                    }
                }
            }

            bool Fits(Pose pose, Vector3 size, Bounds box) =>
                box.min.y >= floorHeight - ContactTolerance
                && box.max.y <= wallHeight + ContactTolerance
                && InsideWalls(room.Walls, pose.position, size * 0.5f, pose.rotation, wallClearance)
                && !Overlaps(box, occupied)
                && !Overlaps(box, exclusion);

            bool KeepsPassages(Bounds box) =>
                box.min.y >= floorHeight + DecorationPassages.PlayerHeight || passages.TryPlace(box);
        }

        private static bool TryPose(
            Model model,
            RoomGeometry room,
            Rect floor,
            ObjectCatalog.DecorationSettings settings,
            System.Random random,
            out Pose pose
        )
        {
            Vector3 half = model.Bounds.extents;
            if (model.Mode == PlacementMode.Floor)
            {
                Vector3 center = new(
                    Range(random, floor.xMin, floor.xMax),
                    room.Floors[0].Frame.position.y + half.y,
                    Range(random, floor.yMin, floor.yMax)
                );
                pose = new Pose(center, Quaternion.Euler(0f, Range(random, 0f, 360f), 0f));
                return true;
            }

            return TryWallPose(model, room.Walls[random.Next(room.Walls.Count)].Surface, settings, random, out pose);
        }

        private static bool TryWallPose(
            Model model,
            PlaneGeometry wall,
            ObjectCatalog.DecorationSettings settings,
            System.Random random,
            out Pose pose
        )
        {
            Vector3 half = model.Bounds.extents;
            float wallClearance = Database.Walls.StoneDepth + settings.WallPadding;
            float left = wall.Rect.xMin + half.x + wallClearance;
            float right = wall.Rect.xMax - half.x - wallClearance;
            float bottom = wall.Rect.yMin + (model.Mode == PlacementMode.OnWall ? settings.WallMountMin : 0f);
            float top = Mathf.Min(wall.Rect.yMax - (2f * half.y), wall.Rect.yMin + settings.WallMountMax);
            pose = default;
            if (left > right || bottom > top)
            {
                return false;
            }

            float y = model.Mode == PlacementMode.OnWall ? Range(random, bottom, top) : bottom;
            pose = new Pose(
                wall.ToRoom(new Vector3(Range(random, left, right), y + half.y, wallClearance + half.z)),
                wall.Frame.rotation
            );
            return true;
        }

        private static bool TrySurfacePose(
            Model model,
            Support support,
            float margin,
            System.Random random,
            out Pose pose
        )
        {
            Vector3 half = model.Bounds.extents;
            Vector2 space = (support.Size * 0.5f) - new Vector2(half.x + margin, half.z + margin);
            pose = default;
            if (space.x < 0f || space.y < 0f)
            {
                return false;
            }

            Vector3 offset = new(Range(random, -space.x, space.x), half.y, Range(random, -space.y, space.y));
            pose = new Pose(support.Top.position + (support.Top.rotation * offset), support.Top.rotation);
            return true;
        }

        private static Transform Spawn(Model model, Pose pose, Transform parent, ItemPhysicsSettings physics)
        {
            var item = new GameObject(model.Source.name);
            item.transform.SetParent(parent, false);
            item.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
            ObjectSpawner.Spawn(model.Source, model.Bounds, model.Definition, item, physics);

            return item.transform;
        }

        private static List<Model> Draw(
            ObjectCatalog catalog,
            int[] remaining,
            PlacementMode mode,
            int count,
            System.Random random
        )
        {
            var batch = new List<Model>(count);
            for (int i = 0; i < count; i++)
            {
                double total = 0;
                for (int index = 0; index < remaining.Length; index++)
                {
                    if (Eligible(index))
                    {
                        total += catalog.Definitions[index].Placement.Weight;
                    }
                }

                if (total <= 0)
                {
                    break;
                }

                double choice = random.NextDouble() * total;
                for (int index = 0; index < remaining.Length; index++)
                {
                    if (!Eligible(index))
                    {
                        continue;
                    }

                    ObjectDefinition definition = catalog.Definitions[index];
                    choice -= definition.Placement.Weight;
                    if (choice >= 0)
                    {
                        continue;
                    }

                    remaining[index]--;
                    string[] variants = definition.Models;
                    int first = variants.Length == 1 ? 0 : random.Next(variants.Length);
                    for (int model = 0; model < variants.Length; model++)
                    {
                        var (asset, bounds) = catalog.FindModel(variants[(first + model) % variants.Length]);
                        if (asset)
                        {
                            batch.Add(new Model(definition, asset, bounds, mode));
                            break;
                        }
                    }

                    break;
                }
            }

            return batch;

            bool Eligible(int index) =>
                remaining[index] > 0 && System.Array.IndexOf(catalog.Definitions[index].Placement.Modes, mode) >= 0;
        }

        private static bool ProtectTableApproach(FurnitureVolume table, DecorationPassages passages, float padding)
        {
            Vector3 half = EnclosingBounds(table.Frame, table.Size).extents;
            float distance = DecorationPassages.PlayerRadius + padding;
            var sides = new[]
            {
                new Vector3(half.x + distance, 0f, 0f),
                new Vector3(-half.x - distance, 0f, 0f),
                new Vector3(0f, 0f, half.z + distance),
                new Vector3(0f, 0f, -half.z - distance),
            };
            foreach (Vector3 side in sides)
            {
                if (passages.ProtectAccess(table.Frame.position + side))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool InsideWalls(
            List<WallGeometry> walls,
            Vector3 center,
            Vector3 half,
            Quaternion rotation,
            float clearance
        )
        {
            foreach (WallGeometry wall in walls)
            {
                Vector3 inward = wall.Surface.Frame.rotation * Vector3.forward;
                float radius =
                    (Mathf.Abs(Vector3.Dot(inward, rotation * Vector3.right)) * half.x)
                    + (Mathf.Abs(Vector3.Dot(inward, rotation * Vector3.forward)) * half.z);
                float distance = Vector3.Dot(center - wall.Surface.Frame.position, inward);
                if (distance + ContactTolerance < radius + clearance)
                {
                    return false;
                }
            }

            return true;
        }

        private static Rect FloorFootprint(PlaneGeometry floor)
        {
            var points = new List<Vector3>(floor.Boundary.Length);
            foreach (Vector2 point in floor.Boundary)
            {
                Vector3 position = floor.ToRoom(point);
                points.Add(new Vector3(position.x, position.z));
            }
            return Polygon.Bounds(points);
        }

        private static Bounds EnclosingBounds(Pose pose, Vector3 size)
        {
            Vector3 x = pose.rotation * new Vector3(size.x, 0f, 0f);
            Vector3 y = pose.rotation * new Vector3(0f, size.y, 0f);
            Vector3 z = pose.rotation * new Vector3(0f, 0f, size.z);
            return new Bounds(
                pose.position,
                new Vector3(
                    Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                    Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                    Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)
                )
            );
        }

        private static bool Overlaps(Bounds box, List<Bounds> others)
        {
            foreach (Bounds other in others)
            {
                Vector3 overlap = Vector3.Min(box.max, other.max) - Vector3.Max(box.min, other.min);
                if (overlap.x > ContactTolerance && overlap.y > ContactTolerance && overlap.z > ContactTolerance)
                {
                    return true;
                }
            }
            return false;
        }

        private static int Quota(float measure, float perObject, int limit) =>
            Mathf.Min(limit, Mathf.Max(1, Mathf.RoundToInt(measure / perObject)));

        private static float Range(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private sealed class Model
        {
            public ObjectDefinition Definition { get; }
            public GameObject Source { get; }
            public Bounds Bounds { get; }
            public PlacementMode Mode { get; }
            public float Footprint => Bounds.size.x * Bounds.size.z;

            public Model(ObjectDefinition definition, GameObject source, Bounds bounds, PlacementMode mode)
            {
                Definition = definition;
                Source = source;
                Bounds = bounds;
                Mode = mode;
            }
        }

        private readonly struct Support
        {
            public readonly Pose Top;
            public readonly Vector2 Size;

            public Support(Pose top, Vector2 size)
            {
                Top = top;
                Size = size;
            }
        }
    }
}
