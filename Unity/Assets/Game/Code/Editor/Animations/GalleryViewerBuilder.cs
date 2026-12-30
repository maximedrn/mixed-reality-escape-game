namespace Project.Editor
{
    using System;
    using Oculus.Interaction.Input;
    using Oculus.Interaction.OVR.Editor.QuickActions;
    using Project.Core.Configuration;
    using Project.Interface;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.GalleryLayout;
    using Object = UnityEngine.Object;

    /// <summary>Build the shared Quest viewer from the table's rig.</summary>
    internal static class GalleryViewerBuilder
    {
        /// <summary>
        /// Save the tracked viewer only once for all actions.
        /// </summary>
        /// <returns>Persistent viewer asset.</returns>
        internal static AnimationGalleryViewer Create()
        {
            OVRCameraRig rig = Object.FindFirstObjectByType<OVRCameraRig>();
            OVRQuickActionsAPI.AddOVRInteractionRig(false);
            Hand[] hands = rig.GetComponentsInChildren<Hand>(true);
            if (hands.Length < HandCount)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HandsMissing)
                );
            }

            MonoBehaviour[] components =
                rig.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour driver in components)
            {
                if (QuestInteractionSource.IsGameInteraction(driver))
                {
                    driver.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(
                        driver
                    );
                }
            }

            GameObject root = new GameObject(nameof(AnimationGalleryViewer));
            AnimationGalleryViewer viewer =
                root.AddComponent<AnimationGalleryViewer>();
            rig.transform.SetParent(root.transform, false);
            GrimoireHandInput left = root.AddComponent<GrimoireHandInput>();
            GrimoireHandInput right = root.AddComponent<GrimoireHandInput>();
            left.Configure(hands);
            right.Configure(hands);
            Camera desktop = new GameObject(
                nameof(Camera)
            ).AddComponent<Camera>();
            desktop.transform.SetParent(root.transform, false);
            desktop.gameObject.AddComponent<AudioListener>();
            desktop.clearFlags = CameraClearFlags.SolidColor;
            desktop.backgroundColor = Studio;
            desktop.fieldOfView = DesktopField;
            desktop.transform.localRotation = Quaternion.Euler(
                DesktopPitch,
                0f,
                0f
            );
            desktop.gameObject.SetActive(false);

            viewer.Configure(rig, desktop, left, right);
            rig.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(
                rig.gameObject
            );
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(
                root,
                ViewerPath
            );
            return asset.GetComponent<AnimationGalleryViewer>();
        }
    }
}
