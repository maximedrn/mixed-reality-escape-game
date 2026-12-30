namespace Project.Interface
{
    using System.Collections.Generic;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Interface.Constants.WorkshopGalleryControlsConstants;

    /// <summary>Builds the world-space button artwork.</summary>
    internal static class AssetGalleryButtonArt
    {
        /// <summary>Builds a circular face with a smooth silhouette.</summary>
        /// <returns>A disc facing the player.</returns>
        internal static Mesh Disc()
        {
            Vector3[] vertices = new Vector3[DiscSegments + 1];
            int[] indices = new int[DiscSegments * TriangleCorners];
            for (int i = 0; i < DiscSegments; ++i)
            {
                float angle = (FullTurnRadians * i) / DiscSegments;
                vertices[i + 1] = new Vector3(
                    Mathf.Cos(angle) * ButtonRadius,
                    Mathf.Sin(angle) * ButtonRadius,
                    0f
                );
                int index = i * TriangleCorners;
                indices[index] = 0;
                indices[index + 1] = ((i + 1) % DiscSegments) + 1;
                indices[index + UnitConstants.DiameterFactor] = i + 1;
            }

            Mesh mesh = new();
            mesh.vertices = vertices;
            mesh.triangles = indices;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Builds an icon from vector strokes.</summary>
        /// <param name="action">The action depicted by the icon.</param>
        /// <returns>The face geometry.</returns>
        internal static Mesh Glyph(AssetGalleryCommand action)
        {
            List<Vector3> vertices = new();
            List<int> indices = new();
            if (action == AssetGalleryCommand.Rotate)
            {
                AddTurn(vertices, indices);
            }
            else if (
                action
                is AssetGalleryCommand.Previous
                    or AssetGalleryCommand.Next
            )
            {
                AddStrokes(
                    vertices,
                    indices,
                    Arrow,
                    action == AssetGalleryCommand.Previous
                );
            }
            else
            {
                Vector2[] label = action switch
                {
                    AssetGalleryCommand.Narrower or AssetGalleryCommand.Wider =>
                        WidthGlyph,
                    AssetGalleryCommand.Shorter or AssetGalleryCommand.Taller =>
                        HeightGlyph,
                    _ => DepthGlyph,
                };
                AddStrokes(vertices, indices, label);
                AddStroke(
                    vertices,
                    indices,
                    new Vector2(SignOffset - SignSpan, 0f),
                    new Vector2(SignOffset + SignSpan, 0f)
                );
                if (
                    action
                    is AssetGalleryCommand.Wider
                        or AssetGalleryCommand.Taller
                        or AssetGalleryCommand.Deeper
                )
                {
                    AddStroke(
                        vertices,
                        indices,
                        new Vector2(SignOffset, -SignSpan),
                        new Vector2(SignOffset, SignSpan)
                    );
                }
            }

            Mesh mesh = new();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Tints a copy of the unlit material.</summary>
        /// <param name="unlit">The gallery's existing unlit material.</param>
        /// <param name="color">The new surface color.</param>
        /// <returns>A material owned by the gallery controls.</returns>
        internal static Material Tint(Material unlit, Color color) =>
            new(unlit) { color = color };

        /// <summary>Adds all segments of a symmetrical icon.</summary>
        /// <param name="vertices">The accumulated vertex data.</param>
        /// <param name="indices">The accumulated triangle indices.</param>
        /// <param name="points">Pairs of endpoints in icon units.</param>
        /// <param name="mirror">Whether to reflect the icon.</param>
        private static void AddStrokes(
            List<Vector3> vertices,
            List<int> indices,
            Vector2[] points,
            bool mirror = false
        )
        {
            Vector2 scale = mirror ? new Vector2(-1f, 1f) : Vector2.one;
            for (
                int i = 0;
                i < points.Length;
                i += UnitConstants.DiameterFactor
            )
            {
                AddStroke(
                    vertices,
                    indices,
                    Vector2.Scale(points[i], scale),
                    Vector2.Scale(points[i + 1], scale)
                );
            }
        }

        /// <summary>Builds the curved rotate arrow.</summary>
        /// <param name="vertices">The accumulated vertex data.</param>
        /// <param name="indices">The accumulated triangle indices.</param>
        private static void AddTurn(List<Vector3> vertices, List<int> indices)
        {
            float angle = RotateGlyphStart * Mathf.Deg2Rad;
            float step = RotateGlyphSweep * Mathf.Deg2Rad / RotateGlyphSegments;
            Vector2 a = new(Mathf.Cos(angle), Mathf.Sin(angle));
            a *= RotateGlyphRadius;
            for (int i = 0; i < RotateGlyphSegments; ++i)
            {
                angle += step;
                Vector2 b =
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
                    * RotateGlyphRadius;
                AddStroke(vertices, indices, a, b);
                a = b;
            }

            Vector2 back = new(Mathf.Sin(angle), -Mathf.Cos(angle));
            Vector2 side = Vector3.Cross(back, Vector3.forward);
            AddStroke(
                vertices,
                indices,
                a,
                a + ((back + side) * RotateHeadLength)
            );
            AddStroke(
                vertices,
                indices,
                a,
                a + ((back - side) * RotateHeadLength)
            );
        }

        /// <summary>Writes a front-facing stroke.</summary>
        /// <param name="vertices">The accumulated vertex data.</param>
        /// <param name="indices">The accumulated triangle indices.</param>
        /// <param name="start">The first endpoint in icon units.</param>
        /// <param name="end">The other endpoint in icon units.</param>
        private static void AddStroke(
            List<Vector3> vertices,
            List<int> indices,
            Vector2 start,
            Vector2 end
        )
        {
            Vector2 tangent = (end - start).normalized;
            Vector2 normal = Vector3.Cross(Vector3.forward, tangent);
            Vector2 offset = normal * GlyphStroke;
            Vector2 a = start * ButtonRadius;
            Vector2 b = end * ButtonRadius;
            int first = vertices.Count;
            vertices.Add(a - offset);
            vertices.Add(a + offset);
            vertices.Add(b + offset);
            vertices.Add(b - offset);
            int second = first + 1;
            int third = second + 1;
            int fourth = third + 1;
            indices.Add(first);
            indices.Add(second);
            indices.Add(third);
            indices.Add(first);
            indices.Add(third);
            indices.Add(fourth);
        }
    }
}
