namespace Project.Editor
{
    using System.Collections.Generic;
    using System.IO;
    using Project.Core.Constants;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.RoomPhysicsArt;

    /// <summary>
    /// Bakes a closed static contact volume along the scan outline.
    /// </summary>
    internal static class RoomPhysicalFloor
    {
        /// <summary>
        /// Assigns the room's physical floor using the saved scan.
        /// </summary>
        /// <param name="room">Root of the calibrated room geometry.</param>
        internal static void Apply(Transform room)
        {
            Transform source = room.Find(
                Constants.RoomDecorationConstants.Floor
            );
            if (!source || !source.TryGetComponent(out MeshCollider floor))
            {
                return;
            }

            string folder = Path.GetDirectoryName(room.gameObject.scene.path);
            string path =
                folder.Replace(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                ) + FloorAssetSuffix;
            Mesh shell = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!shell)
            {
                Vector3 up = source.InverseTransformVector(Vector3.up);
                shell = Build(floor.sharedMesh, up);
                ArtAssetPaths.EnsureParent(path);
                AssetDatabase.CreateAsset(shell, path);
            }

            floor.sharedMesh = shell;
            EditorUtility.SetDirty(floor);
        }

        /// <summary>
        /// Extrudes a continuous floor with no internal walls.
        /// </summary>
        /// <param name="source">
        /// Open planar mesh calibrated to the floor.
        /// </param>
        /// <param name="up">
        /// Local vector corresponding to a meter of rise.
        /// </param>
        /// <returns>One shared, closed collision mesh.</returns>
        private static Mesh Build(Mesh source, Vector3 up)
        {
            Vector3[] basePositions = source.vertices;
            int[] faces = source.triangles;
            int stride = basePositions.Length;
            Vector3[] vertices = new Vector3[
                stride * UnitConstants.DiameterFactor
            ];
            for (int i = 0; i < stride; ++i)
            {
                vertices[i] = basePositions[i] + (up * FloorContactRise);
                vertices[i + stride] = basePositions[i] - (up * FloorDepth);
            }

            Dictionary<(int A, int B), (int Start, int End)> boundary = new();
            List<int> indices = new(
                faces.Length * UnitConstants.DiameterFactor
            );
            for (
                int i = 0;
                i < faces.Length;
                i += UnitConstants.IndicesPerTriangle
            )
            {
                int a = faces[i];
                int b = faces[i + 1];
                int c = faces[i + UnitConstants.DiameterFactor];
                Vector3 normal = Vector3.Cross(
                    vertices[b] - vertices[a],
                    vertices[c] - vertices[a]
                );
                if (Vector3.Dot(normal, up) < 0f)
                {
                    (b, c) = (c, b);
                }

                AddFace(indices, a, b, c);
                AddFace(indices, a + stride, c + stride, b + stride);
                AddEdge(boundary, a, b);
                AddEdge(boundary, b, c);
                AddEdge(boundary, c, a);
            }

            foreach ((int a, int b) in boundary.Values)
            {
                AddFace(indices, a, a + stride, b);
                AddFace(indices, b, a + stride, b + stride);
            }

            Mesh shell = new() { name = FloorShellName, vertices = vertices };
            shell.SetTriangles(indices, 0);
            shell.RecalculateBounds();
            return shell;
        }

        /// <summary>Adds three indices in the desired winding.</summary>
        /// <param name="faces">Destination index list.</param>
        /// <param name="a">First vertex index.</param>
        /// <param name="b">Second vertex index.</param>
        /// <param name="c">Third vertex index.</param>
        private static void AddFace(List<int> faces, int a, int b, int c)
        {
            faces.Add(a);
            faces.Add(b);
            faces.Add(c);
        }

        /// <summary>Cancels a shared edge inside the floor outline.</summary>
        /// <param name="map">Unpaired oriented edges.</param>
        /// <param name="from">Start vertex.</param>
        /// <param name="to">End vertex.</param>
        private static void AddEdge(
            Dictionary<(int A, int B), (int Start, int End)> map,
            int from,
            int to
        )
        {
            (int, int) key = from < to ? (from, to) : (to, from);
            if (!map.Remove(key))
            {
                map.Add(key, (from, to));
            }
        }
    }
}
