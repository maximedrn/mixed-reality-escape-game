using System.Collections.Generic;
using RoomGeneration.Architecture.Furniture;
using UnityEngine;

namespace RoomGeneration.Architecture.Decoration
{
    internal static class DecorationGenerator
    {
        private const int Attempts = 24;
        private const float WallClearance = Database.Walls.StoneDepth + 0.02f;
        private const float SurfaceMargin = 0.06f;
        private const float ContactTolerance = 0.001f;
        private const float FloorAreaPerObject = 19f;
        private const float WallLengthPerObject = 6f;
        private const int ObjectsPerSupport = 5;

        private enum Mode
        {
            Floor,
            AgainstWall,
            OnWall,
            Surface,
        }

        private static readonly (string Name, Mode Mode, int Weight, int Limit)[] _selection =
        {
            ("Stool", Mode.Floor, 4, 3),
            ("Chair_1", Mode.Floor, 3, 2),
            ("BookStand", Mode.Floor, 2, 1),
            ("Bag", Mode.Floor, 2, 2),
            ("Shelf_Arch", Mode.AgainstWall, 4, 2),
            ("Barrel", Mode.AgainstWall, 4, 3),
            ("Crate_Wooden", Mode.AgainstWall, 3, 3),
            ("Crate_Metal", Mode.AgainstWall, 1, 1),
            ("Shelf_Simple", Mode.OnWall, 4, 3),
            ("Lantern_Wall", Mode.OnWall, 4, 3),
            ("Torch_Metal", Mode.OnWall, 4, 3),
            ("BookGroup_Medium_1", Mode.Surface, 3, 3),
            ("Book_Stack_1", Mode.Surface, 3, 4),
            ("Book_5", Mode.Surface, 2, 3),
            ("SmallBottles_1", Mode.Surface, 5, 6),
            ("Potion_4", Mode.Surface, 4, 5),
            ("Candle_1", Mode.Surface, 3, 4),
            ("Scroll_2", Mode.Surface, 2, 3),
            ("mdvl_interiors_cauldron_01", Mode.Surface, 3, 1),
        };

