namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Dimensions of the small desktop puzzle rehearsal room.
    /// </summary>
    internal static class PuzzleRoomLayout
    {
        /// <summary>Opens the laboratory rehearsal.</summary>
        internal const string LaboratoryMenu =
            WorkspaceMenuPaths.Puzzles + LaboratoryName;

        /// <summary>Opens the bookcase rehearsal.</summary>
        internal const string LibraryMenu =
            WorkspaceMenuPaths.Puzzles + LibraryName;

        /// <summary>Opens the ball maze rehearsal.</summary>
        internal const string MazeMenu = WorkspaceMenuPaths.Puzzles + MazeName;

        /// <summary>Opens the hanging chain rehearsal.</summary>
        internal const string ChainMenu =
            WorkspaceMenuPaths.Puzzles + ChainName;

        /// <summary>Application suffix for the potion workshop.</summary>
        internal const string LaboratoryName = "Laboratory";

        /// <summary>Application suffix for the bookcase workshop.</summary>
        internal const string LibraryName = "Library";

        /// <summary>Application suffix for the maze workshop.</summary>
        internal const string MazeName = "Maze";

        /// <summary>Application suffix for the counterweight workshop.</summary>
        internal const string ChainName = "Chain and Hatch";

        /// <summary>Asset path of one generated test room.</summary>
        internal const string SceneFormat = "{0}/{1}.unity";

        /// <summary>Scale of Unity’s plane primitive on the floor.</summary>
        internal const float FloorScale = .55f;

        /// <summary>Height of the maze support in metres.</summary>
        internal const float TableHeight = .85f;

        /// <summary>Intensity of the overhead practice light.</summary>
        internal const float LightIntensity = 1.65f;

        /// <summary>Radius of the overhead practice light in metres.</summary>
        internal const float LightRange = 14f;

        /// <summary>Warm fill used only in the Quest puzzle workshops.</summary>
        internal const float QuestLampIntensity = 3.2f;

        /// <summary>Distance reached by the warm fill, in metres.</summary>
        internal const float QuestLampRange = 4f;

        /// <summary>Spot cone wide enough for a table or bookcase.</summary>
        internal const float QuestLampAngle = 100f;

        /// <summary>Warm fixture fill, independent of candle flicker.</summary>
        internal static readonly Color QuestLampColor = new(1f, .74f, .48f);

        /// <summary>Fill position above and in front of the fixture.</summary>
        internal static readonly Vector3 QuestLampPosition = new(
            -.46f,
            2.10f,
            -.34f
        );

        /// <summary>Starting view position in metres.</summary>
        internal static readonly Vector3 View = new(0f, 1.65f, -2.05f);

        /// <summary>What the player initially faces.</summary>
        internal static readonly Vector3 Focus = new(0f, 1.05f, .4f);

        /// <summary>Position of the test light in metres.</summary>
        internal static readonly Vector3 PointLight = new(-1f, 2.6f, -1.3f);

        /// <summary>Outer size of a plain room wall.</summary>
        internal static readonly Vector3 Wall = new(5.5f, 2.8f, .14f);

        /// <summary>Dimensions of the small maze table.</summary>
        internal static readonly Vector3 Table = new(1.42f, .12f, .72f);

        /// <summary>Envelope of the fitted bookcase shown in practice.</summary>
        internal static readonly Vector3 Case = new(1.10f, 1.90f, .52f);

        /// <summary>Measured area simulated for the laboratory desk.</summary>
        internal static readonly Vector2 LaboratorySize = new(1.55f, .80f);

        /// <summary>Temporary rows used to sample book visuals for the gallery.</summary>
        internal static readonly float[] SampleBookRows =
        {
            .88f,
            1.28f,
            1.59f,
        };

        /// <summary>
        /// Weight positions followed by key-release positions.
        /// </summary>
        internal static readonly Vector3[] ChainStops =
        {
            new(-1.4f, .05f, .55f),
            new(1.45f, .05f, .50f),
            new(-1.45f, 0f, -.55f),
            new(1.35f, 0f, -.60f),
        };
    }
}
