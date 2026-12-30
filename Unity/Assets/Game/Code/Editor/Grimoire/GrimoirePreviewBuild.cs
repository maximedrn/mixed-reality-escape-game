namespace Project.Editor
{
    using System;
    using System.IO;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using UnityEngine;
    using UnityEngine.UI;
    using Object = UnityEngine.Object;

    /// <summary>Manages grimoire preview build data and behavior.</summary>
    public static class GrimoirePreviewBuild
    {
        /// <summary>Executes the grimoire preview build workflow.</summary>
        public static void Run()
        {
            GrimoireSceneInstaller.InstallLatest();
            float timeScale = Time.timeScale;
            try
            {
                Capture();
            }
            catch (Exception exception)
                when (exception is IOException
                    || exception is UnauthorizedAccessException
                    || exception is UnityException
                    || exception is ArgumentException
                    || exception is InvalidOperationException
                    || exception is FormatException
                )
            {
                Debug.LogWarning(
                    GameConfiguration.Text(
                        TextId.Editor_GrimoirePreview_Capture
                    ) + exception.Message
                );
            }
            finally
            {
                Time.timeScale = timeScale;
            }

            RoomSnapshotImporter.BuildLatestFixed();
        }

        /// <summary>Captures.</summary>
        private static void Capture()
        {
            Camera camera = GameObject
                .Find(GrimoirePreviewBuildConstants.QuestCapturedViewpoint)
                .GetComponent<Camera>();
            GrimoireController controller =
                Object.FindFirstObjectByType<GrimoireController>();
            GrimoireProp prop = Object.FindFirstObjectByType<GrimoireProp>();
            GrimoireView view = Object.FindFirstObjectByType<GrimoireView>();
            controller.PreviewHome();
            view.Canvas.worldCamera = camera;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            string output = Path.GetFullPath(
                GrimoirePreviewBuildConstants.ArtifactsUiConcepts
            );
            Render(GrimoirePreviewBuildConstants.Grimoire3DSalonPng);
            Transform anchor = prop.PageAnchor;
            camera.transform.position =
                anchor.position
                - (
                    anchor.forward
                    * GrimoirePreviewBuildConstants.CapturePosition
                )
                + (Vector3.up * GrimoirePreviewBuildConstants.CapturePosition2);
            camera.transform.rotation = Quaternion.LookRotation(
                anchor.position - camera.transform.position,
                Vector3.up
            );
            Render(GrimoirePreviewBuildConstants.Grimoire3DDetailPng);
            camera.transform.SetPositionAndRotation(position, rotation);
            Click(GrimoirePreviewBuildConstants.Jouer);
            Click(GrimoirePreviewBuildConstants.Demarrer);
            Render(GrimoirePreviewBuildConstants.ATH2DUnityPng);

            void Click(string label) =>
                Array
                    .Find(
                        view.GetComponentsInChildren<Button>(true),
                        b =>
                            b.name
                                == GrimoirePreviewBuildConstants.Button + label
                            && b.gameObject.activeInHierarchy
                    )
                    .onClick.Invoke();
            void Render(string name)
            {
                RenderTexture target = new RenderTexture(
                    GrimoirePreviewBuildConstants.CaptureTarget,
                    GrimoirePreviewBuildConstants.CaptureTarget2,
                    GrimoirePreviewBuildConstants.CaptureTarget3,
                    RenderTextureFormat.ARGB32
                );
                Texture2D texture = new Texture2D(
                    GrimoirePreviewBuildConstants.CaptureTarget,
                    GrimoirePreviewBuildConstants.CaptureTarget2,
                    TextureFormat.RGB24,
                    false
                );
                RenderTexture previous = RenderTexture.active;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(
                    new Rect(
                        0,
                        0,
                        GrimoirePreviewBuildConstants.CaptureTarget,
                        GrimoirePreviewBuildConstants.CaptureTarget2
                    ),
                    0,
                    0
                );
                texture.Apply();
                File.WriteAllBytes(
                    Path.Combine(output, name),
                    texture.EncodeToPNG()
                );
                RenderTexture.active = previous;
                camera.targetTexture = null;
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(target);
            }
        }
    }
}
