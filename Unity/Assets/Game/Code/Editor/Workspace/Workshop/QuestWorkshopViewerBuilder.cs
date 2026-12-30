namespace Project.Editor
{
    using System;
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Uses the project's validated Quest hand rig in each test.
    /// </summary>
    internal static class QuestWorkshopViewerBuilder
    {
        /// <summary>Creates one camera rig with a desktop fallback.</summary>
        /// <param name="root">Scene root outside the aligned room.</param>
        /// <param name="desktop">The desktop camera for this scene.</param>
        /// <param name="background">The authored view clear color.</param>
        /// <returns>The shared workshop viewer.</returns>
        internal static QuestWorkshopRig Create(
            Transform root,
            Camera desktop,
            Color background
        )
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                GalleryLayout.ViewerPath
            );
            OVRCameraRig template = prefab
                ? prefab.GetComponentInChildren<OVRCameraRig>(true)
                : null;
            if (!template)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HandsMissing)
                );
            }

            OVRCameraRig rig = UnityEngine.Object.Instantiate(template, root);
            foreach (Camera eye in rig.GetComponentsInChildren<Camera>(true))
            {
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = background;
            }

            OVRManager manager = rig.GetComponentInChildren<OVRManager>(true);
            manager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            manager.isInsightPassthroughEnabled = false;
            OVRPassthroughLayer[] layers =
                rig.GetComponentsInChildren<OVRPassthroughLayer>(true);
            foreach (OVRPassthroughLayer layer in layers)
            {
                layer.enabled = false;
            }

            Hand[] hands = rig.GetComponentsInChildren<Hand>(true);
            if (hands.Length < GalleryLayout.HandCount)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HandsMissing)
                );
            }

            desktop.clearFlags = CameraClearFlags.SolidColor;
            desktop.backgroundColor = background;
            desktop.gameObject.AddComponent<AudioListener>();
            GrimoireHandInput left =
                root.gameObject.AddComponent<GrimoireHandInput>();
            GrimoireHandInput right =
                root.gameObject.AddComponent<GrimoireHandInput>();
            left.Configure(hands);
            right.Configure(hands);

            QuestWorkshopRig setup =
                root.gameObject.AddComponent<QuestWorkshopRig>();
            setup.Configure(rig, desktop, left, right);
            return setup;
        }
    }
}
