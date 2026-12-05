using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    public sealed class ProceduralGenerator
    {
        public GeneratedMeshData[] Generate(RoomData room, int seed = Database.Generation.Seed,
            CeilingType ceilingType = Database.Ceiling.Type, float ceilingStoneSize = Database.Ceiling.StoneSize)
        {
            if (!Enum.IsDefined(typeof(CeilingType), ceilingType))
                throw new ArgumentOutOfRangeException(nameof(ceilingType));

            var layout = new RoomLayout(room);
            var vault = new Vault(layout, ceilingType);
            var meshes = new List<GeneratedMeshData>();
            var shell = new MeshBuilder();
            for (int z = 0; z < vault.Divisions; z++)
            for (int x = 0; x < vault.Divisions; x++)
            {
                vault.Cell(x, z, out Vault.VaultTriangle first, out Vault.VaultTriangle second);
                AddTriangle(first);
                AddTriangle(second);
            }
            shell.AddTo(meshes, "Ceiling", "Structure", MeshCollision.Surface);

            var walls = new WallSurface[layout.Walls.Length];
            for (int i = 0; i < walls.Length; i++)
                walls[i] = new WallSurface(layout, vault, i, meshes);
            Floor.Build(layout, seed, meshes);
            Architecture.Build(layout, vault, walls, meshes);
            if (Database.Generation.WallMasonry) Masonry.Walls(layout, walls, seed, meshes);
            if (Database.Generation.CeilingMasonry) Masonry.Ceiling(layout, vault, seed, ceilingStoneSize, meshes);

            return meshes.ToArray();

            void AddTriangle(Vault.VaultTriangle triangle)
            {
                Vector3 a = layout.Point(triangle.A.x, triangle.A.z, triangle.A.y);
                Vector3 b = layout.Point(triangle.B.x, triangle.B.z, triangle.B.y);
                Vector3 c = layout.Point(triangle.C.x, triangle.C.z, triangle.C.y);
                Color color = Database.Materials.Mortar;
                if (vault.Reverse) shell.Triangle(a, c, b, color);
                else shell.Triangle(a, b, c, color);
            }
        }
    }
}
