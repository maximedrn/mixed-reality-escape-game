namespace Project.Editor
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;
    using static Project.Puzzles.EscapeMechanicConstants;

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
        /// <returns>The installed puzzle mechanism.</returns>
        internal BookCabinet BuildCabinet(
            Transform root,
            BoxCollider outer,
            float[] boards
        )
        {
            float width = outer.size.x * ShelfInnerRatio;
            float spacing = width * BookSlotRatio;
            foreach (float board in boards)
            {
                AddShelfSupport(root, width, board);
            }

            AddInteriorEdges(root, width, outer.size.y);

            PuzzlePiece[] books = new PuzzlePiece[Books];
            Vector3 markedSize = BookScale;
            PuzzlePiece[] fillers = this.BuildBookRows(
                root,
                outer,
                boards,
                new Vector2(width, spacing)
            );
            Transform[] slots = new Transform[BookSlots];
            for (int i = 0; i < books.Length; i++)
            {
                float offset = Centered(i, books.Length, markedSize.x);
                books[i] = this.Book(
                    root,
                    outer,
                    Position(offset, boards[1], markedSize),
                    markedSize,
                    i
                );
            }

            for (int i = 0; i < slots.Length; i++)
            {
                float offset = Centered(i, slots.Length, spacing);
                slots[i] = Node(
                    nameof(BookCabinet),
                    root,
                    Position(offset, boards[0], BookScale)
                );
                Shape(
                    root,
                    PrimitiveType.Cube,
                    new Vector3(
                        offset,
                        boards[0] + SlotPlate.y,
                        ShelfBookDepth
                    ),
                    SlotPlate,
                    this._palette.Metal
                );
            }

            PuzzleReveal drawer = this.BookDrawerOnShelf(
                root,
                width,
                boards[0]
            );
            Vector3 keyAt =
                drawer.transform.localPosition
                + (Vector3.up * DrawerKeyRise)
                + (Vector3.back * DrawerTravel);
            PuzzlePiece key = Key(root, keyAt);
            key.IgnoreSupport(outer);
            BookCabinet cabinet = root.gameObject.AddComponent<BookCabinet>();
            cabinet.Bind(books, fillers, slots, drawer);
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

        /// <summary>
        /// Models a small key drawer inside the lowest opening.
        /// </summary>
        /// <param name="root">The frame of the bookcase.</param>
        /// <param name="width">Interior shelf width in meters.</param>
        /// <param name="board">The shelf supporting the drawer.</param>
        /// <returns>The keyed compartment.</returns>
        private PuzzleReveal BookDrawerOnShelf(
            Transform root,
            float width,
            float board
        )
        {
            Vector3 at = new(
                width * HiddenDrawerX,
                board + HiddenDrawerSize.y,
                HiddenDrawerDepth
            );
            Transform compartment = Node(nameof(PuzzleReveal), root, at);
            Shape(
                compartment,
                PrimitiveType.Cube,
                Vector3.zero,
                HiddenDrawerSize,
                this._palette.Oak,
                true
            );
            Vector3 pull =
                Vector3.back * (HiddenDrawerSize.z * UnitConstants.Half);
            Shape(
                compartment,
                PrimitiveType.Sphere,
                pull,
                Constants.SalonEscapeLayout.KnobSize,
                this._palette.Edge
            );
            PuzzleReveal drawer =
                compartment.gameObject.AddComponent<PuzzleReveal>();
            drawer.BindSlide(Vector3.back * DrawerTravel, DrawerSpeed);
            return drawer;
        }

        /// <summary>
        /// Fills the actual upper shelves and the ends of the rows.
        /// </summary>
        /// <param name="root">The frame of the bookcase.</param>
        /// <param name="outer">The scanned navigation volume.</param>
        /// <param name="boards">The actual shelf surfaces.</param>
        /// <param name="layout">Shelf width and answer slot spacing.</param>
        /// <returns>The unmarked, grabbable volumes.</returns>
        private PuzzlePiece[] BuildBookRows(
            Transform root,
            Collider outer,
            float[] boards,
            Vector2 layout
        )
        {
            List<PuzzlePiece> volumes = new();
            for (int row = 0; row < boards.Length; row++)
            {
                if (row >= BookUpperRow)
                {
                    float width =
                        row == BookUpperRow
                            ? layout.x
                            : layout.x * BookCrownWidth;
                    int count = Mathf.FloorToInt(width / BookScale.x);
                    this.FillBooks(
                        root,
                        outer,
                        volumes,
                        new Vector2(0f, boards[row]),
                        count,
                        row
                    );
                    continue;
                }

                float center =
                    row == 0
                        ? (layout.y * BookSlots) + ShelfSocketClearance
                        : BookScale.x * Books;
                float margin = (layout.x - center) * UnitConstants.Half;
                int edgeCount = Mathf.Max(
                    0,
                    Mathf.FloorToInt(margin / BookScale.x)
                );
                float edge =
                    (center + (edgeCount * BookScale.x)) * UnitConstants.Half;
                foreach (float side in Sides)
                {
                    this.FillBooks(
                        root,
                        outer,
                        volumes,
                        new Vector2(edge * side, boards[row]),
                        edgeCount,
                        row
                    );
                }
            }

            return volumes.ToArray();
        }

        /// <summary>
        /// Packs one shelf segment with adjoining book bindings.
        /// </summary>
        /// <param name="root">Coordinate frame of the shelves.</param>
        /// <param name="outer">Navigation envelope of the bookcase.</param>
        /// <param name="volumes">List of the newly authored books.</param>
        /// <param name="span">Segment center and shelf height.</param>
        /// <param name="count">Number of books along the segment.</param>
        /// <param name="row">Color offset of the row.</param>
        private void FillBooks(
            Transform root,
            Collider outer,
            List<PuzzlePiece> volumes,
            Vector2 span,
            int count,
            int row
        )
        {
            for (int i = 0; i < count; i++)
            {
                int color = (i + row) % Books;
                Vector3 size = BookScale * BookDecorSizes[color];
                size.x = BookScale.x;
                float x = span.x + Centered(i, count, size.x);
                volumes.Add(
                    this.Book(
                        root,
                        outer,
                        Position(x, span.y, size),
                        size,
                        color,
                        false
                    )
                );
            }
        }

        /// <summary>
        /// Builds a book that fits inside the original bookcase.
        /// </summary>
        /// <param name="root">The frame of the bookcase.</param>
        /// <param name="outer">The scanned navigation volume.</param>
        /// <param name="position">The shelf position.</param>
        /// <param name="size">The book dimensions.</param>
        /// <param name="index">Color and optional motif index.</param>
        /// <param name="marked">Whether this is a puzzle book.</param>
        /// <returns>The movable book.</returns>
        private PuzzlePiece Book(
            Transform root,
            Collider outer,
            Vector3 position,
            Vector3 size,
            int index,
            bool marked = true
        )
        {
            PuzzlePiece book = Piece(
                root,
                position,
                size,
                GameConfiguration.Float(SettingId.Decor_BookMass),
                out Transform art
            );
            this.BoundBook(art, size, index, marked);
            BoxCollider collider = book.GetComponent<BoxCollider>();
            collider.size -= Vector3.right * BookContactClearance;
            book.GetComponent<ObjectGrip>().Bind(collider, mounted: true);
            book.RestOnShelf();
            ItemImpactEmitter impact = book.GetComponent<ItemImpactEmitter>();
            impact.SetImpactCue(WorldCue.Book);
            impact.BindPushableRest();
            if (marked)
            {
                GameObject good = this.Outline(art, size, true);
                GameObject bad = this.Outline(art, size, false);
                book.Bind(book.Body, book.GetComponent<Collider>(), good, bad);
            }
            else
            {
                book.name = BookDecoration;
            }

            book.IgnoreSupport(outer);
            book.gameObject.AddComponent<GrabBoundary>()
                .Bind(root, LeashWidth, LeashSpeed);
            return book;
        }

        /// <summary>
        /// Fits the table book upright with its original UVs.
        /// </summary>
        /// <param name="art">The centered frame of the physical book.</param>
        /// <param name="size">The fitted shelf envelope in meters.</param>
        /// <param name="index">Index of its optional spine symbol.</param>
        /// <param name="marked">Whether to stamp the puzzle symbol.</param>
        private void BoundBook(
            Transform art,
            Vector3 size,
            int index,
            bool marked
        )
        {
            Transform book = Model(
                art,
                Constants.RoomDecorationConstants.Book,
                1f
            );

            // On the imported horizontal book, the binding is on +X.
            book.localRotation = Quaternion.LookRotation(
                Vector3.down,
                Vector3.right
            );
            Bounds bounds = RoomDecorationInstaller.LocalBounds(art);
            Vector3 stretch = new(
                size.x / bounds.size.x,
                size.y / bounds.size.y,
                size.z / bounds.size.z
            );
            Vector3 axis = Quaternion.Inverse(book.localRotation) * stretch;
            Vector3 scale = new(
                Mathf.Abs(axis.x),
                Mathf.Abs(axis.y),
                Mathf.Abs(axis.z)
            );
            book.localScale = Vector3.Scale(book.localScale, scale);
            book.localPosition -= RoomDecorationInstaller
                .LocalBounds(art)
                .center;
            BookCoverTint.Apply(book, index);

            if (marked)
            {
                Vector3 face = Vector3.back * (size.z * UnitConstants.Half);
                this._palette.Text(
                    art,
                    face + (Vector3.back * BookInkLift),
                    BookGlyph
                );
            }
        }

        /// <summary>
        /// Builds two front and rear outline loops around a volume.
        /// </summary>
        /// <param name="art">The textured book frame.</param>
        /// <param name="size">Dimensions of this book.</param>
        /// <param name="accepted">Whether to use the green outline.</param>
        /// <returns>The selectively visible outline set.</returns>
        private GameObject Outline(Transform art, Vector3 size, bool accepted)
        {
            Material material = accepted
                ? this._palette.Lit
                : this._palette.Enamel;
            Transform border = Node(nameof(BookCabinet), art, Vector3.zero);
            float halfWidth = size.x * UnitConstants.Half;
            float halfHeight = size.y * UnitConstants.Half;
            float halfDepth = (size.z * UnitConstants.Half) + OutlineLip;
            foreach (float depth in Sides)
            {
                float z = depth * halfDepth;
                foreach (float side in Sides)
                {
                    Shape(
                        border,
                        PrimitiveType.Cube,
                        new Vector3(side * halfWidth, 0f, z),
                        new Vector3(OutlineLip, size.y, OutlineLip),
                        material
                    );
                    Shape(
                        border,
                        PrimitiveType.Cube,
                        new Vector3(0f, side * halfHeight, z),
                        new Vector3(size.x, OutlineLip, OutlineLip),
                        material
                    );
                }
            }

            border.gameObject.SetActive(false);
            return border.gameObject;
        }
    }
}
