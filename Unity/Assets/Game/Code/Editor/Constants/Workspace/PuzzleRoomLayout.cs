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
            WorkspaceMenuPaths.Puzzles + "Laboratory";

        /// <summary>Opens the bookcase rehearsal.</summary>
        internal const string LibraryMenu =
            WorkspaceMenuPaths.Puzzles + "Library";

        /// <summary>Opens the ball maze rehearsal.</summary>
        internal const string MazeMenu = WorkspaceMenuPaths.Puzzles + "Maze";

        /// <summary>Opens the hanging chain rehearsal.</summary>
        internal const string ChainMenu =
            WorkspaceMenuPaths.Puzzles + "Chain and Hatch";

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

        /// <summary>Envelope of the practice bookcase.</summary>
        internal static readonly Vector3 Case = new(1.55f, 1.95f, .40f);

        /// <summary>Centre of the case behind the shelf front.</summary>
        internal static readonly Vector3 CaseOffset = new(0f, .98f, .27f);

        /// <summary>Measured area simulated for the laboratory desk.</summary>
        internal static readonly Vector2 LaboratorySize = new(1.55f, .80f);

        /// <summary>Heights of the playable shelves in metres.</summary>
        internal static readonly float[] ShelfHeights = { .88f, 1.28f, 1.59f };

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
