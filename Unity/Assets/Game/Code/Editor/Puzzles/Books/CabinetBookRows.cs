namespace Project.Editor
{
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Constants;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.BookcaseDisplayLayout;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;
    using static Project.Puzzles.EscapeMechanicConstants;

    /// <content>Fits the movable books and reversible shelf openings.</content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>Finds a size that fits every answer slot.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="outer">The fitted furniture envelope.</param>
        /// <param name="boards">The measured shelf positions.</param>
        /// <param name="width">The available internal width.</param>
        /// <param name="candleShelf">The shelf containing the candle.</param>
        /// <param name="size">The book envelope.</param>
        /// <returns>The common height of the playing volumes.</returns>
        private static float SharedCabinetBookHeight(
            Transform frame,
            BoxCollider outer,
            float[] boards,
            float width,
            int candleShelf,
            Vector3 size
        )
        {
            int crown = boards.Length - 1;
            float top = outer.bounds.max.y - frame.position.y;
            float height = MaxBookHeight;
            float step = size.x;
            for (int i = 0; i < Books; i++)
            {
                float x = Centered(i, Books, step);
                height = Mathf.Min(
                    height,
                    BookcaseShelves.BookHeight(
                        outer,
                        frame,
                        x,
                        boards[crown],
                        top
                    )
                );
            }

            for (int row = 0; row < crown; row++)
            {
                Vector2 span = ShelfSpan(width, row == candleShelf);
                int samples = Mathf.FloorToInt(span.y / step);
                for (int i = 0; i < AnswerColumns; i++)
                {
                    float x =
                        span.x
                        + Centered(OpenColumn(i, samples), samples, step);
                    height = Mathf.Min(
                        height,
                        BookcaseShelves.BookHeight(
                            outer,
                            frame,
                            x,
                            boards[row] + SlotPlate.y,
                            boards[row + 1]
                        )
                    );
                }
            }

            return height;
        }

        /// <summary>Places candidate openings among the shelf books.</summary>
        /// <param name="index">The opening number.</param>
        /// <param name="count">The number of packed book columns.</param>
        /// <returns>The column assigned to this opening.</returns>
        private static int OpenColumn(int index, int count) =>
            (((index * UnitConstants.DiameterFactor) + 1) * count)
            / (AnswerColumns * UnitConstants.DiameterFactor);

        /// <summary>Reserves space on one side of the candle.</summary>
        /// <param name="width">The available internal width.</param>
        /// <param name="candle">Whether this row holds the candle.</param>
        /// <returns>The span center and width.</returns>
        private static Vector2 ShelfSpan(float width, bool candle)
        {
            float available = candle ? BookcaseCandles.BookWidth(width) : width;
            return new Vector2(
                (width - available) * UnitConstants.Half,
                available
            );
        }

        /// <summary>Counts the full-height books that fit under the arch.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="outer">The fitted furniture envelope.</param>
        /// <param name="heights">The top board and arch heights.</param>
        /// <param name="width">The usable width under the arch.</param>
        /// <param name="size">The shared book envelope.</param>
        /// <returns>The number of standing books to pack in the center.</returns>
        private static int UprightColumns(
            Transform frame,
            BoxCollider outer,
            Vector2 heights,
            float width,
            Vector3 size
        )
        {
            int count = Mathf.FloorToInt(width / size.x);
            for (; count > Books; count--)
            {
                float edge = Centered(count - 1, count, size.x);
                float left = BookcaseShelves.BookHeight(
                    outer,
                    frame,
                    -edge,
                    heights.x,
                    heights.y
                );
                float right = BookcaseShelves.BookHeight(
                    outer,
                    frame,
                    edge,
                    heights.x,
                    heights.y
                );
                if (Mathf.Min(left, right) >= size.y)
                {
                    return count;
                }
            }

            return Books;
        }

        /// <summary>Fills the cabinet and registers the movable parts.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="outer">The fitted furniture envelope.</param>
        /// <param name="boards">The measured shelf positions.</param>
        /// <param name="width">The available internal width.</param>
        /// <param name="candleShelf">The shelf containing the candle.</param>
        /// <param name="cabinet">The owner of placement and clues.</param>
        private void BindBookRows(
            Transform frame,
            BoxCollider outer,
            float[] boards,
            float width,
            int candleShelf,
            BookCabinet cabinet
        )
        {
            PuzzlePiece[] books = new PuzzlePiece[Books];
            List<PuzzlePiece> decor = new();
            List<BookPlacementSlot> openings = new();
            int crown = boards.Length - 1;
            float crownWidth = width * BookCrownWidth;
            Vector3 size = BookScale;
            size.x = Mathf.Min(size.x, crownWidth / Books);
            size.y = SharedCabinetBookHeight(
                frame,
                outer,
                boards,
                width,
                candleShelf,
                size
            );
            Vector2 crownHeights = new(
                boards[crown],
                outer.bounds.max.y - frame.position.y
            );
            int topCount = UprightColumns(
                frame,
                outer,
                crownHeights,
                crownWidth,
                size
            );
            int first = (topCount - Books) / UnitConstants.DiameterFactor;
            for (int i = 0; i < topCount; i++)
            {
                float x = Centered(i, topCount, size.x);
                int color = i - first;
                if (color >= 0 && color < Books)
                {
                    books[color] = this.Book(
                        frame,
                        outer,
                        Position(x, boards[crown], size),
                        size,
                        color,
                        true
                    );
                }
                else
                {
                    this.AddDecorBook(
                        frame,
                        outer,
                        decor,
                        new Vector2(x, boards[crown]),
                        size
                    );
                }
            }

            this.FillCrownEdges(
                frame,
                outer,
                crownHeights,
                width,
                topCount,
                size,
                decor
            );

            // Preserve a predictable reading order for the selected openings.
            for (int row = crown - 1; row >= 0; row--)
            {
                this.BuildAnswerRow(
                    frame,
                    outer,
                    boards[row],
                    ShelfSpan(width, row == candleShelf),
                    size,
                    cabinet,
                    (decor, openings)
                );
            }

            Color[] pigments = BookBindings
                .Take(Books)
                .Select(binding => binding.Tint)
                .ToArray();
            cabinet.Bind(
                books,
                decor.ToArray(),
                openings.ToArray(),
                pigments,
                AlchemyFailureArt.CreateBookMagic(frame)
            );
        }

        /// <summary>Packs upright books under the lower sides of the arch.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="outer">The fitted furniture envelope.</param>
        /// <param name="heights">The top board and arch heights.</param>
        /// <param name="width">The available shelf width.</param>
        /// <param name="upright">The number of standing books in the center.</param>
        /// <param name="size">The shared book envelope.</param>
        /// <param name="decor">The decorative inventory to fill.</param>
        private void FillCrownEdges(
            Transform frame,
            BoxCollider outer,
            Vector2 heights,
            float width,
            int upright,
            Vector3 size,
            List<PuzzlePiece> decor
        )
        {
            float centerWidth = upright * size.x;
            float sideWidth = (width - centerWidth) * UnitConstants.Half;
            int count = Mathf.FloorToInt(sideWidth / size.x);
            foreach (float side in Sides)
            {
                for (int i = 0; i < count; i++)
                {
                    float x =
                        side
                        * (
                            (centerWidth * UnitConstants.Half)
                            + ((i + UnitConstants.Half) * size.x)
                        );
                    Vector3 fitted = size;
                    fitted.y = Mathf.Min(
                        size.y,
                        BookcaseShelves.BookHeight(
                            outer,
                            frame,
                            x,
                            heights.x,
                            heights.y
                        )
                    );
                    this.AddDecorBook(
                        frame,
                        outer,
                        decor,
                        new Vector2(x, heights.x),
                        fitted
                    );
                }
            }
        }

        /// <summary>Packs decorative books between possible openings.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="outer">The fitted furniture envelope.</param>
        /// <param name="board">The base of the shelf.</param>
        /// <param name="span">The center and width of the row.</param>
        /// <param name="size">The book envelope.</param>
        /// <param name="cabinet">The owner of placement and clues.</param>
        /// <param name="contents">The shelf decorations and openings.</param>
        private void BuildAnswerRow(
            Transform frame,
            BoxCollider outer,
            float board,
            Vector2 span,
            Vector3 size,
            BookCabinet cabinet,
            (List<PuzzlePiece> Decor, List<BookPlacementSlot> Openings) contents
        )
        {
            int count = Mathf.FloorToInt(span.y / size.x);
            int next = 0;
            for (int i = 0; i < count; i++)
            {
                float x = span.x + Centered(i, count, size.x);
                if (next < AnswerColumns && i == OpenColumn(next, count))
                {
                    contents.Openings.Add(
                        this.Opening(
                            frame,
                            new Vector2(x, board),
                            size,
                            cabinet
                        )
                    );
                    next++;
                }
                else
                {
                    this.AddDecorBook(
                        frame,
                        outer,
                        contents.Decor,
                        new Vector2(x, board),
                        size
                    );
                }
            }
        }

        /// <summary>Authors a slot and its alternate decorative cover.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="location">The horizontal offset and shelf height.</param>
        /// <param name="size">The book envelope.</param>
        /// <param name="cabinet">The owner of placement and clues.</param>
        /// <returns>The placement surface at this column.</returns>
        private BookPlacementSlot Opening(
            Transform frame,
            Vector2 location,
            Vector3 size,
            BookCabinet cabinet
        )
        {
            Transform socket = Node(
                nameof(BookCabinet),
                frame,
                Position(location.x, location.y + SlotPlate.y, size)
            );
            Transform cover = Node(
                BookDecoration,
                frame,
                Position(location.x, location.y, size)
            );
            BoundBook(cover, size, CabinetDecorTint);
            cover.gameObject.AddComponent<BoxCollider>().size = size;

            Transform plate = Shape(
                frame,
                PrimitiveType.Cube,
                new Vector3(
                    location.x,
                    location.y + (SlotPlate.y * UnitConstants.Half),
                    ShelfBookDepth
                ),
                new Vector3(size.x, SlotPlate.y, size.z),
                this._palette.Metal,
                solid: true
            );
            BoxCollider target = plate.gameObject.AddComponent<BoxCollider>();
            float height = SlotTargetHeight / SlotPlate.y;
            target.isTrigger = true;
            target.center = Vector3.up * (height * UnitConstants.Half);
            target.size = new Vector3(SlotReachWidth, height, SlotReachDepth);
            BookPlacementSlot opening =
                plate.gameObject.AddComponent<BookPlacementSlot>();
            opening.Bind(cabinet, socket, cover.gameObject);
            return opening;
        }

        /// <summary>Uses the shared book envelope for the decorative row.</summary>
        /// <param name="frame">The bookcase coordinate frame.</param>
        /// <param name="outer">The fitted furniture envelope.</param>
        /// <param name="decor">The decorative inventory to fill.</param>
        /// <param name="location">The horizontal offset and shelf height.</param>
        /// <param name="size">The book envelope.</param>
        private void AddDecorBook(
            Transform frame,
            BoxCollider outer,
            List<PuzzlePiece> decor,
            Vector2 location,
            Vector3 size
        )
        {
            decor.Add(
                this.Book(
                    frame,
                    outer,
                    Position(location.x, location.y, size),
                    size,
                    CabinetDecorTint,
                    false
                )
            );
        }
    }
}
