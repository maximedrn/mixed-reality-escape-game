namespace Project.Editor
{
    using System;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Editor.Constants.BookcaseDisplayLayout;
    using static Project.Editor.Constants.EscapeSetLayout;
    using Object = UnityEngine.Object;

    /// <summary>Measures the usable openings of the fitted bookcase.</summary>
    internal static class BookcaseShelves
    {
        /// <summary>Fits a book between the board and any trim above it.</summary>
        /// <param name="box">The measured outer footprint.</param>
        /// <param name="frame">The frame at the front of the bookcase.</param>
        /// <param name="x">The center of the requested book.</param>
        /// <param name="bottom">The supporting board surface.</param>
        /// <param name="top">The next board top or the cabinet crown.</param>
        /// <returns>Book height with room to pull it off the shelf.</returns>
        internal static float BookHeight(
            BoxCollider box,
            Transform frame,
            float x,
            float bottom,
            float top
        )
        {
            if (!box.TryGetComponent(out MeshCollider surface))
            {
                return BookScale.y;
            }

            float opening = top - bottom;
            float headroom = opening - BoardTopAllowance;
            foreach (float side in Sides)
            {
                foreach (float end in Sides)
                {
                    float depth =
                        ShelfBookDepth
                        + (end * BookScale.z * UnitConstants.Half);
                    Vector3 sample = new(
                        x + (side * BookScale.x * UnitConstants.Half),
                        bottom + BookRestGap,
                        depth
                    );
                    Ray up = new(frame.TransformPoint(sample), frame.up);
                    if (surface.Raycast(up, out RaycastHit trim, opening))
                    {
                        headroom = Mathf.Min(headroom, trim.distance);
                    }
                }
            }

            return Mathf.Clamp(
                headroom - BookExtractionGap,
                MinBookHeight,
                MaxBookHeight
            );
        }

        /// <summary>
        /// Finds existing boards behind the accessible front.
        /// </summary>
        /// <param name="box">The measured outer footprint.</param>
        /// <param name="front">The reachable front in the scene.</param>
        /// <returns>Measured shelf tops or no usable opening.</returns>
        internal static float[] Read(BoxCollider box, Pose front)
        {
            if (
                !box.TryGetComponent(out MeshFilter filter)
                || !filter.sharedMesh
            )
            {
                return Array.Empty<float>();
            }

            GameObject probe = new(nameof(BookcaseShelves));
            try
            {
                Transform frame = box.transform;
                probe.transform.SetPositionAndRotation(
                    frame.position,
                    frame.rotation
                );
                probe.transform.localScale = frame.lossyScale;
                MeshCollider surface = probe.AddComponent<MeshCollider>();
                surface.sharedMesh = filter.sharedMesh;
                Physics.SyncTransforms();
                return FindBoards(surface, box.bounds, front);
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        /// <summary>
        /// Verifies each row through the open side of the mesh.
        /// </summary>
        /// <param name="surface">A probe of the existing fitted mesh.</param>
        /// <param name="bounds">Its measured outer bounds.</param>
        /// <param name="front">The front of the bookcase.</param>
        /// <returns>Board heights relative to the fixture.</returns>
        private static float[] FindBoards(
            MeshCollider surface,
            Bounds bounds,
            Pose front
        )
        {
            Vector3 inward = front.rotation * Vector3.forward;
            Vector3 depth = inward * ShelfProbeDepth;
            float[] boards = new float[ShelfProbeRows.Length];
            for (int i = 0; i < boards.Length; i++)
            {
                Vector3 opening = front.position;
                opening.y = bounds.min.y + (bounds.size.y * ShelfProbeRows[i]);
                Ray across = new(opening - (inward * ShelfProbeDepth), inward);
                Ray down = new(opening + depth, Vector3.down);
                if (
                    surface.Raycast(across, out _, ShelfClearOpening)
                    || !surface.Raycast(
                        down,
                        out RaycastHit plank,
                        ShelfProbeDepth
                    )
                    || Vector3.Dot(plank.normal, Vector3.up) < ShelfUpNormal
                )
                {
                    return Array.Empty<float>();
                }

                boards[i] = plank.point.y - front.position.y;
            }

            return boards;
        }
    }
}
