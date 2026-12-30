namespace Project.Editor
{
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interactions;
    using Project.Spatial;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.FixedRoomRenderBudgetConstants;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Keeps one stable shadow source for the fitted room.</summary>
    internal static class SalonLighting
    {
        /// <summary>Places one shadow source under the real ceiling.</summary>
        /// <param name="room">The calibrated architecture and fixtures.</param>
        /// <param name="fixture">The generated scene group.</param>
        /// <returns>The room-owned shadow proxy of the player.</returns>
        internal static PlayerShadow Apply(Transform room, Transform fixture)
        {
            Light[] lights = room.GetComponentsInChildren<Light>(true);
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

            RenderSettings.sun = AddShadowLight(fixture, floor.bounds);
            MeshRenderer[] surfaces =
                room.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer surface in surfaces)
            {
                if (surface.name is Vault or TimberVault)
                {
                    surface.shadowCastingMode = ShadowCastingMode.Off;
                    EditorUtility.SetDirty(surface);
                }
            }

            foreach (Light light in lights)
            {
                light.shadows = LightShadows.None;
                if (light.type == LightType.Directional)
                {
                    light.enabled = false;
                }

                EditorUtility.SetDirty(light);
            }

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

        /// <summary>
        /// Builds a constant room-wide light with one shadow map.
        /// </summary>
        /// <param name="root">The generated fixtures.</param>
        /// <param name="floor">The measured walking surface.</param>
        /// <returns>The URP main light for the fitted room.</returns>
        private static Light AddShadowLight(Transform root, Bounds floor)
        {
            Transform source = Node(SalonShadowLight, root, Vector3.zero);
            source.SetPositionAndRotation(
                floor.center,
                Quaternion.Euler(SalonLightDirection)
            );
            Light key = source.gameObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = SalonLightColor;
            key.intensity = GameConfiguration.Float(
                SettingId.Room_Fog_KeyIntensity
            );
            key.useViewFrustumForShadowCasterCull = false;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = GameConfiguration.Float(
                SettingId.Room_Fog_KeyShadowStrength
            );
            key.shadowBias = GameConfiguration.Float(
                SettingId.Room_Fog_KeyBias
            );
            key.shadowNormalBias = GameConfiguration.Float(
                SettingId.Room_Fog_KeyNormalBias
            );
            return key;
        }
    }
}
