namespace Project.Editor
{
    using System.Collections.Generic;
    using Project.Core.Constants;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.EscapeSetLayout;

    /// <summary>Makes one recessed mesh shared by all maze pits.</summary>
    internal static class MazeWellArt
    {
        /// <summary>
        /// Mounts a recessed metal ring with a contrasting bottom.
        /// </summary>
        /// <param name="pocket">The movable location of the marker.</param>
        /// <param name="diameter">Width of the opening.</param>
        /// <param name="fill">The dark pit or the exit's green pigment.</param>
        internal static void Mount(
            Transform pocket,
            float diameter,
            Material fill
        )
        {
            Transform inset = SalonPuzzleArt.Node(
                nameof(MazeWellArt),
                pocket,
                Vector3.zero
            );
            float width = diameter + PocketRim;
            inset.localScale = new Vector3(width, WellHeight, width);
            inset.gameObject.AddComponent<MeshFilter>().sharedMesh = Mesh();
            MeshRenderer renderer =
                inset.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { fill, DoorWorkshop.Iron() };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// Bakes the concave profile into a lightweight shared mesh.
        /// </summary>
        /// <returns>Two surfaces, the well and its worn iron rim.</returns>
        private static Mesh Mesh()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MazeWellAsset);
            if (mesh)
            {
                return mesh;
            }

            mesh = new Mesh { name = nameof(MazeWellArt) };
            int stride = WellSides + 1;
            Vector3[] vertices = new Vector3[WellProfile.Length * stride];
            Vector2[] uv = new Vector2[vertices.Length];
            List<int> inner = new();
            List<int> edge = new();
            for (int ring = 0; ring < WellProfile.Length; ++ring)
            {
                Vector2 profile = WellProfile[ring];
                for (int side = 0; side <= WellSides; ++side)
                {
                    float angle =
                        (float)side
                        / WellSides
                        * Mathf.PI
                        * UnitConstants.DiameterFactor;
                    int at = (ring * stride) + side;
                    float x = Mathf.Cos(angle) * profile.x;
                    float z = Mathf.Sin(angle) * profile.x;
                    vertices[at] = new Vector3(x, profile.y, z);
                    uv[at] = new Vector2(x, z);
                    if (side > 0 && ring > 0)
                    {
                        List<int> part =
                            ring
                            < WellProfile.Length - UnitConstants.DiameterFactor
                                ? inner
                                : edge;
                        part.Add(at);
                        part.Add(at - 1);
                        part.Add(at - stride - 1);
                        part.Add(at);
                        part.Add(at - stride - 1);
                        part.Add(at - stride);
                    }
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.subMeshCount = UnitConstants.DiameterFactor;
            mesh.SetTriangles(inner, 0);
            mesh.SetTriangles(edge, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, MazeWellAsset);
            return mesh;
        }
    }
}
