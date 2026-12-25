using System;
using System.Collections.Generic;
using RoomGeneration.Architecture;
using RoomGeneration.Architecture.Decoration;
using RoomGeneration.Objects;
using UnityEngine;

namespace RoomGeneration
{
    public static class EnvironmentGenerator
    {
        public static void Generate(
            RoomGeometry room,
            IReadOnlyList<Bounds> reserved = null,
            int? decorationSeed = null,
            bool desktopLighting = false
        )
        {
            ObjectCatalog catalog = ObjectCatalog.Load();
            var environment = new GameObject("Generated Environment");
            environment.AddComponent<ArchitectureGenerator>().Generate(room, catalog);
            DecorationGenerator.Generate(
                room,
                environment.transform,
                reserved ?? Array.Empty<Bounds>(),
                catalog,
                decorationSeed ?? catalog.Decoration.Seed,
                desktopLighting
            );
        }
    }
}
