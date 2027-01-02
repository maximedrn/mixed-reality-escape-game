namespace Project.Editor
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.GrimoireManuscriptModelConstants;

    internal static partial class GrimoireModelBuilder
    {
        /// <summary>Builds the iron and oak button surfaces.</summary>
        private static void BuildManuscriptPlaque()
        {
            List<CombineInstance> metal = new()
            {
                ReliefPart(Vector3.zero, PlaqueBase),
            };
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int end in new[] { -1, 1 })
                {
                    metal.Add(
                        ReliefPart(
                            new Vector3(
                                side * PlaqueStud.x,
                                end * PlaqueStud.y,
                                PlaqueStud.z
                            ),
                            PlaqueStudSize
                        )
                    );
                }

                metal.Add(
                    ReliefPart(
                        new Vector3(
                            0f,
                            side * PlaqueDiamond.y,
                            PlaqueDiamond.z
                        ),
                        DiamondSize
                    )
                );
            }

            Mesh frame = new();
            frame.CombineMeshes(metal.ToArray(), true, true);
            Mesh mesh = new();
            mesh.CombineMeshes(
                new[]
                {
                    new CombineInstance
                    {
                        mesh = frame,
                        transform = Matrix4x4.identity,
                    },
                    ReliefPart(FaceOffset, FaceSize),
                },
                false,
                true
            );
            SaveMesh(RivetedPlaque, mesh);
            Object.DestroyImmediate(frame);
            Material iron = Lit(
                WorkedIron,
                IronColor,
                IronMetallic,
                IronSmoothness
            );
            Material oak = MaterialAsset(PlaqueOak, _wood.shader);
            oak.CopyPropertiesFromMaterial(_wood);
            oak.color = FaceColor;
            oak.SetFloat(
                Constants.GrimoireModelBuilderConstants.Smoothness,
                WoodSmoothness
            );
            iron.EnableKeyword(
                Constants.GrimoireModelBuilderConstants.EMISSION
            );
            oak.EnableKeyword(Constants.GrimoireModelBuilderConstants.EMISSION);
            EditorUtility.SetDirty(iron);
            EditorUtility.SetDirty(oak);
        }

        /// <summary>Places one solid part in the shared button mesh.</summary>
        /// <param name="offset">Part centre in the normalized plaque.</param>
        /// <param name="size">Part dimensions.</param>
        /// <returns>A mesh instance for the offline combination.</returns>
        private static CombineInstance ReliefPart(
            Vector3 offset,
            Vector3 size
        ) =>
            new()
            {
                mesh = _bevel,
                transform = Matrix4x4.TRS(offset, Quaternion.identity, size),
            };

        /// <summary>Creates the oak boards and riveted plates.</summary>
        /// <param name="support">Tilted frame behind the book.</param>
        private static void BuildReadingRest(Transform support)
        {
            for (int i = 0; i < BoardCount; i++)
            {
                Block(
                    support,
                    nameof(Board),
                    new Vector3(0f, FirstBoard + (i * BoardStep), Board.z),
                    Board,
                    _wood
                );
            }

            Block(support, nameof(OakLip), OakLip, LipSize, _wood);
            Material iron = ButtonMetal;
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int end in new[] { -1, 1 })
                {
                    Vector3 centre = new(
                        side * Corner.x,
                        end * Corner.y,
                        Corner.z
                    );
                    Block(support, nameof(IronPlate), centre, IronPlate, iron);
                    Vector3 face = new(centre.x, centre.y, PegFace);
                    Block(support, nameof(PegSize), face, PegSize, _brass);
                }
            }
        }
    }
}
