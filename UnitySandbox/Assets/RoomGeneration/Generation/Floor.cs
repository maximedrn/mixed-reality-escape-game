using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal static class Floor
    {
        public static void Build(RoomLayout room, int seed, List<GeneratedMeshData> output)
        {
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(room.AxisX, Vector3.up));
            float halfX = room.Width * 0.5f;
            float halfZ = room.Length * 0.5f;
            Vector3 center = room.Point(halfX, 0, halfZ);
            int firstMesh = output.Count;
            float bed = Database.Floor.Tiles ? Database.Floor.JointBed : 0f;
            var engraving = new FloorEngraving(Mathf.Min(room.Width, room.Length));
            var baseMesh = new MeshBuilder();
            Color slabColor = Database.Floor.Tiles ? Database.Materials.FloorJoint : Database.Materials.Floor;
            baseMesh.Box(Vector3.up * (bed - Database.Floor.Thickness * 0.5f),
                new Vector3(room.Width, Database.Floor.Thickness, room.Length), slabColor, includeTop: !engraving.HasGrooves);
            if (engraving.HasGrooves)
            {
                // Cut the bed along the same trace so it cannot hide the grooves in the thin tiles.
                engraving.Emit(baseMesh, Rect.MinMaxRect(-halfX, -halfZ, halfX, halfZ), bed, slabColor);
            }
            baseMesh.AddTo(output, "Floor", "Slab", MeshCollision.FloorBox);
            output[^1].BoxSize = new Vector3(room.Width, Database.Floor.Thickness, room.Length);

            if (Database.Floor.Tiles)
            {
                var random = new System.Random(unchecked(seed + Database.Generation.FloorStream));
                int columns = Mathf.Max(1, Mathf.CeilToInt(room.Width / Database.Floor.TileSize));
                int rows = Mathf.Max(1, Mathf.CeilToInt(room.Length / Database.Floor.TileSize));
                float sx = room.Width / columns;
                float sz = room.Length / rows;
                float width = sx - Mathf.Min(Database.Floor.Joint, sx * 0.5f);
                float length = sz - Mathf.Min(Database.Floor.Joint, sz * 0.5f);
                var tiles = new MeshBuilder();
                for (int z = 0; z < rows; z++)
                for (int x = 0; x < columns; x++)
                {
                    Vector3 tileCenter = new((x + 0.5f) * sx - halfX, bed * 0.5f, (z + 0.5f) * sz - halfZ);
                    Color color = Color.Lerp(Database.Materials.FloorShadow, Database.Materials.Floor, (float)random.NextDouble());
                    var bounds = Rect.MinMaxRect(tileCenter.x - width * 0.5f, tileCenter.z - length * 0.5f,
                        tileCenter.x + width * 0.5f, tileCenter.z + length * 0.5f);
                    if (engraving.Intersects(bounds)) engraving.Emit(tiles, bounds, 0f, color, thickness: -bed);
                    else tiles.Box(tileCenter, new Vector3(width, -bed, length), color);
                }
                tiles.AddTo(output, "Floor", "Tiles");
            }

            for (int i = firstMesh; i < output.Count; i++)
            {
                output[i].Position = center;
                output[i].Rotation = rotation;
            }
        }
    }
}
