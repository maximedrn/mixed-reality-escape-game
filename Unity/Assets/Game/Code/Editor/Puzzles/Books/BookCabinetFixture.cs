namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <content>
    /// The fitted bookcase with its original shell and shelves.
    /// </content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>
        /// Places the puzzle on the existing bookcase shelves.
        /// </summary>
        /// <param name="root">The frame at the front of the bookcase.</param>
        /// <param name="outer">
        /// The navigation collider on the fitted mesh.
        /// </param>
        /// <param name="boards">The actual height of each shelf.</param>
        /// <param name="geometryFolder">Folder for an unsaved preview.</param>
        /// <returns>The installed puzzle mechanism.</returns>
        internal BookCabinet BuildCabinet(
            Transform root,
            BoxCollider outer,
            float[] boards,
            string geometryFolder = null
        )
        {
            bool hasShell = outer.TryGetComponent<MeshFilter>(out _);
            if (hasShell)
            {
                FittedCabinetFinish.Apply(outer, geometryFolder);
                RoomFurnitureContacts.Apply(outer);
                Physics.SyncTransforms();
            }

            float width = outer.size.x * ShelfInnerRatio;
            foreach (float board in boards)
            {
                AddShelfSupport(root, width, board);
            }

            AddInteriorEdges(root, width, outer.size.y);
            int candleShelf = hasShell
                ? BookcaseCandles.Install(root, width, boards)
                : BookcaseCandles.NoShelf;
            if (hasShell)
            {
                CabinetFolioArt.Install(root, outer, boards[1], this._palette);
            }

            BookCabinet cabinet = root.gameObject.AddComponent<BookCabinet>();
            this.BindBookRows(root, outer, boards, width, candleShelf, cabinet);
            Vector3 keyAt = new(
                -width * HiddenDrawerX,
                boards[0] + DrawerKeyRise,
                ShelfBookDepth - BookScale.z
            );
            PuzzlePiece key = Key(root, keyAt);
            key.IgnoreSupport(outer);
            cabinet.BindReward(
                key,
                TextId.Escape_Cabinet,
                TextId.Escape_CabinetHelp
            );
            return cabinet;
        }

        /// <summary>
        /// Adds collision to the existing painted shelf surface.
        /// </summary>
        /// <param name="root">The frame at the front of the bookcase.</param>
        /// <param name="width">Interior shelf width in meters.</param>
        /// <param name="top">Measured top of the original board.</param>
        private static void AddShelfSupport(
            Transform root,
            float width,
            float top
        )
        {
            Vector3 at = new(
                0f,
                top - (ShelfPhysicsDepth * UnitConstants.Half),
                ShelfBookDepth
            );
            Transform deck = Node(nameof(BoxCollider), root, at);
            deck.gameObject.AddComponent<BoxCollider>().size = new Vector3(
                width,
                ShelfPhysicsDepth,
                ShelfPhysicsLength
            );
        }

        /// <summary>Keeps books inside the original shell.</summary>
        /// <param name="root">The frame at the front of the bookcase.</param>
        /// <param name="width">Interior width.</param>
        /// <param name="height">Height of the fitted bookcase.</param>
        private static void AddInteriorEdges(
            Transform root,
            float width,
            float height
        )
        {
            foreach (float side in Sides)
            {
                Transform edge = Node(
                    nameof(BoxCollider),
                    root,
                    new Vector3(
                        side * width * UnitConstants.Half,
                        0f,
                        ShelfBookDepth
                    )
                );
                edge.gameObject.AddComponent<BoxCollider>().size = new Vector3(
                    ShelfPhysicsDepth,
                    height,
                    ShelfPhysicsLength
                );
            }

            float depth =
                ShelfBookDepth + (ShelfPhysicsLength * UnitConstants.Half);
            Transform back = Node(
                nameof(BoxCollider),
                root,
                Vector3.forward * depth
            );
            back.gameObject.AddComponent<BoxCollider>().size = new Vector3(
                width,
                height,
                ShelfPhysicsDepth
            );
        }

        /// <summary>Returns a position evenly spaced within one row.</summary>
        /// <param name="index">Column index.</param>
        /// <param name="count">Number of positions in the row.</param>
        /// <param name="spacing">Distance between adjacent positions.</param>
        /// <returns>Offset from the center of the shelf.</returns>
        private static float Centered(int index, int count, float spacing) =>
            (index - ((count - 1) * UnitConstants.Half)) * spacing;

        /// <summary>Places the binding behind the bookcase's facade.</summary>
        /// <param name="x">Offset across the shelf.</param>
        /// <param name="top">Top of the supporting board.</param>
        /// <param name="size">Dimensions of the volume.</param>
        /// <returns>The center of the supported book.</returns>
        private static Vector3 Position(float x, float top, Vector3 size) =>
            new(
                x,
                top + (size.y * UnitConstants.Half) + BookRestGap,
                ShelfBookDepth
            );
    }
}
