namespace Project.Editor
{
    using System;
    using System.Linq;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.RoomDecorationConstants;

    /// <summary>Keeps scan volumes separate from physical furniture.</summary>
    internal static class RoomFurnitureContacts
    {
        /// <summary>
        /// Sets up accurate contact on the fitted static models.
        /// </summary>
        /// <param name="room">Root of the aligned furniture.</param>
        internal static void Apply(Transform room)
        {
            BoxCollider[] extents = room.GetComponentsInChildren<BoxCollider>();
            foreach (BoxCollider extent in extents)
            {
                if (!extent.attachedRigidbody && IsFurniture(extent.transform))
                {
                    Apply(extent);
                }
            }
        }

        /// <summary>
        /// Uses the visual mesh while preserving the measured bounds.
        /// </summary>
        /// <param name="extent">The fitted furniture envelope.</param>
        internal static void Apply(BoxCollider extent)
        {
            bool fitted = false;
            MeshFilter[] filters = extent.GetComponentsInChildren<MeshFilter>();
            foreach (MeshFilter filter in filters)
            {
                if (IsRenderLod(filter))
                {
                    if (filter.TryGetComponent(out MeshCollider redundant))
                    {
                        UnityEngine.Object.DestroyImmediate(redundant);
                    }

                    continue;
                }

                if (
                    !filter.sharedMesh
                    || filter.GetComponentInParent<Rigidbody>()
                )
                {
                    continue;
                }

                if (!filter.TryGetComponent(out MeshCollider collider))
                {
                    collider = filter.gameObject.AddComponent<MeshCollider>();
                }

                if (collider.sharedMesh != filter.sharedMesh || collider.convex)
                {
                    collider.sharedMesh = filter.sharedMesh;
                    collider.convex = false;
                    EditorUtility.SetDirty(collider);
                }

                fitted = true;
            }

            if (fitted)
            {
                // Placement and support fitting still read this envelope.
                // Physics queries for physical contact ignore its trigger.
                extent.isTrigger = true;
                EditorUtility.SetDirty(extent);
            }
        }

        /// <summary>Excludes visual LODs from the physics broadphase.</summary>
        /// <param name="filter">Fit mesh under a furniture instance.</param>
        /// <returns>Whether the mesh is a rendering LOD.</returns>
        private static bool IsRenderLod(MeshFilter filter) =>
            filter.name
                is Constants.FixedRoomRenderBudgetConstants.MediumLOD
                    or Constants.FixedRoomRenderBudgetConstants.FarLOD
                    or Constants.FixedRoomRenderBudgetConstants.DistanceLOD;

        /// <summary>Matches room models and fitted floor decor.</summary>
        /// <param name="model">The transform of the measured envelope.</param>
        /// <returns>Whether the envelope belongs to fixed furniture.</returns>
        private static bool IsFurniture(Transform model) =>
            FurniturePrefixes.Any(prefix =>
                model.name.StartsWith(
                    prefix,
                    StringComparison.OrdinalIgnoreCase
                )
            ) || (model.parent && model.parent.name == FloorGroup);
    }
}
