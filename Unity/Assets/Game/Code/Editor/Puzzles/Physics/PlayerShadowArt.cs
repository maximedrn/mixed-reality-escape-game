namespace Project.Editor
{
    using Project.Spatial;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.RoomFeedbackArt;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Bakes one renderable proxy for the player's shadow.</summary>
    internal static class PlayerShadowArt
    {
        /// <summary>Creates a shadow caster fitted to the room floor.</summary>
        /// <param name="root">Room's fixed geometry root.</param>
        /// <param name="floor">Calibrated floor sampled by the proxy.</param>
        /// <returns>The component positioned by the headset.</returns>
        internal static PlayerShadow Place(Transform root, Collider floor)
        {
            Transform shape = Node(nameof(PlayerShadow), root, Vector3.zero);
            shape.gameObject.AddComponent<MeshFilter>().sharedMesh =
                Silhouette();
            MeshRenderer renderer =
                shape.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Load<Material>(ShadowSurface);
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            PlayerShadow shadow = shape.gameObject.AddComponent<PlayerShadow>();
            shadow.Bind(renderer, floor);
            return shadow;
        }

        /// <summary>
        /// Bakes the head, torso and limbs into one shadow draw.
        /// </summary>
        /// <returns>The shared player silhouette mesh.</returns>
        private static Mesh Silhouette()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShadowMesh);
            if (mesh)
            {
                return mesh;
            }

            GameObject capsule = GameObject.CreatePrimitive(
                PrimitiveType.Capsule
            );
            Mesh source = capsule.GetComponent<MeshFilter>().sharedMesh;
            CombineInstance[] parts = new CombineInstance[
                SilhouetteParts.Length
            ];
            for (int i = 0; i < parts.Length; ++i)
            {
                (Vector3 center, Vector3 size) = SilhouetteParts[i];
                parts[i] = new CombineInstance
                {
                    mesh = source,
                    transform = Matrix4x4.TRS(
                        center,
                        Quaternion.identity,
                        size
                    ),
                };
            }

            Object.DestroyImmediate(capsule);
            mesh = new Mesh { name = nameof(PlayerShadow) };
            mesh.CombineMeshes(parts);
            AssetDatabase.CreateAsset(mesh, ShadowMesh);
            return mesh;
        }
    }
}
