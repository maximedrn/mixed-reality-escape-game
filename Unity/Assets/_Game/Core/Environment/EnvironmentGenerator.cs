using RoomGeneration.Architecture;
using UnityEngine;

namespace RoomGeneration
{
    public static class EnvironmentGenerator
    {
        public static void Generate(RoomGeometry room)
        {
            var environment = new GameObject("Generated Environment");
            environment.AddComponent<ArchitectureGenerator>().Generate(room);
        }
    }
}
