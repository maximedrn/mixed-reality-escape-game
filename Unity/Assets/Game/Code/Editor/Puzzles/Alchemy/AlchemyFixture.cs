namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <content>
    /// The laboratory glassware and portable key.
    /// </content>
    internal sealed partial class EscapeFixtureBuilder
    {
        /// <summary>Builds the alchemy fixture on its measured table.</summary>
        /// <param name="root">The table pose.</param>
        /// <param name="size">Width and depth of the measured tabletop.</param>
        /// <returns>The installed puzzle mechanism.</returns>
        internal AlchemyLab BuildLab(Transform root, Vector2 size)
        {
            AlchemyLab lab = root.gameObject.AddComponent<AlchemyLab>();
            this.BindLabTable(root, lab, size);
            float aboveRim =
                Constants.AlchemyWorkshopLayout.RimHeight
                + Constants.AlchemyWorkshopLayout.KeyDropClearance;
            Vector3 at =
                Constants.AlchemyWorkshopLayout.PotAt + (Vector3.up * aboveRim);
            Quaternion tilt = Quaternion.Euler(
                Constants.AlchemyWorkshopLayout.KeyDropTilt
            );
            PuzzlePiece key = Key(root, at, tilt);
            lab.BindReward(
                key,
                TextId.Escape_Alchemy,
                TextId.Escape_RecipeHeading
            );
            return lab;
        }

        /// <summary>Creates a budgeted burst of alchemy particles.</summary>
        /// <param name="bowl">The mixing point.</param>
        /// <param name="material">
        /// The corresponding translucent surface.
        /// </param>
        /// <param name="size">The visible particle size in meters.</param>
        /// <returns>The reusable small burst emitter.</returns>
        private static ParticleSystem Vapor(
            Transform bowl,
            Material material,
            float size
        )
        {
            ParticleSystem vapor = Node(
                nameof(ParticleSystem),
                bowl,
                Vector3.zero
            )
                .gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = vapor.main;
            main.playOnAwake = false;
            main.startLifetime = VaporLife;
            main.startSize = size;
            main.startSpeed = VaporSpeed;
            main.maxParticles = VaporLimit;
            main.startColor = material.color;
            ParticleSystem.EmissionModule emission = vapor.emission;
            emission.enabled = false;
            ParticleSystemRenderer renderer =
                vapor.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            vapor.transform.localRotation = Quaternion.Euler(
                -Constants.SalonEscapeLayout.DialTick,
                0f,
                0f
            );
            return vapor;
        }

        /// <summary>Makes an unlabelled bottle and fits its contacts.</summary>
        /// <param name="root">The alchemy table frame.</param>
        /// <param name="basePoint">Resting position on the tabletop.</param>
        /// <param name="ingredient">Index of the ingredient pigment.</param>
        /// <returns>The playable glassware.</returns>
        private static PuzzlePiece Vial(
            Transform root,
            Vector3 basePoint,
            int ingredient
        )
        {
            Vector3 size = Constants.AlchemyWorkshopLayout.VesselSizes[
                ingredient
            ];
            Vector3 center =
                basePoint + (Vector3.up * (size.y * UnitConstants.Half));
            PuzzlePiece vial = Piece(
                root,
                center,
                size,
                VialMass,
                out Transform art,
                true
            );
            AlchemyWorkshopArt.Bottle(vial.Body, art, ingredient);
            vial.Body.collisionDetectionMode =
                CollisionDetectionMode.ContinuousSpeculative;
            vial.RestOnShelf();
            return vial;
        }

        /// <summary>
        /// Registers the ingredient vials and mixing bowl.
        /// </summary>
        /// <param name="root">The laboratory table.</param>
        /// <param name="lab">The underlying recipe mechanism.</param>
        /// <param name="size">Width and depth of the measured tabletop.</param>
        private void BindLabTable(Transform root, AlchemyLab lab, Vector2 size)
        {
            PuzzlePiece[] vials = new PuzzlePiece[AlchemyPalette.Count];
            for (int i = 0; i < vials.Length; i++)
            {
                vials[i] = Vial(
                    root,
                    Constants.AlchemyWorkshopLayout.Stops[i],
                    i
                );
                vials[i].transform.localRotation = Quaternion.Euler(
                    0f,
                    Constants.AlchemyWorkshopLayout.BottleYaw[i],
                    0f
                );
            }

            Transform pot = AlchemyWorkshopArt.Pot(root);
            float edge = Constants.SalonEscapeLayout.TableStandOffset;
            float midpoint = (size.y * UnitConstants.Half) - edge;
            AlchemyWorkshopArt.Candle(root, Vector3.forward * midpoint);
            Transform rim = Node(
                nameof(AlchemyLab),
                pot,
                Vector3.up * Constants.AlchemyWorkshopLayout.RimHeight
            );
            Transform surface = Shape(
                pot,
                PrimitiveType.Cylinder,
                Vector3.up * Constants.AlchemyWorkshopLayout.MixHeight,
                new Vector3(
                    Constants.AlchemyWorkshopLayout.MixWidth,
                    Constants.AlchemyWorkshopLayout.MixDepth,
                    Constants.AlchemyWorkshopLayout.MixWidth
                ),
                VialPresentation.Liquid()
            );
            ParticleSystem bubbles = Vapor(rim, this._palette.Lit, VaporSize);
            lab.BindTable(
                vials,
                rim,
                surface.GetComponent<Renderer>(),
                bubbles
            );
            AlchemyFailureArt.Bind(rim, lab);
        }
    }
}
