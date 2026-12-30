namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;
    using static Project.Puzzles.EscapeMechanicConstants;

    /// <content>The textured two-handle wooden labyrinth tray.</content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>
        /// Builds a light wood tray with reusable physical walls.
        /// </summary>
        /// <param name="root">
        /// The playing surface reserved by the room placement.
        /// </param>
        /// <returns>The installed maze mechanism.</returns>
        internal TiltMaze BuildMaze(Transform root)
        {
            Transform board = Node(nameof(TiltMaze), root, MazeCenter);
            Rigidbody tray = board.gameObject.AddComponent<Rigidbody>();
            tray.isKinematic = true;
            tray.collisionDetectionMode =
                CollisionDetectionMode.ContinuousSpeculative;
            tray.interpolation = RigidbodyInterpolation.Interpolate;
            Shape(
                board,
                PrimitiveType.Cylinder,
                Vector3.down * MazeFrameDrop,
                MazeFrame,
                this._palette.Metal
            );
            Shape(
                board,
                PrimitiveType.Cylinder,
                Vector3.down * MazeDeckDrop,
                MazeDeck,
                this._palette.Oak
            );
            Shape(
                board,
                PrimitiveType.Cylinder,
                Vector3.down * MazeBandDrop,
                MazeBand,
                this._palette.Edge
            );

            GameObject rim = Load<GameObject>(MazeBezel);
            GameObject bezel =
                UnityEditor.PrefabUtility.InstantiatePrefab(rim, board)
                as GameObject;
            bezel.GetComponentInChildren<MeshRenderer>().sharedMaterial =
                this._palette.Metal;

            // A single flat collider supports the rolling grid inside the rim.
            BoxCollider surface = board.gameObject.AddComponent<BoxCollider>();
            surface.center = Vector3.down * MazeDeckDrop;
            surface.size = MazePlaySurface;
            PuzzleControl left = this.MazeHandle(board, Vector3.left);
            PuzzleControl right = this.MazeHandle(board, Vector3.right);
            Rigidbody ball = this.MazeBall(root);
            PuzzleReveal drawer = this.Lid(
                board,
                MazeDrawerAt,
                MazeDrawer,
                Vector3.right,
                Constants.SalonEscapeLayout.LidAngle
            );
            Shape(
                board,
                PrimitiveType.Cube,
                MazeKeyRest,
                MazeDrawer,
                this._palette.Metal,
                true
            );
            Transform keyAt = Node(nameof(PuzzlePiece), board, MazeKeyAt);
            keyAt.localRotation = Quaternion.Euler(
                0f,
                Constants.SalonEscapeLayout.DialTick,
                0f
            );

            Bounds hull = RoomDecorationInstaller.LocalBounds(board);
            float bottom = board.localPosition.y + hull.min.y;
            float clearance = Mathf.Max(0f, MazeTableClearance - bottom);
            Vector3 lift = root.TransformVector(Vector3.up * clearance);
            board.position += lift;
            ball.position += lift;

            TiltMaze maze = root.gameObject.AddComponent<TiltMaze>();
            maze.BindBoard(tray, ball, left, right, drawer, keyAt);
            this.BuildMazeWalls(maze, board);
            maze.BindReward(
                Key(root, KeyStart),
                TextId.Escape_Maze,
                TextId.Escape_MazeHelp
            );
            return maze;
        }

        /// <summary>Insets a marked brass-lined pocket into the deck.</summary>
        /// <param name="board">The moving deck.</param>
        /// <param name="diameter">Inner diameter of the pocket.</param>
        /// <param name="fill">
        /// The contrasting finish of the recessed mark.
        /// </param>
        /// <returns>The movable pocket marker.</returns>
        private static Transform MazePocket(
            Transform board,
            float diameter,
            Material fill
        )
        {
            Transform pocket = Node(nameof(MazePocket), board, Vector3.zero);
            MazeWellArt.Mount(pocket, diameter, fill);
            return pocket;
        }

        /// <summary>
        /// Registers independent contacts on the two tray handles.
        /// </summary>
        /// <param name="tray">The kinematic board frame.</param>
        /// <param name="side">The left or right edge.</param>
        /// <returns>A sustained hand reservation.</returns>
        private PuzzleControl MazeHandle(Transform tray, Vector3 side)
        {
            Vector3 at = (side * MazeHand.x) + (Vector3.up * MazeHand.y);
            Transform grip = Shape(
                tray,
                PrimitiveType.Sphere,
                at,
                MazeGrip,
                this._palette.Metal
            );
            Shape(
                tray,
                PrimitiveType.Sphere,
                at - (side * MazeGripCapOffset),
                MazeGripCap,
                this._palette.Edge
            );
            PuzzleControl handle = Contact(
                tray,
                at,
                PuzzleMotion.Hold,
                Vector3.up,
                TiltGrabRange
            );
            SphereCollider shape = handle.GetComponent<SphereCollider>();
            shape.radius = MazeHandleRadius;
            handle.GetComponent<ObjectGrip>().Bind(shape);
            handle.SetGripVisual(grip.gameObject);
            return handle;
        }

        /// <summary>
        /// Makes a physical ball that only the tray can move.
        /// </summary>
        /// <param name="root">The stable reference beneath the tray.</param>
        /// <returns>The rolling body.</returns>
        private Rigidbody MazeBall(Transform root)
        {
            Transform ball = Shape(
                root,
                PrimitiveType.Sphere,
                MazeCenter + (Vector3.up * MazeBallSize),
                Vector3.one * MazeBallSize,
                this._palette.Edge,
                true
            );
            Rigidbody body = ball.gameObject.AddComponent<Rigidbody>();
            body.mass = MazeBallMass;
            body.isKinematic = true;
            body.collisionDetectionMode =
                CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            return body;
        }

        /// <summary>
        /// Prefabricates walls and pits toggled by the maze generator.
        /// </summary>
        /// <param name="maze">The run's physics controller.</param>
        /// <param name="board">The moving deck.</param>
        private void BuildMazeWalls(TiltMaze maze, Transform board)
        {
            GameObject[] east = new GameObject[MazeSide * MazeSide];
            GameObject[] north = new GameObject[east.Length];
            for (int i = 0; i < east.Length; i++)
            {
                Vector3 center = TiltMaze.Cell(i) + MazeWallAt;
                float halfCell = MazeCell * UnitConstants.Half;
                Vector3 eastEdge = center + (Vector3.right * halfCell);
                Vector3 northEdge = center + (Vector3.forward * halfCell);
                east[i] = this.MazeWall(board, eastEdge, false);
                north[i] = this.MazeWall(board, northEdge, true);
            }

            Vector3 lower = new(0f, MazeWallAt.y, -MazeHalf);
            Vector3 west = new(-MazeHalf, MazeWallAt.y, 0f);
            Shape(
                board,
                PrimitiveType.Cube,
                lower,
                new Vector3(MazeCell * MazeSide, MazeWallHeight, MazeWallWidth),
                this._palette.Metal,
                true
            );
            Shape(
                board,
                PrimitiveType.Cube,
                west,
                new Vector3(MazeWallWidth, MazeWallHeight, MazeCell * MazeSide),
                this._palette.Metal,
                true
            );

            Transform[] pits = new Transform[MazePits];
            for (int i = 0; i < pits.Length; i++)
            {
                pits[i] = MazePocket(board, TrapDiameter, this._palette.Ink);
            }

            Transform goal = MazePocket(board, GoalDiameter, this._palette.Lit);
            maze.BindLayout(east, north, pits, goal);
        }

        /// <summary>Builds one partition in the lane grid.</summary>
        /// <param name="board">The tilting frame.</param>
        /// <param name="center">The local edge center.</param>
        /// <param name="north">Whether the wall spans the X direction.</param>
        /// <returns>The partition activated by the maze generator.</returns>
        private GameObject MazeWall(Transform board, Vector3 center, bool north)
        {
            Vector3 size = north
                ? new Vector3(MazeCell, MazeWallHeight, MazeWallWidth)
                : new Vector3(MazeWallWidth, MazeWallHeight, MazeCell);
            return Shape(
                board,
                PrimitiveType.Cube,
                center,
                size,
                this._palette.Oak,
                true
            ).gameObject;
        }
    }
}
