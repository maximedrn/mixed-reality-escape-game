using UnityEngine;

namespace RoomGeneration
{
    public enum CeilingType { GothicVault, BarrelVault, Flat }

    public static class Database
    {
        public static class Generation
        {
            public const int Seed = 1729;
            public const int WallStream = 101;
            public const int CeilingStream = 211;
            public const int FloorStream = 307;
            public const bool WallMasonry = true;
            public const bool CeilingMasonry = true;
            public const float MaximumSpan = 40f;
            public const int MaximumOpenings = 128;
        }

        public static class Walls
        {
            public const float Thickness = 0.24f;
            public const float StoneWidth = 0.84f;
            public const float StoneHeight = 0.66f;
            public const float Joint = 0.035f;
            public const float Relief = 0.065f;
            public const float ReliefVariation = 0.021f;
            public const float Bevel = 0.049f;
            public const float MiterReach = 0.38f;
        }

        public static class Ceiling
        {
            public const CeilingType Type = CeilingType.GothicVault;
            public const float MaximumHeight = 6f;
            public const float Sharpness = 0.5f;
            public const int Subdivisions = 24;
            public const float StoneSize = 0.62f;
            public const float JointFraction = 0.085f;
            public const float Relief = 0.025f;
            public const float ReliefFraction = 0.11f;
            public const float MinimumReliefFraction = 0.7f;
            public const float BevelFraction = 0.06f;
            public const float MinimumColor = 0.86f;
            public const float MaximumColor = 1.15f;
            public const bool Ribs = true;

            public static float ArchHeight(float distanceFromCenter)
            {
                float d = 2f * Sharpness;
                return Mathf.Sqrt(Mathf.Max(0f, (1f - distanceFromCenter) *
                    (1f + distanceFromCenter + 2f * d) / (1f + 2f * d)));
            }
        }

        public static class Architecture
        {
            public const bool Frames = true;
            public const bool Entablature = true;
            public const float EntablatureHeight = 0.28f;
            public const float EntablatureDepth = 0.19f;
            public const float EntablatureDepthLimit = 0.25f;
            // Each pair gives height and depth as fractions of the profile size.
            internal static readonly Vector2[] EntablatureProfile =
            {
                new(0f, 0.52f), new(0.10f, 0.52f), new(0.17f, 0.71f), new(0.28f, 0.71f),
                new(0.35f, 0.55f), new(0.66f, 0.55f), new(0.76f, 0.81f), new(0.83f, 1f), new(1f, 1f)
            };
            public const float RibWidth = 0.24f;
            public const float RibDepth = 0.20f;
            public const int RibSubdivisions = 32;
            public const float BarrelSpacing = 2.4f;
            public const float FrameWidth = 0.105f;
            public const float FrameDepth = 0.052f;
            public const float DoorThickness = 0.045f;
            public const float DoorRecess = 0.08f;
            public const float DoorClearance = 0.006f;
            public const float DoorPlankWidth = 0.18f;
            public const float DoorJoint = 0.004f;
        }

        public static class Floor
        {
            public const float Thickness = 0.2f;
            public const bool Tiles = true;
            public const float TileSize = 1.15f;
            public const float Joint = 0.022f;
            public const float JointBed = -0.003f;
            public const bool Sigil = true;
            public const float SigilRadiusFraction = 0.25f;
            public const float InnerRingFraction = 0.82f;
            public const float GrooveWidth = 0.038f;
            public const float GrooveDepth = 0.016f;
            public const float GrooveBevel = 0.009f;
            public const float GrooveBevelWidthLimit = 0.75f;
            public const float GrooveTint = 0.74f;
            public const int CircleSegments = 72;
            public const int RadialSegments = 12;
        }

        public static class Masonry
        {
            public const float SiteJitter = 0.30f;
            public const int Neighborhood = 3;
            public const float BevelReliefFraction = 0.52f;
            public const float MinimumCellFraction = 0.02f;
            public const float InitialHalfSize = 1.2f;
            public const int Guard = 1;
            public const float BevelWidthLimit = 0.8f;
            public const float BevelColor = 1.48f;
            public const int MaximumSites = 40000;
        }

        public static class Geometry
        {
            public const float Epsilon = 0.00001f;
            public const float RoomTolerance = 0.001f;
            public const float InputTolerance = 0.0001f;
            public const int MaximumVerticesPerMesh = 1500000;
        }

        public static class Preview
        {
            public const float SpawnLift = 0.08f;
            public const float WallLightHeight = 0.72f;
            public const float WallLightOffset = 0.30f;
            public const float WallLightInset = 0.40f;
            public const float WallLightRange = 4.5f;
            public const float WallLightIntensity = 1.55f;
            public const float DaylightIntensity = 0.075f;
            public static readonly Color WallLightColor = new(1f, 0.73f, 0.48f);
            public static readonly Color DaylightColor = new(0.61f, 0.69f, 1f);
        }

        public static class Materials
        {
            public const string ShaderResource = "ProceduralVertexColor";
            public const string StoneFinish = "Procedural stone";
            public const string MouldingFinish = "Moulded stone";
            public const string FrameFinish = "Opening trim";
            public static readonly Color Mortar = new(0.012f, 0.007f, 0.0045f);
            public static readonly Color StoneShadow = new(0.15f, 0.095f, 0.058f);
            public static readonly Color StoneWarm = new(0.245f, 0.16f, 0.092f);
            public static readonly Color VaultStone = new(0.099f, 0.089f, 0.11f);
            public static readonly Color FloorShadow = new(0.14f, 0.095f, 0.064f);
            public static readonly Color Floor = new(0.23f, 0.158f, 0.092f);
            public static readonly Color FloorJoint = new(0.014f, 0.009f, 0.006f);
            public static readonly Color Sigil = new(0.021f, 0.011f, 0.006f);
            public static readonly Color Rib = new(0.056f, 0.032f, 0.02f);
            public static readonly Color Frame = new(0.115f, 0.064f, 0.032f);
            public static readonly Color DoorWood = new(0.155f, 0.059f, 0.021f);
            public const float DoorPlankVariation = 0.08f;
            public const float DoorJointTint = 0.58f;
        }
    }
}
