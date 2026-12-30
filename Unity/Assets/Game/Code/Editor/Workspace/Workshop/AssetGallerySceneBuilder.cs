namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Project.Editor.Constants;
    using Project.Interface;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.QuestWorkshopLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Authors a compact room with the current game inventory.
    /// </summary>
    internal static class AssetGallerySceneBuilder
    {
        /// <summary>Builds and saves the Quest inspection bay.</summary>
        /// <returns>Asset path of the generated scene.</returns>
        internal static string Generate()
        {
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            Transform root = new GameObject(nameof(AssetGalleryView)).transform;
            Transform room = Node(nameof(SceneAsset), root, Vector3.zero);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Fill;
            RenderSettings.fog = false;

            Light key = Node(nameof(Light), room, Vector3.zero)
                .gameObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.localRotation = Quaternion.Euler(LightAngle);

            // An open bay lets the exhibit follow a downward look.
            SalonPuzzleArt palette = new();

            Camera camera = Node(nameof(Camera), root, GalleryView)
                .gameObject.AddComponent<Camera>();
            QuestWorkshopRig rig = QuestWorkshopViewerBuilder.Create(
                root,
                camera,
                Studio
            );
            GameObject[] entries = Catalog()
                .Concat(WorkshopGearCatalog.Create(root, palette))
                .ToArray();
            root.gameObject.AddComponent<AssetGalleryView>()
                .Configure(rig, room, Unlit(), entries);
            if (!EditorSceneManager.SaveScene(scene, Gallery))
            {
                throw new IOException(Gallery);
            }

            return Gallery;
        }

        /// <summary>
        /// Reads all imported furniture, decorations and the actor.
        /// </summary>
        /// <returns>The visual catalog in a stable inspection order.</returns>
        private static GameObject[] Catalog()
        {
            string[] furniture = AssetDatabase.FindAssets(
                FurnitureFilter,
                new[] { Furniture }
            );
            IEnumerable<string> props = AssetDatabase
                .GetAllAssetPaths()
                .Where(path =>
                    path.StartsWith(
                        ArtAssetPathsConstants.DecorationModels,
                        StringComparison.Ordinal
                    )
                    && path.EndsWith(
                        RoomDecorationConstants.Glb,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            IOrderedEnumerable<string> paths = furniture
                .Select(AssetDatabase.GUIDToAssetPath)
                .Concat(props)
                .Distinct()
                .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
            return paths
                .Append(ArtAssetPathsConstants.GrimoirePrefab)
                .Append(Monster)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(asset => asset)
                .ToArray();
        }

        /// <summary>
        /// Persists the unlit shader reference into the player.
        /// </summary>
        /// <returns>Shared unlit material.</returns>
        private static Material Unlit()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                ControlsMaterial
            );
            if (!material)
            {
                material = new Material(
                    Shader.Find(RoomFeedbackArt.UnlitShader)
                );
                material.SetColor(
                    PropPresentationConstants.BaseColor,
                    Color.white
                );
                AssetDatabase.CreateAsset(material, ControlsMaterial);
            }

            return material;
        }
    }
}
