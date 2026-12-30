namespace Project.Editor
{
    using System.Collections.Generic;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Editor.Constants.StationBookLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Carved oak easel that supports a station book.</summary>
    internal static class StationLecternArt
    {
        /// <summary>
        /// Seats the open book on a chamfered timber trestle.
        /// </summary>
        /// <param name="root">The station book's scaled parent.</param>
        internal static void Install(Transform root)
        {
            Mesh plank = GrimoireModelBuilder.CreateBevel();
            Quaternion angle = Quaternion.FromToRotation(
                Vector3.up,
                LegApex - LegFoot
            );
            List<CombineInstance> cuts = new();
            foreach (float side in Constants.EscapeSetLayout.Sides)
            {
                Vector3 lateral = Vector3.right * (side * LegSpacing);
                Beam(cuts, plank, LegFoot + lateral, LegApex + lateral);
                Beam(cuts, plank, BraceFoot + lateral, LegApex + lateral);
                Beam(cuts, plank, BaseFront + lateral, BaseBack + lateral);
                Add(cuts, plank, RestCenter + lateral, angle, ReadingRail);
            }

            Add(cuts, plank, BookLip, Quaternion.identity, LipSize);
            Add(cuts, plank, RearCrossbar, Quaternion.identity, CrossbarSize);
            Material oak = FittedCabinetFinish.Oak();
            InstallMesh(root, nameof(StationLecternArt), cuts, oak);
            Object.DestroyImmediate(plank);
        }

        /// <summary>Fits a beveled timber along two joining points.</summary>
        /// <param name="cuts">The list of individual cuts.</param>
        /// <param name="plank">The common chamfered block.</param>
        /// <param name="foot">The low end of the piece.</param>
        /// <param name="top">The high end of the piece.</param>
        private static void Beam(
            List<CombineInstance> cuts,
            Mesh plank,
            Vector3 foot,
            Vector3 top
        )
        {
            Vector3 axis = top - foot;
            Vector3 mid = (foot + top) * UnitConstants.Half;
            Quaternion angle = Quaternion.FromToRotation(Vector3.up, axis);
            Vector3 size = new(BeamWidth, axis.magnitude, BeamWidth);
            Add(cuts, plank, mid, angle, size);
        }

        /// <summary>Copies one transformed cut into the assembly.</summary>
        /// <param name="cuts">The list of individual cuts.</param>
        /// <param name="plank">The common chamfered mesh.</param>
        /// <param name="center">The central position of the cut.</param>
        /// <param name="angle">The orientation of the cut.</param>
        /// <param name="size">The width, length and depth of the cut.</param>
        private static void Add(
            List<CombineInstance> cuts,
            Mesh plank,
            Vector3 center,
            Quaternion angle,
            Vector3 size
        ) =>
            cuts.Add(
                new CombineInstance
                {
                    mesh = plank,
                    transform = Matrix4x4.TRS(center, angle, size),
                }
            );

        /// <summary>Bakes one draw call per material.</summary>
        /// <param name="root">The book or cover parent.</param>
        /// <param name="name">Name inside the reusable mesh asset.</param>
        /// <param name="cuts">Parts sharing one surface.</param>
        /// <param name="material">Surface of the assembled geometry.</param>
        private static void InstallMesh(
            Transform root,
            string name,
            List<CombineInstance> cuts,
            Material material
        )
        {
            Mesh mesh = new();
            mesh.CombineMeshes(cuts.ToArray());
            mesh.RecalculateBounds();
            Transform model = Node(name, root, Vector3.zero);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh =
                FixedRoomRenderBudget.StoreMesh(mesh, name, LecternAsset);
            model.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                material;
        }
    }
}
