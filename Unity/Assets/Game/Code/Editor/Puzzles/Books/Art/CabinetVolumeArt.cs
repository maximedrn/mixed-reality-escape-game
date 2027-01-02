namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.BookcaseDisplayLayout;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <content>The fitted art and shared hand grip of shelf volumes.</content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>Fits the original leather mesh to the book footprint.</summary>
        /// <param name="art">The parent of the book artwork.</param>
        /// <param name="size">The envelope of the book.</param>
        /// <param name="index">The palette entry for the binding.</param>
        private static void BoundBook(Transform art, Vector3 size, int index)
        {
            Transform book = Model(
                art,
                Constants.RoomDecorationConstants.Book,
                1f
            );

            // The original horizontal book's binding sits on its +X axis.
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
        }

        /// <summary>Creates a book with its physical hand grip.</summary>
        /// <param name="root">The frame of the shelves.</param>
        /// <param name="outer">The navigation envelope.</param>
        /// <param name="position">The resting position.</param>
        /// <param name="size">The envelope of the book.</param>
        /// <param name="index">The palette entry for the binding.</param>
        /// <param name="playable">Whether it belongs to the color puzzle.</param>
        /// <returns>The configured book body.</returns>
        private PuzzlePiece Book(
            Transform root,
            Collider outer,
            Vector3 position,
            Vector3 size,
            int index,
            bool playable
        )
        {
            PuzzlePiece book = Piece(
                root,
                position,
                size,
                GameConfiguration.Float(SettingId.Decor_BookMass),
                out Transform art
            );
            BoundBook(art, size, index);
            BoxCollider collider = book.GetComponent<BoxCollider>();
            collider.size -= Vector3.right * BookContactClearance;
            ObjectGrip grip = book.GetComponent<ObjectGrip>();
            grip.Bind(collider, mounted: true);
            Transform pinch = Node(
                nameof(ObjectGrip),
                book.transform,
                new Vector3(
                    0f,
                    size.y * BookPinchRise,
                    BookPinchInset - (size.z * UnitConstants.Half)
                )
            );
            grip.BindSpineGrip(pinch);
            book.RestOnShelf();
            ItemImpactEmitter impact = book.GetComponent<ItemImpactEmitter>();
            impact.SetImpactCue(WorldCue.Book);
            impact.BindPushableRest();
            if (playable)
            {
                grip.EnableSlotPlacement();
                book.Bind(
                    book.Body,
                    collider,
                    this.Outline(art, size, true),
                    this.Outline(art, size, false)
                );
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

        /// <summary>Builds the bands that confirm a trial.</summary>
        /// <param name="art">The parent of the book artwork.</param>
        /// <param name="size">The envelope of the book.</param>
        /// <param name="accepted">Whether the bands indicate success.</param>
        /// <returns>The initially hidden visual bands.</returns>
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
