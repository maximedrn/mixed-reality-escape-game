namespace Project.Editor
{
    using System;
    using System.IO;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.UI;
    using static Project.Core.Configuration.TextId;
    using static Project.Editor.Constants.GrimoireAnimationValidationConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Exercises the real runtime page capture and curl in Editor Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class GrimoireAnimationValidation
    {
        private static double _start;
        private static double _clicked;
        private static int _stage;
        private static Vector3 _initialPosition;
        private static Quaternion _initialRotation;

        /// <summary>
        /// Initializes static members of the
        /// <see cref="GrimoireAnimationValidation"/> class.Initializes shared
        /// grimoire animation validation state.
        /// </summary>
        static GrimoireAnimationValidation() =>
            EditorApplication.playModeStateChanged += OnPlayState;

        /// <summary>
        /// Executes the grimoire animation validation workflow.
        /// </summary>
        public static void Run()
        {
            string folder = Directory
                .GetDirectories(AssetsLocalRoomPreview, ScanSpace)
                .OrderByDescending(path => path, StringComparer.Ordinal)
                .First();
            EditorSceneManager.OpenScene(
                Path.Combine(folder, SalonUnity)
                    .Replace(
                        ConfigurationProtocol.WindowsPathSeparator,
                        ConfigurationProtocol.AssetPathSeparator
                    )
            );
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Handles play state.</summary>
        /// <param name="state">The state.</param>
        private static void OnPlayState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _start = EditorApplication.timeSinceStartup;
                _stage = 0;
                EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                int result = SessionState.GetInt(Running + Result, 1);
                SessionState.EraseBool(Running);
                EditorApplication.Exit(result);
            }
        }

        /// <summary>
        /// Advances the grimoire animation validation by one update.
        /// </summary>
        private static void Tick()
        {
            try
            {
                double now = EditorApplication.timeSinceStartup;
                if (now - _start > TickValue)
                {
                    throw new TimeoutException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_Timeout
                        )
                    );
                }

                GrimoireController controller =
                    Object.FindFirstObjectByType<GrimoireController>();
                GrimoireProp prop =
                    Object.FindFirstObjectByType<GrimoireProp>();
                GrimoireView view = Object
                    .FindObjectsByType<GrimoireView>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None
                    )
                    .FirstOrDefault(candidate => candidate.name == Grimoire);
                Camera camera = Camera.main;
                if (!controller || !prop || !view || !camera)
                {
                    return;
                }

                if (_stage == 0 && now - _start > 1)
                {
                    _initialPosition = camera.transform.position;
                    _initialRotation = camera.transform.rotation;
                    Transform anchor = prop.PageAnchor;
                    camera.transform.position =
                        anchor.position
                        - (anchor.forward * TickPosition)
                        + (Vector3.up * TickPosition2);
                    camera.transform.rotation = Quaternion.LookRotation(
                        anchor.position - camera.transform.position,
                        Vector3.up
                    );
                    Click(view, Jouer);
                    if (!prop.IsTurningPage)
                    {
                        throw new InvalidOperationException(
                            GameConfiguration.Text(
                                Editor_GrimoireValidation_ForwardAnimation
                            )
                        );
                    }

                    _clicked = EditorApplication.timeSinceStartup;
                    _stage = 1;
                    return;
                }

                AdvancePageValidation(now, controller, prop, view, camera);

                CheckPausePlacement(now, controller, prop, camera);

                CheckOutsideResume(now, controller, camera);

                if (_stage == TickStage8 && now - _clicked > TickValue6)
                {
                    if (!controller.CanResume)
                    {
                        throw new InvalidOperationException(
                            GameConfiguration.Text(
                                Editor_GrimoireValidation_ReturningResume
                            )
                        );
                    }

                    controller.Resume();
                    _clicked = EditorApplication.timeSinceStartup;
                    _stage = TickStage9;
                }

                CheckRestoredGame(now, controller, prop);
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
                Debug.LogException(exception);
                Finish(1);
            }
        }

        /// <summary>Computes click.</summary>
        /// <param name="view">The view.</param>
        /// <param name="label">The label.</param>
        private static void Click(GrimoireView view, string label)
        {
            Button button = view.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(b =>
                    b.name
                        == GrimoireAnimationValidationConstants.Button + label
                    && b.gameObject.activeInHierarchy
                );
            if (!button || !button.interactable)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        Editor_GrimoireValidation_ButtonMissing
                    ) + label
                );
            }

            button.onClick.Invoke();
        }

        /// <summary>Saves face.</summary>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="name">The name associated with the entry.</param>
        private static void SaveFace(RenderTexture target, string name)
        {
            if (!target)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        Editor_GrimoireValidation_FaceMissing
                    )
                );
            }

            Texture2D image = new Texture2D(
                target.width,
                target.height,
                TextureFormat.RGB24,
                false
            );
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(
                Path.GetFullPath(ArtifactsUiConcepts + name),
                image.EncodeToPNG()
            );
            RenderTexture.active = previous;
            Object.Destroy(image);
        }

        /// <summary>Captures.</summary>
        /// <param name="camera">The camera.</param>
        /// <param name="name">The name associated with the entry.</param>
        private static void Capture(Camera camera, string name)
        {
            RenderTexture target = new RenderTexture(
                CaptureTarget,
                CaptureTarget2,
                CaptureTarget3,
                RenderTextureFormat.ARGB32
            );
            Texture2D image = new Texture2D(
                CaptureTarget,
                CaptureTarget2,
                TextureFormat.RGB24,
                false
            );
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(
                new Rect(0, 0, CaptureTarget, CaptureTarget2),
                0,
                0
            );
            image.Apply();
            File.WriteAllBytes(
                Path.GetFullPath(ArtifactsUiConcepts + name),
                image.EncodeToPNG()
            );
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.Destroy(image);
            Object.Destroy(target);
        }

        /// <summary>Finishes.</summary>
        /// <param name="result">The result.</param>
        private static void Finish(int result)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Running);
            EditorApplication.Exit(result);
        }

        /// <summary>
        /// Captures forward and reverse page turns and advances the preparation
        /// stages.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="controller">The controller.</param>
        /// <param name="prop">The prop.</param>
        /// <param name="view">The view.</param>
        /// <param name="camera">The camera.</param>
        private static void AdvancePageValidation(
            double now,
            GrimoireController controller,
            GrimoireProp prop,
            GrimoireView view,
            Camera camera
        )
        {
            if (
                _stage == 1
                && prop.IsTurningPage
                && prop.TurnProgress > TickValue2
            )
            {
                Capture(camera, GrimoireTurnFrontPng);
                _stage = TickStage;
            }

            if (
                _stage == TickStage
                && prop.IsTurningPage
                && prop.TurnProgress > TickValue3
            )
            {
                Capture(camera, GrimoireTurnBackPng);
                _stage = TickStage2;
            }

            CheckForwardTurn(now, controller, prop, view);

            if (
                _stage == TickStage3
                && prop.IsTurningPage
                && prop.TurnProgress > TickValue5
            )
            {
                Capture(camera, GrimoireTurnReversePng);
                _stage = TickStage4;
            }

            if (_stage == TickStage4 && now - _clicked > TickValue4)
            {
                if (controller.Page != GrimoirePage.Home)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_ReverseNavigation
                        )
                    );
                }

                Click(view, Jouer);
                _clicked = EditorApplication.timeSinceStartup;
                _stage = TickStage5;
            }

            if (_stage == TickStage5 && now - _clicked > TickValue4)
            {
                Click(view, Demarrer);
                _clicked = EditorApplication.timeSinceStartup;
                _stage = TickStage6;
            }
        }

        /// <summary>
        /// Checks the forward page turn and captures the faces before
        /// returning.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="controller">The controller.</param>
        /// <param name="prop">The prop.</param>
        /// <param name="view">The view.</param>
        private static void CheckForwardTurn(
            double now,
            GrimoireController controller,
            GrimoireProp prop,
            GrimoireView view
        )
        {
            if (_stage == TickStage2 && now - _clicked > TickValue4)
            {
                if (controller.Page != GrimoirePage.Preparation)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_ForwardNavigation
                        )
                    );
                }

                MeshRenderer leaf = prop.GetComponentsInChildren<MeshRenderer>(
                        true
                    )
                    .First(renderer => renderer.name == FlexibleParchment);
                MaterialPropertyBlock material = new MaterialPropertyBlock();
                leaf.GetPropertyBlock(material);
                SaveFace(
                    material.GetTexture(Front) as RenderTexture,
                    GrimoirePageFaceFrontPng
                );
                SaveFace(
                    material.GetTexture(Back) as RenderTexture,
                    GrimoirePageFaceBackPng
                );
                Click(view, Retour);
                if (!prop.IsTurningPage)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_ReverseAnimation
                        )
                    );
                }

                _clicked = EditorApplication.timeSinceStartup;
                _stage = TickStage3;
            }
        }

        /// <summary>
        /// Validates the pause lectern after the game begins.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="controller">The controller.</param>
        /// <param name="prop">The prop.</param>
        /// <param name="camera">The camera.</param>
        private static void CheckPausePlacement(
            double now,
            GrimoireController controller,
            GrimoireProp prop,
            Camera camera
        )
        {
            if (_stage == TickStage6 && now - _clicked > TickValue4)
            {
                if (
                    controller.State != Project.Core.GameState.Playing
                    || prop.BookVisible
                    || prop.StandVisible
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_LecternDissolve
                        )
                    );
                }

                camera.transform.SetPositionAndRotation(
                    _initialPosition,
                    _initialRotation
                );
                controller.Pause();
                if (
                    controller.State != Project.Core.GameState.Paused
                    || !prop.BookVisible
                    || !prop.StandVisible
                    || !controller.CanResume
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_PausePlacement
                        )
                    );
                }

                camera.transform.rotation = Quaternion.LookRotation(
                    prop.PageAnchor.position - camera.transform.position,
                    Vector3.up
                );
                Capture(camera, GrimoirePauseSummonedPng);
                camera.transform.position =
                    _initialPosition + (Vector3.right * TickPosition3);
                _clicked = EditorApplication.timeSinceStartup;
                _stage = TickStage7;
            }
        }

        /// <summary>
        /// Verifies that resuming outside the pause zone is rejected.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="controller">The controller.</param>
        /// <param name="camera">The camera.</param>
        private static void CheckOutsideResume(
            double now,
            GrimoireController controller,
            Camera camera
        )
        {
            if (_stage == TickStage7 && now - _clicked > TickValue6)
            {
                controller.Resume();
                if (
                    controller.CanResume
                    || controller.State != Project.Core.GameState.Paused
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_OutsideResume
                        )
                    );
                }

                Capture(camera, GrimoirePauseOutsidePng);
                camera.transform.SetPositionAndRotation(
                    _initialPosition,
                    _initialRotation
                );
                _clicked = EditorApplication.timeSinceStartup;
                _stage = TickStage8;
            }
        }

        /// <summary>
        /// Verifies the restored game after the player returns to the pause
        /// zone.
        /// </summary>
        /// <param name="now">The now.</param>
        /// <param name="controller">The controller.</param>
        /// <param name="prop">The prop.</param>
        private static void CheckRestoredGame(
            double now,
            GrimoireController controller,
            GrimoireProp prop
        )
        {
            if (_stage == TickStage9 && now - _clicked > TickValue4)
            {
                if (
                    controller.State != Project.Core.GameState.Playing
                    || prop.BookVisible
                    || prop.StandVisible
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            Editor_GrimoireValidation_ResumeDissolve
                        )
                    );
                }

                Debug.Log(
                    GameConfiguration.Text(Editor_GrimoireValidation_Passed)
                );
                Finish(0);
            }
        }
    }
}
