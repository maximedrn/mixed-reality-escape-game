namespace Project.Editor
{
    using System.Linq;
    using Project.Editor.Constants;
    using Project.Interactions;
    using Project.Spatial;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>Keeps one stable shadow source for the fitted room.</summary>
    internal static class SalonLighting
    {
        /// <summary>Places one shadow source under the real ceiling.</summary>
        /// <param name="room">The calibrated architecture and fixtures.</param>
        /// <param name="fixture">The generated scene group.</param>
        /// <returns>The room-owned shadow proxy of the player.</returns>
        internal static PlayerShadow Apply(Transform room, Transform fixture)
        {
            MeshCollider floor = room.GetComponentsInChildren<MeshCollider>(
                    true
                )
                .FirstOrDefault(candidate =>
                    candidate.name == RoomDecorationConstants.Floor
                );
            if (!floor)
            {
                return null;
            }

            RoomShadowLighting.Apply(room, fixture, floor.bounds.center);

            ApplyCasterFlags(room);
            return PlayerShadowArt.Place(fixture, floor);
        }

        /// <summary>
        /// Enables shadow casting on the existing movable meshes.
        /// </summary>
        /// <param name="room">The items and furniture in the room.</param>
        private static void ApplyCasterFlags(Transform room)
        {
            ItemImpactEmitter[] items =
                room.GetComponentsInChildren<ItemImpactEmitter>(true);
            foreach (ItemImpactEmitter item in items)
            {
                MeshRenderer[] models =
                    item.GetComponentsInChildren<MeshRenderer>(true);
                foreach (MeshRenderer model in models)
                {
                    if (
                        model.TryGetComponent(out MeshFilter mesh)
                        && mesh.sharedMesh
                        && model.sharedMaterial
                        && model.sharedMaterial.renderQueue
                            < (int)RenderQueue.Transparent
                    )
                    {
                        model.shadowCastingMode = ShadowCastingMode.On;
                        model.receiveShadows = true;
                        EditorUtility.SetDirty(model);
                    }
                }
            }
        }
    }
}
