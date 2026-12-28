namespace Project.Editor
{
    using System;
    using System.IO;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Interface;
    using Project.Monster;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.GalleryLayout;
    using static Project.Editor.Constants.RoomAppearanceSceneConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Creates independent test scenes without editing the salon.
    /// </summary>
    public static class MonsterGalleryBuild
    {
        /// <summary>
        /// Build an APK containing only the animation gallery.
        /// </summary>
        [MenuItem(BuildMenu)]
        public static void Build()
        {
            Project.Persistence.ConfigurationResources.RegisterSource();
            string[] paths = Enumerable
                .Range(0, MonsterGallery.Count)
                .Select(MonsterGallery.Path)
                .ToArray();
            if (!paths.All(File.Exists))
            {
                throw new FileNotFoundException(
                    GameConfiguration.Text(TextId.Gallery_Invalid)
                );
            }

            RoomAppearanceScene.BuildQuestScenes(
                paths,
                Output,
                Package,
                Product
            );
        }

        /// <summary>
        /// Recreate scenes from the validated table template.
        /// </summary>
        [MenuItem(GenerateMenu)]
        public static void Generate()
        {
            Project.Persistence.ConfigurationResources.RegisterSource();
            if (
                !Application.isBatchMode
                && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()
            )
            {
                return;
            }

            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Directory.CreateDirectory(MonsterGallery.Folder);
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(TableScene);
                CheckController(Object.FindFirstObjectByType<Animator>());
                AnimationGalleryViewer viewer = GalleryViewerBuilder.Create();
                for (int i = 0; i < MonsterGallery.Count; ++i)
                {
                    SaveAction(i, viewer);
                }
            }
            finally
            {
                if (
                    setup.Length > 0
                    && setup.All(s => !string.IsNullOrEmpty(s.path))
                )
                {
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                }
                else
                {
                    EditorSceneManager.OpenScene(TableScene);
                }
            }
        }

        /// <summary>
        /// Require a bijection between clips and scene paths.
        /// </summary>
        /// <param name="animator">Actor in the template.</param>
        private static void CheckController(Animator animator)
        {
            string[] clips = animator
                .runtimeAnimatorController.animationClips.Select(c => c.name)
                .Distinct()
                .OrderBy(c => c)
                .ToArray();
            string[] entries = Enumerable
                .Range(0, MonsterGallery.Count)
                .Select(MonsterGallery.Clip)
                .OrderBy(c => c)
                .ToArray();
            if (!entries.SequenceEqual(clips))
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Gallery_Invalid)
                );
            }
        }

        /// <summary>Always edit a copy, including the table test.</summary>
        /// <param name="index">Index into the catalog.</param>
        /// <param name="viewer">Shared viewer prefab.</param>
        private static void SaveAction(int index, AnimationGalleryViewer viewer)
        {
            Scene scene = EditorSceneManager.OpenScene(TableScene);
            MonsterTablePreview table =
                Object.FindFirstObjectByType<MonsterTablePreview>();
            OVRCameraRig rig = Object.FindFirstObjectByType<OVRCameraRig>();
            Object.DestroyImmediate(rig.gameObject);
            GameObject root = table.gameObject;
            root.name = MonsterGallery.Clip(index);
            AnimationGalleryScene gallery =
                root.AddComponent<AnimationGalleryScene>();
            gallery.Configure(viewer);
            TextId label = MonsterGallery.Label(index);
            if (label != TextId.Gallery_LookUnderTable)
            {
                MonsterAnimation motion =
                    root.GetComponentInChildren<MonsterAnimation>();
                BoxCollider top = root.GetComponentsInChildren<BoxCollider>()
                    .Single(box =>
                        box.transform.parent == motion.transform.parent
                        && !box.transform.IsChildOf(motion.transform)
                    );
                Object.DestroyImmediate(top.gameObject);
                Object.DestroyImmediate(table);
                Transform target = GalleryProps.Build(label, motion);
                root.AddComponent<MonsterMotionPreview>()
                    .Configure(motion, target);
                PrefabUtility.RecordPrefabInstancePropertyModifications(
                    motion.transform
                );
            }

            string path = MonsterGallery.Path(index);
            if (!EditorSceneManager.SaveScene(scene, path, true))
            {
                throw new IOException(path);
            }
        }
    }
}