        // Everything is in room coordinates. A support's pose is centered on its top face.
        internal static void Generate(RoomGeometry room, Transform parent, IReadOnlyList<Bounds> reserved, int seed)
        {
            var library = Resources.Load<GameObject>("Decoration");
            if (!library)
            {
                return;
            }

            var random = new System.Random(seed);
            var models = new List<Model>();
            foreach (var entry in _selection)
            {
                Transform source = library.transform.Find(entry.Name);
                if (source)
                {
                    models.Add(new Model(source, ModelBounds.Measure(source), entry.Mode, entry.Weight, entry.Limit));
                }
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
                        WallClearance + DecorationPassages.PlayerRadius
                    ),
                occupied
            );
            var exclusion = new List<Bounds>(reserved);
            exclusion.Add(new Bounds(room.Spawn + (Vector3.up * 0.9f), new Vector3(1.5f, 1.8f, 1.5f)));
            foreach (WallGeometry wall in room.Walls)
            {
                foreach (PlaneGeometry door in wall.Doors)
                {
                    Vector3 size = new(door.Rect.width + 0.8f, door.Rect.height, 1.6f);
                    Vector3 center =
                        door.ToRoom(door.Rect.center) + (wall.Surface.Frame.rotation * Vector3.forward * 0.8f);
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
                if (ProtectTableApproach(furniture, passages))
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
            var structure = Draw(models, Mode.Floor, Quota(area, FloorAreaPerObject, 8), random);
            structure.AddRange(Draw(models, Mode.AgainstWall, Quota(perimeter, WallLengthPerObject, 8), random));
            structure.AddRange(Draw(models, Mode.OnWall, Quota(perimeter, WallLengthPerObject, 8), random));
            Place(structure);
            Place(Draw(models, Mode.Surface, Mathf.Min(supports.Count * ObjectsPerSupport, 24), random));

            void Place(List<Model> batch)
            {
                batch.Sort((a, b) => b.Footprint.CompareTo(a.Footprint));
                int nextSupport = 0;
                foreach (Model model in batch)
                {
                    Vector3 size = model.Bounds.size;
                    bool onSurface = model.Mode == Mode.Surface;
                    for (int attempt = 0; attempt < Attempts; attempt++)
                    {
                        int support = onSurface ? (nextSupport + (attempt / 4)) % supports.Count : 0;
                        Pose pose;
                        bool found = onSurface
                            ? TrySurfacePose(model, supports[support], random, out pose)
                            : TryPose(model, room.Walls, footprint, floorHeight, random, out pose);
                        if (!found)
                        {
                            continue;
                        }

                        Bounds box = EnclosingBounds(pose, size);
                        if (
                            box.min.y < floorHeight - ContactTolerance
                            || box.max.y > wallHeight + ContactTolerance
                            || !InsideWalls(room.Walls, pose.position, size * 0.5f, pose.rotation, WallClearance)
                            || Overlaps(box, occupied)
                            || Overlaps(box, exclusion)
                        )
                        {
                            continue;
                        }

                        if (box.min.y < floorHeight + DecorationPassages.PlayerHeight && !passages.TryPlace(box))
                        {
                            continue;
                        }

                        Spawn(model, pose, group.transform);
                        occupied.Add(box);
                        if (onSurface)
                        {
                            nextSupport = support + 1;
                        }

                        if (model.Source.name == "Shelf_Simple")
                        {
                            Vector3 front = pose.rotation * Vector3.forward;
                            if (passages.ProtectAccess(pose.position + (front * ((size.z * 0.5f) + 0.65f))))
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
        }

        private static bool TryPose(
            Model model,
            List<WallGeometry> walls,
            Rect floor,
            float floorHeight,
            System.Random random,
            out Pose pose
        )
        {
            Vector3 half = model.Bounds.extents;
            if (model.Mode == Mode.Floor)
            {
                Vector3 center = new(
                    Range(random, floor.xMin, floor.xMax),
                    floorHeight + half.y,
                    Range(random, floor.yMin, floor.yMax)
                );
                pose = new Pose(center, Quaternion.Euler(0f, Range(random, 0f, 360f), 0f));
                return true;
            }

            PlaneGeometry wall = walls[random.Next(walls.Count)].Surface;
            float left = wall.Rect.xMin + half.x + WallClearance;
            float right = wall.Rect.xMax - half.x - WallClearance;
            float bottom = wall.Rect.yMin + (model.Mode == Mode.OnWall ? 1.12f : 0f);
            float top = Mathf.Min(wall.Rect.yMax - (2f * half.y), wall.Rect.yMin + 1.8f);
            pose = default;
            if (left > right || bottom > top)
            {
                return false;
            }

            float y = model.Mode == Mode.OnWall ? Range(random, bottom, top) : bottom;
            pose = new Pose(
                wall.ToRoom(new Vector3(Range(random, left, right), y + half.y, WallClearance + half.z)),
                wall.Frame.rotation
            );
            return true;
        }

        private static bool TrySurfacePose(Model model, Support support, System.Random random, out Pose pose)
        {
            Vector3 half = model.Bounds.extents;
            Vector2 space = (support.Size * 0.5f) - new Vector2(half.x + SurfaceMargin, half.z + SurfaceMargin);
            pose = default;
            if (space.x < 0f || space.y < 0f)
            {
                return false;
            }

            Vector3 offset = new(Range(random, -space.x, space.x), half.y, Range(random, -space.y, space.y));
            pose = new Pose(support.Top.position + (support.Top.rotation * offset), support.Top.rotation);
            return true;
        }

        private static void Spawn(Model model, Pose pose, Transform parent)
        {
            var item = new GameObject(model.Source.name);
            item.transform.SetParent(parent, false);
            item.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
            item.AddComponent<BoxCollider>().size = model.Bounds.size;

            Transform visual = Object.Instantiate(model.Source.gameObject, item.transform, false).transform;
            visual.localPosition = -model.Bounds.center;

            if (model.Source.name is "Torch_Metal" or "Lantern_Wall")
            {
                var lamp = new GameObject("Warm light");
                lamp.transform.SetParent(item.transform, false);
                lamp.transform.localPosition = new Vector3(
                    0f,
                    model.Bounds.extents.y * 0.55f,
                    model.Bounds.extents.z + 0.15f
                );
                Light light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.31f);
                light.range = 3.2f;
                light.intensity = 0.8f;
                light.shadows = LightShadows.None;
            }
        }

        private static List<Model> Draw(List<Model> models, Mode mode, int count, System.Random random)
        {
            var batch = new List<Model>(count);
            for (int i = 0; i < count; i++)
            {
                int total = 0;
                foreach (Model model in models)
                {
                    if (model.Mode == mode && model.Remaining > 0)
                    {
                        total += model.Weight;
                    }
                }

                if (total == 0)
                {
                    break;
                }

                int choice = random.Next(total);
                foreach (Model model in models)
                {
                    if (model.Mode != mode || model.Remaining == 0)
                    {
                        continue;
                    }

                    choice -= model.Weight;
                    if (choice >= 0)
                    {
                        continue;
                    }

                    model.Remaining--;
                    batch.Add(model);
                    break;
                }
            }

            return batch;
        }

        private static bool ProtectTableApproach(FurnitureVolume table, DecorationPassages passages)
        {
            Vector3 half = EnclosingBounds(table.Frame, table.Size).extents;
            const float distance = DecorationPassages.PlayerRadius + 0.35f;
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
            Mathf.Clamp(Mathf.RoundToInt(measure / perObject), 1, limit);

        private static float Range(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private sealed class Model
        {
            public readonly Transform Source;
            public readonly Bounds Bounds;
            public readonly Mode Mode;
            public readonly int Weight;
            public int Remaining;
            public float Footprint => Bounds.size.x * Bounds.size.z;

            public Model(Transform source, Bounds bounds, Mode mode, int weight, int limit)
            {
                Source = source;
                Bounds = bounds;
                Mode = mode;
                Weight = weight;
                Remaining = limit;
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
