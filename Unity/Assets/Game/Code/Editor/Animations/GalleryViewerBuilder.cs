namespace Project.Editor
{
    using System;
    using Oculus.Interaction.Input;
    using Oculus.Interaction.OVR.Editor.QuickActions;
    using Project.Core.Configuration;
    using Project.Interface;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.UI;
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

            GameObject strip = new GameObject(
                nameof(Canvas),
                typeof(RectTransform)
            );
            Canvas canvas = strip.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rect = (RectTransform)strip.transform;
            rect.SetParent(root.transform, false);
            rect.sizeDelta = StripSize;
            rect.localScale = Vector3.one * Pixel;
            rect.localRotation = Quaternion.Euler(Tilt, 0f, 0f);
            rect.localPosition =
                rect.localRotation * (Vector3.forward * Distance);
            Image panel = strip.AddComponent<Image>();
            panel.raycastTarget = false;
            panel.color = Background;
            Text title = Caption(rect, Split, 1f, Heading);
            Text hint = Caption(rect, 0f, Split, Instruction);
            title.color = TitleColor;
            hint.color = HintColor;

            viewer.Configure(rig, desktop, left, right, canvas, title, hint);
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

        /// <summary>Anchor one line to its share of the strip.</summary>
        /// <param name="parent">Caption background.</param>
        /// <param name="bottom">Lower fraction.</param>
        /// <param name="top">Upper fraction.</param>
        /// <param name="size">Font size in canvas pixels.</param>
        /// <returns>Non-interactive text.</returns>
        private static Text Caption(
            Transform parent,
            float bottom,
            float top,
            int size
        )
        {
            GameObject obj = new GameObject(
                nameof(Text),
                typeof(RectTransform)
            );
            Text text = obj.AddComponent<Text>();
            RectTransform rect = text.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, bottom);
            rect.anchorMax = new Vector2(1f, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Instruction;
            text.resizeTextMaxSize = size;
            return text;
        }
    }
}
