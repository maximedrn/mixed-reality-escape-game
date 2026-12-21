using UnityEngine;

namespace RoomGeneration
{
    internal static class Database
    {
        public static class Walls
        {
            public const int Seed = 1729;
            public const float StoneWidth = 0.84f;
            public const float StoneHeight = 0.5f;
            public const float SiteJitter = 0.30f;
            public const float StoneDepth = 0.085f;
            public const float Joint = 0.04f;
            public const float Bevel = 0.03f;
            public static readonly Color StoneColor = new(0.235f, 0.23f, 0.225f);
            public const float StoneColorVariation = 0.12f;
        }

        public static class Floor
        {
            public const float TileWidth = 1.15f;
            public const float TileDepth = 0.55f;
            public const float Joint = 0.022f;
            public const float Relief = 0.022f;
        }

        public static class Vault
        {
            public const int Segments = 16; // Use an even number.
            public const float Sharpness = 1.5f;
            public const float RisePerMeter = 0.8f;
            public const float MaximumRise = 6.2f;
            public const float RibWidth = 0.32f;
            public const float RibDepth = 0.28f;
        }

        public static class Decoration
        {
            public const int Seed = 4813;
        }

        public static class Colors
        {
            public static readonly Color Mortar = new(0.012f, 0.007f, 0.0045f);
            public static readonly Color Floor = new(0.18f, 0.13f, 0.078f);
            public static readonly Color Vault = new(0.099f, 0.089f, 0.11f);
            public static readonly Color Ribs = new(0.056f, 0.032f, 0.02f);
            public static readonly Color Door = new(0.155f, 0.059f, 0.021f);
        }
    }
}
