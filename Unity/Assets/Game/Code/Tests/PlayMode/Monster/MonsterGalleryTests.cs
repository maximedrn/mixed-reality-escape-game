#if UNITY_EDITOR
namespace Project.Tests.PlayMode
{
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using NUnit.Framework;
    using Project.Core.Configuration;
    using Project.Interface;
    using Project.Monster;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;

    /// <summary>
    /// Exercise the saved gallery scenes through their real UI.
    /// </summary>
    public sealed class MonsterGalleryTests
    {
        private const float StepSeconds = 1f / 45f;
        private const int LoadingFrames = 2400;
        private const int PlaybackFrames = 1500;
        private const float PivotTolerance = .2f;
        private const float FullPhase = .97f;

        /// <summary>Verify each clip, prop, loop and viewer lifetime.</summary>
        /// <returns>Frames through all saved actions.</returns>
        [UnityTest]
        public IEnumerator VisitsEveryAction()
        {
            float previous = Time.captureDeltaTime;
            AnimationGalleryViewer viewer = null;
            List<string> failures = new();
            try
            {
                Time.captureDeltaTime = StepSeconds;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                    MonsterGallery.Path(0),
                    new LoadSceneParameters(LoadSceneMode.Single)
                );
                yield return null;
                viewer = Object.FindFirstObjectByType<AnimationGalleryViewer>();
                Assert.IsTrue(viewer);
                RuntimeAnimatorController controller = Object
                    .FindFirstObjectByType<MonsterAnimation>()
                    .GetComponentInChildren<Animator>(true)
                    .runtimeAnimatorController;
                CollectionAssert.AreEquivalent(
                    controller
                        .animationClips.Select(clip => clip.name)
                        .Distinct(),
                    Enumerable
                        .Range(0, MonsterGallery.Count)
                        .Select(MonsterGallery.Clip)
                );

                for (int i = 0; i < MonsterGallery.Count; ++i)
                {
                    if (i > 0)
                    {
                        yield return Change(viewer, true, i);
                    }

                    yield return Play(i, failures);
                }

                yield return Change(viewer, true, 0);
                yield return Change(viewer, false, MonsterGallery.Count - 1);
                Assert.IsEmpty(failures, string.Join(", ", failures));
            }
            finally
            {
                Time.captureDeltaTime = previous;
                if (viewer)
                {
                    Object.Destroy(viewer.gameObject);
                }

                AnimationGalleryScene[] scenes =
                    Object.FindObjectsByType<AnimationGalleryScene>(
                        FindObjectsSortMode.None
                    );
                foreach (AnimationGalleryScene scene in scenes)
                {
                    Object.Destroy(scene.gameObject);
                }
            }
        }

        /// <summary>
        /// Visit a neighbor and check the single shared camera.
        /// </summary>
        /// <param name="viewer">Initial viewer.</param>
        /// <param name="next">Direction.</param>
        /// <param name="index">Expected action.</param>
        /// <returns>Frames until arrival.</returns>
        private static IEnumerator Change(
            AnimationGalleryViewer viewer,
            bool next,
            int index
        )
        {
            viewer.Step(next);
            string path = MonsterGallery.Path(index);
            for (
                int i = 0;
                i < LoadingFrames && SceneManager.GetActiveScene().path != path;
                ++i
            )
            {
                yield return null;
            }

            yield return null;
            yield return null;
            Assert.AreEqual(path, SceneManager.GetActiveScene().path);
            Assert.AreSame(
                viewer,
                Object
                    .FindObjectsByType<AnimationGalleryViewer>(
                        FindObjectsSortMode.None
                    )
                    .Single()
            );
            Assert.AreEqual(1, Camera.allCamerasCount);
        }

        /// <summary>
        /// Check the actual recorded state and the physical prop.
        /// </summary>
        /// <param name="index">Expected action.</param>
        /// <param name="failures">Actions missing their end pose.</param>
        /// <returns>Frames through one cycle.</returns>
        private static IEnumerator Play(int index, List<string> failures)
        {
            string clip = MonsterGallery.Clip(index);
            int hash = Animator.StringToHash(clip);
            MonsterAnimation motion = Object
                .FindObjectsByType<MonsterAnimation>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                )
                .Single();
            Assert.IsFalse(motion.GetComponent<MonsterBrain>().enabled, clip);
            Transform actor = motion.transform;
            Animator animator = actor.GetComponentInChildren<Animator>(true);
            MonsterOpening opening =
                actor.parent.GetComponentInChildren<MonsterOpening>(true);
            float peak = 0f;
            float start = actor.localPosition.z;
            float end = start;
            float yaw = 0f;
            bool loop = false;
            bool moved = false;
            bool reset = false;
            Vector3 initial = opening
                ? opening.transform.position
                : Vector3.zero;
            for (int frame = 0; frame < PlaybackFrames; ++frame)
            {
                yield return null;
                if (!animator.isInitialized)
                {
                    continue;
                }

                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(
                    0
                );
                if (state.shortNameHash != hash)
                {
                    continue;
                }

                float phase = state.normalizedTime;
                if (phase < peak && peak >= FullPhase)
                {
                    loop = true;
                    break;
                }

                peak = Mathf.Max(peak, phase);
                end = actor.localPosition.z;
                yaw = Mathf.DeltaAngle(0f, actor.localEulerAngles.y);
                if (opening)
                {
                    reset = Completed(opening);
                    moved |=
                        Vector3.Distance(initial, opening.transform.position)
                        > .05f;
                }
            }

            Debug.Log(
                $"Gallery {clip} phase={peak:F3} loop={loop} yaw={yaw:F1} "
                    + $"z={start:F2}/{end:F2} prop={moved}/{reset} "
                    + $"joint={motion.BlockedJoint}"
            );
            if (!loop || !Verified(opening, moved, reset))
            {
                failures.Add(clip);
            }

            CheckTravel(index, start, end, yaw);
        }

        /// <summary>Check the hinge state at release.</summary>
        /// <param name="opening">Articulated prop, if present.</param>
        /// <returns>Whether the prop reached a terminal pose.</returns>
        private static bool Completed(MonsterOpening opening) =>
            opening && (opening.Inspected || opening.Opened);

        /// <summary>Only articulated scenes need a panel movement.</summary>
        /// <param name="opening">Articulated prop, if present.</param>
        /// <param name="moved">The handle moved.</param>
        /// <param name="reset">The interaction completed.</param>
        /// <returns>Whether the handle reached its destination.</returns>
        private static bool Verified(
            MonsterOpening opening,
            bool moved,
            bool reset
        ) => !opening || (moved && reset);

        /// <summary>Check signed root movement at the last frame.</summary>
        /// <param name="index">Selected action.</param>
        /// <param name="start">Starting depth.</param>
        /// <param name="end">Ending depth.</param>
        /// <param name="yaw">Signed turn in degrees.</param>
        private static void CheckTravel(
            int index,
            float start,
            float end,
            float yaw
        )
        {
            TextId id = MonsterGallery.Label(index);
            string clip = MonsterGallery.Clip(index);
            if (id is TextId.Gallery_TurnLeft or TextId.Gallery_TurnRight)
            {
                float angle = GameConfiguration.Float(
                    SettingId.Monster_Animation_TurnDegrees
                );
                float desired = id == TextId.Gallery_TurnLeft ? -angle : angle;
                Assert.AreEqual(desired, yaw, PivotTolerance, clip);
            }

            if (id == TextId.Gallery_DoorWalk)
            {
                Assert.Less(start, 0f, clip);
                Assert.Greater(end, 0f, clip);
            }
        }
    }
}
#endif
