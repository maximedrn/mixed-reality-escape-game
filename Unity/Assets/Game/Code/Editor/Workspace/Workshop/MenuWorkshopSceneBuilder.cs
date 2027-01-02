namespace Project.Editor
{
    using System;
    using System.IO;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Interface.Constants;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.SceneManagement;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Builds a dark room for browsing the real game menus.</summary>
    internal static class MenuWorkshopSceneBuilder
    {
        /// <summary>Saves the Quest workshop's menu preview scene.</summary>
        /// <returns>The scene asset path.</returns>
        internal static string Generate()
        {
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            Transform root = new GameObject(
                nameof(GrimoireController)
            ).transform;
            GrimoireProp book = LoadBook(root);
            Camera camera = Node(
                nameof(Camera),
                root,
                QuestWorkshopLayout.GalleryView
            )
                .gameObject.AddComponent<Camera>();
            camera.tag = PreviewSceneNames.MainCamera;
            camera.transform.LookAt(book.PageAnchor.position);
            QuestWorkshopRig viewer = QuestWorkshopViewerBuilder.Create(
                root,
                camera,
                Color.black
            );
            GrimoireView view = GrimoireSceneInstaller.CreateBookPage(
                book,
                root.GetComponentInChildren<OVRCameraRig>(true)
            );
            GrimoireController controller =
                root.gameObject.AddComponent<GrimoireController>();
            controller.ConfigureMenuPreview(viewer, book, view);
            RoomHandLasers.Bind(controller, root, null);
            LightBook(book.transform);

            string path = QuestWorkshopLayout.Menus;
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException(path);
            }

            return path;
        }

        /// <summary>Instantiates the production book and lectern.</summary>
        /// <param name="root">The workshop scene root.</param>
        /// <returns>The production grimoire prop.</returns>
        private static GrimoireProp LoadBook(Transform root)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ArtAssetPathsConstants.GrimoirePrefab
            );
            if (!prefab || !prefab.TryGetComponent<GrimoireProp>(out _))
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_SetupMissing)
                );
            }

            UnityEngine.Object instance = PrefabUtility.InstantiatePrefab(
                prefab,
                root
            );
            return ((GameObject)instance).GetComponent<GrimoireProp>();
        }

        /// <summary>Lights the book against the black backdrop.</summary>
        /// <param name="book">The orientation of the grimoire stand.</param>
        private static void LightBook(Transform book)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = QuestWorkshopLayout.Fill;
            RenderSettings.fog = false;
            Light key = Node(nameof(Light), book, Vector3.zero)
                .gameObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = QuestWorkshopLayout.MenuBookLight;
            key.transform.localRotation = Quaternion.Euler(
                QuestWorkshopLayout.LightAngle
            );
        }
    }
}
