namespace Project.Editor
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <content>
    /// Two distinct built sets for reflection and projection.
    /// </content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>
        /// Creates a brass altar with two mirror pivots and prisms.
        /// </summary>
        /// <param name="root">A reserved tabletop.</param>
        /// <returns>The installed reflection mechanism.</returns>
        internal CrystalSanctuary BuildSanctuary(Transform root)
        {
            Transform emitter = Node(nameof(CrystalSanctuary), root, BeamStart);
            emitter.localRotation = Quaternion.LookRotation(Vector3.right);
            Transform receiver = Node(nameof(CrystalSanctuary), root, BeamEnd);
            this.Gem(emitter);
            this.Gem(receiver);

            Transform[] mirrors = new Transform[ReflectorCount];
            PuzzleControl[] controls = new PuzzleControl[mirrors.Length];
            mirrors[0] = this.Mirror(
                root,
                MirrorNear,
                NearMirrorSolution,
                out controls[0]
            );
            mirrors[1] = this.Mirror(
                root,
                MirrorFar,
                FarMirrorSolution,
                out controls[1]
            );
            LineRenderer beam = Node(nameof(LineRenderer), root, Vector3.zero)
                .gameObject.AddComponent<LineRenderer>();
            beam.sharedMaterial = Load<Material>(PhialsMaterial);
            beam.widthMultiplier = BrightWidth;
            beam.useWorldSpace = true;

            PuzzleReveal lid = this.Lid(
                root,
                DrawerPivot + (Vector3.up * CrystalLidRise),
                BookDrawer,
                Vector3.right,
                Constants.SalonEscapeLayout.LidAngle
            );
            CrystalSanctuary puzzle =
                root.gameObject.AddComponent<CrystalSanctuary>();
            puzzle.BindLight(emitter, receiver, beam, lid);
            puzzle.BindMirrors(mirrors, controls, MirrorRadius, CupWidth);
            puzzle.BindReward(
                Key(root, KeyStart),
                TextId.Escape_Crystals,
                TextId.Escape_CrystalsHelp
            );
            return puzzle;
        }

        /// <summary>
        /// Builds a dark screen with two overlapping shape casters.
        /// </summary>
        /// <param name="root">The unobstructed wall support.</param>
        /// <returns>The installed shadow projection mechanism.</returns>
        internal ShadowSeal BuildShadow(Transform root)
        {
            Transform screen = Node(
                nameof(ShadowSeal),
                root,
                ScreenAt + (Vector3.back * ScreenDepth)
            );
            Shape(
                screen,
                PrimitiveType.Cube,
                Vector3.zero,
                ShadowPlate * ScreenFit,
                Load<Material>(FolioLo)
            );
            Transform lamp = Node(nameof(Light), root, LampAt);
            Transform candle = Model(
                lamp,
                Constants.RoomDecorationConstants.Candle,
                LampExtent
            );
            RoomDecorationInstaller.BindFixture(
                candle.gameObject,
                candle: true,
                switchable: false
            );
            MeshFilter[] quads = new MeshFilter[ReflectorCount];
            Transform[] casters = new Transform[quads.Length];
            Transform[] answers = new Transform[quads.Length];
            PuzzleControl[] dials = new PuzzleControl[quads.Length];
            this.Caster(
                root,
                CutoutAt,
                Cutout1,
                0f,
                out casters[0],
                out answers[0],
                out dials[0]
            );
            this.Caster(
                root,
                CutoutAt + CutoutFront,
                Cutout2,
                Constants.SalonEscapeLayout.DialTick,
                out casters[1],
                out answers[1],
                out dials[1]
            );
            for (int i = 0; i < quads.Length; i++)
            {
                GameObject quad = Node(
                    nameof(MeshFilter),
                    screen,
                    Vector3.back * ScreenDepth
                ).gameObject;
                quads[i] = quad.AddComponent<MeshFilter>();
                quad.AddComponent<MeshRenderer>().sharedMaterial =
                    this._palette.Ink;
            }

            PuzzleReveal lid = this.Lid(
                root,
                DrawerPivot,
                BookDrawer,
                Vector3.right,
                Constants.SalonEscapeLayout.LidAngle
            );
            ShadowSeal puzzle = root.gameObject.AddComponent<ShadowSeal>();
            puzzle.BindScreen(screen, lamp, lid);
            puzzle.BindCasters(casters, answers, quads, dials);
            puzzle.BindReward(
                Key(root, KeyStart),
                TextId.Escape_Shadows,
                TextId.Escape_ShadowsHelp
            );
            return puzzle;
        }

        /// <summary>Creates the reusable prismatic crystal asset.</summary>
        /// <returns>The original faceted crystal mesh.</returns>
        private static Mesh GemMesh()
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(CrystalMesh);
            if (existing)
            {
                return existing;
            }

            if (!AssetDatabase.IsValidFolder(CrystalFolder))
            {
                AssetDatabase.CreateFolder(ModelFolder, CrystalDirectory);
            }

            Mesh mesh = new();
            mesh.name = nameof(CrystalSanctuary);
            Vector3[] vertices = new Vector3[
                CrystalSides + UnitConstants.DiameterFactor
            ];
            List<int> indices = new();
            vertices[0] = Vector3.up * UnitConstants.Half;
            vertices[^1] = Vector3.down * UnitConstants.Half;
            for (int i = 0; i < CrystalSides; i++)
            {
                float angle = (Mathf.PI + Mathf.PI) * i / CrystalSides;
                int next = ((i + 1) % CrystalSides) + 1;
                vertices[i + 1] =
                    new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle))
                    * UnitConstants.Half;
                indices.Add(0);
                indices.Add(next);
                indices.Add(i + 1);
                indices.Add(vertices.Length - 1);
                indices.Add(i + 1);
                indices.Add(next);
            }

            mesh.vertices = vertices;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, CrystalMesh);
            return mesh;
        }

        /// <summary>
        /// Mounts a chamfered prism on the original brass material.
        /// </summary>
        /// <param name="center">The optical center.</param>
        private void Gem(Transform center)
        {
            Transform gem = Node(
                nameof(CrystalSanctuary),
                center,
                Vector3.zero
            );
            gem.localScale = CrystalSize;
            gem.gameObject.AddComponent<MeshFilter>().sharedMesh = GemMesh();
            gem.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                Load<Material>(PhialsMaterial);
            float baseY = BearingHeight * PedestalOffset;
            float radius = Pillar.x * PedestalScale;
            float height =
                center.localPosition.y
                - baseY
                + Constants.SalonEscapeLayout.ContactSlop;
            Vector3 foot = new(radius, height, radius);
            Shape(
                center,
                PrimitiveType.Cylinder,
                Vector3.down * baseY,
                foot,
                this._palette.Metal
            );
        }

        /// <summary>
        /// Creates a horizontal ring handle and vertical mirror.
        /// </summary>
        /// <param name="root">The optical altar.</param>
        /// <param name="at">The exact mirror center.</param>
        /// <param name="goal">A reachable correct orientation.</param>
        /// <param name="dial">The hand-operated mirror control.</param>
        /// <returns>
        /// The direction of reflection at the actual surface.
        /// </returns>
        private Transform Mirror(
            Transform root,
            Vector3 at,
            float goal,
            out PuzzleControl dial
        )
        {
            Transform pivot = Node(nameof(PuzzleMotion.Turn), root, at);
            pivot.localRotation = Quaternion.Euler(
                0f,
                goal - MirrorKnownTurn,
                0f
            );
            Shape(
                pivot,
                PrimitiveType.Cube,
                Vector3.zero,
                MirrorBorder,
                this._palette.Metal
            );
            Transform face = Shape(
                pivot,
                PrimitiveType.Cube,
                Vector3.zero,
                MirrorGlass,
                this._palette.Edge,
                solid: true
            );
            Vector3 control =
                (Vector3.up * MirrorHandleHeight)
                + (Vector3.back * MirrorHandleDepth);
            Transform handle = Node(nameof(PuzzleControl), pivot, control);
            Transform grip = Shape(
                handle,
                PrimitiveType.Sphere,
                Vector3.zero,
                Constants.SalonEscapeLayout.KnobSize,
                this._palette.Lit
            );
            dial = Contact(
                pivot,
                handle.localPosition,
                PuzzleMotion.Turn,
                Vector3.up,
                MirrorTravel
            );
            dial.SetGripVisual(grip.gameObject);
            Shape(
                root,
                PrimitiveType.Cylinder,
                at + (Vector3.down * MirrorBaseDrop),
                Pillar,
                this._palette.Metal
            );
            return face;
        }

        /// <summary>
        /// Creates a manipulable silhouette plate with a reference pose.
        /// </summary>
        /// <param name="root">The fixed projection board.</param>
        /// <param name="at">The plate center relative to the lamp.</param>
        /// <param name="size">
        /// The plate dimensions used to project its silhouette.
        /// </param>
        /// <param name="goal">
        /// The rotation that matches the reference symbol.
        /// </param>
        /// <param name="caster">The visible object the player turns.</param>
        /// <param name="answer">The invisible known correct pose.</param>
        /// <param name="control">The pinch target for the plate.</param>
        private void Caster(
            Transform root,
            Vector3 at,
            Vector3 size,
            float goal,
            out Transform caster,
            out Transform answer,
            out PuzzleControl control
        )
        {
            Transform rotor = Node(nameof(ShadowSeal), root, at);
            rotor.localRotation = Quaternion.Euler(
                0f,
                0f,
                goal - CasterStartAngle
            );
            caster = Shape(
                rotor,
                PrimitiveType.Cube,
                Vector3.zero,
                size,
                this._palette.Ink,
                solid: true
            );
            Vector3 hand = new Vector3(
                goal > 0f ? CasterHandleSpread : -CasterHandleSpread,
                CasterHandleHeight,
                CasterHandleDepth
            );
            Transform grip = Shape(
                rotor,
                PrimitiveType.Sphere,
                hand,
                Constants.SalonEscapeLayout.KnobSize,
                this._palette.Edge
            );
            control = Contact(
                rotor,
                hand,
                PuzzleMotion.Turn,
                Vector3.forward,
                ShadowTurn
            );
            control.SetGripVisual(grip.gameObject);
            answer = Node(nameof(ShadowSeal), root, at);
            answer.localScale = size;
            answer.localRotation = Quaternion.Euler(0f, 0f, goal);
        }
    }
}
