namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Authors the distinct 3D fixtures from the existing art kit.
    /// </summary>
    internal sealed partial class EscapeFixtureBuilder
    {
        private readonly SalonPuzzleArt _palette;

        /// <summary>
        /// Initializes a new instance of the <see cref="EscapeFixtureBuilder"/>
        /// class.
        /// </summary>
        /// <param name="palette">
        /// The existing furniture and grimoire materials.
        /// </param>
        internal EscapeFixtureBuilder(SalonPuzzleArt palette) =>
            this._palette = palette;

        /// <summary>
        /// Provides the normal game grab and impact behaviour.
        /// </summary>
        /// <param name="root">The physical frame of the prop.</param>
        /// <param name="at">
        /// The center of the prop relative to its frame.
        /// </param>
        /// <param name="size">The size of the colliding body.</param>
        /// <param name="mass">The rigidbody mass in kilograms.</param>
        /// <param name="art">
        /// The child that will hold textured geometry.
        /// </param>
        /// <param name="round">Whether to use rounded glass geometry.</param>
        /// <returns>A piece that the tracked hands can carry.</returns>
        private static PuzzlePiece Piece(
            Transform root,
            Vector3 at,
            Vector3 size,
            float mass,
            out Transform art,
            bool round = false
        )
        {
            Transform node = Node(nameof(PuzzlePiece), root, at);
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            Collider shape = round ? VialFixture.RoundGlass(box) : box;
            Rigidbody body = PortableItemFactory.Configure(
                node.gameObject,
                shape,
                mass,
                round ? WorldCue.Glass : WorldCue.Wood,
                bindGrip: !round
            );

            PuzzlePiece piece = node.gameObject.AddComponent<PuzzlePiece>();
            piece.Bind(body, shape);
            art = Node(nameof(Renderer), node, Vector3.zero);
            return piece;
        }

        /// <summary>
        /// Models a physical brass key with bow, shaft and teeth.
        /// </summary>
        /// <param name="root">The mechanism that holds the key.</param>
        /// <param name="at">The rest center of the hidden reward.</param>
        /// <param name="orientation">Optional authored drop rotation.</param>
        /// <returns>The portable key collider and visual.</returns>
        private static PuzzlePiece Key(
            Transform root,
            Vector3 at,
            Quaternion? orientation = null
        )
        {
            PuzzlePiece key = Piece(
                root,
                at,
                KeySize,
                KeyMass,
                out Transform art
            );
            key.GetComponent<ItemImpactEmitter>().SetImpactCue(WorldCue.Metal);
            DoorWorkshop.Mount(art, Constants.DoorWorkshopArt.KeyModel);
            MeshFilter metal = art.GetComponentInChildren<MeshFilter>();
            MeshCollider shape = metal.gameObject.AddComponent<MeshCollider>();
            shape.convex = true;
            shape.sharedMesh = metal.sharedMesh;
            Object.DestroyImmediate(key.GetComponent<BoxCollider>());
            key.transform.localRotation = orientation ?? Quaternion.identity;
            Rigidbody body = key.Body;
            body.ResetCenterOfMass();
            body.ResetInertiaTensor();
            body.collisionDetectionMode =
                CollisionDetectionMode.ContinuousSpeculative;
            key.Bind(body, shape);
            ObjectGrip grip = key.GetComponent<ObjectGrip>();
            grip.Refine(shape);
            Transform ring = Node(
                Constants.DoorWorkshopArt.KeyRingGrip,
                art,
                Constants.DoorWorkshopArt.KeyRingCenter
            );
            grip.BindFingerAnchor(ring);
            grip.EnableSlotPlacement();
            return key;
        }

        /// <summary>Builds a compact, articulating key compartment.</summary>
        /// <param name="root">The structure holding the compartment.</param>
        /// <param name="at">The center of the mechanism.</param>
        /// <param name="size">The lid's proportions.</param>
        /// <param name="axis">The hinge axis in the fixture frame.</param>
        /// <param name="angle">The opening angle.</param>
        /// <returns>The hinge to open when the challenge succeeds.</returns>
        private PuzzleReveal Lid(
            Transform root,
            Vector3 at,
            Vector3 size,
            Vector3 axis,
            float angle
        )
        {
            Transform pivot = Node(nameof(PuzzleReveal), root, at);
            Vector3 center = Vector3.back * (size.z * UnitConstants.Half);
            Shape(pivot, PrimitiveType.Cube, center, size, this._palette.Oak);
            PuzzleReveal lid = pivot.gameObject.AddComponent<PuzzleReveal>();
            lid.Bind(axis, angle, Constants.SalonEscapeLayout.HingeSpeed);
            return lid;
        }
    }
}
