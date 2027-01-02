namespace Project.Editor
{
    using System.IO;
    using Project.Core.Constants;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;

    /// <summary>Bakes one UV-mapped forged ring for the moving chain.</summary>
    internal static class ChainLinkArt
    {
        /// <summary>
        /// Creates or upgrades the original shared mesh asset.
        /// </summary>
        /// <returns>The rounded open chain link.</returns>
        internal static Mesh Mesh()
        {
            string assetName = Path.GetFileNameWithoutExtension(ChainLinkAsset);
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(ChainLinkAsset);
            if (saved && saved.name == assetName)
            {
                return saved;
            }

            Mesh link = Forge();
            link.name = assetName;
            if (!saved)
            {
                AssetDatabase.CreateAsset(link, ChainLinkAsset);
                return link;
            }

            EditorUtility.CopySerialized(link, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(link);
            return saved;
        }

        /// <summary>
        /// Sweeps an oval iron section around a link centerline.
        /// </summary>
        /// <returns>
        /// A mesh with smooth normals and repeating iron UVs.
        /// </returns>
        private static Mesh Forge()
        {
            int stride = LinkSides + 1;
            Vector3[] vertices = new Vector3[(LinkRings + 1) * stride];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] indices = new int[
                LinkRings
                    * LinkSides
                    * UnitConstants.DiameterFactor
                    * UnitConstants.IndicesPerTriangle
            ];
            float turn = Mathf.PI * UnitConstants.DiameterFactor;
            int next = 0;
            for (int ring = 0; ring <= LinkRings; ++ring)
            {
                float u = (float)ring / LinkRings;
                float x = Mathf.Cos(u * turn);
                float y = Mathf.Sin(u * turn);
                Vector3 center = new(
                    x * ChainSideOffset,
                    y * ChainEndOffset,
                    0f
                );
                for (int side = 0; side <= LinkSides; ++side)
                {
                    float v = (float)side / LinkSides;
                    int at = (ring * stride) + side;
                    float edge = LinkEdge * Mathf.Cos(v * turn);
                    vertices[at] =
                        center
                        + new Vector3(
                            x * edge,
                            y * edge,
                            LinkDepth * Mathf.Sin(v * turn)
                        );
                    uv[at] = new Vector2(u, v);
                    if (side > 0 && ring > 0)
                    {
                        indices[next++] = at;
                        indices[next++] = at - stride;
                        indices[next++] = at - 1;
                        indices[next++] = at - 1;
                        indices[next++] = at - stride;
                        indices[next++] = at - stride - 1;
                    }
                }
            }

            Mesh mesh = new()
            {
                vertices = vertices,
                uv = uv,
                triangles = indices,
            };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
