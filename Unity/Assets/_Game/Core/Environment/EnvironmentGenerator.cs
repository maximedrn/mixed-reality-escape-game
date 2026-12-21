using System;
using System.Collections.Generic;
using RoomGeneration.Architecture;
using RoomGeneration.Architecture.Decoration;
using UnityEngine;

namespace RoomGeneration
{
    public static class EnvironmentGenerator
    {
        public static void Generate(
            RoomGeometry room,
            IReadOnlyList<Bounds> reserved = null,
            int decorationSeed = Database.Decoration.Seed
        )
        {
            var environment = new GameObject("Generated Environment");
            environment.AddComponent<ArchitectureGenerator>().Generate(room);
            DecorationGenerator.Generate(
                room,
                environment.transform,
                reserved ?? Array.Empty<Bounds>(),
                decorationSeed
            );
        }
    }
}
