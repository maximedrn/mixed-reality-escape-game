#if UNITY_EDITOR
namespace Project.Tests.PlayMode
{
    using System;
    using System.Collections;
    using System.Linq;
    using System.Reflection;
    using NUnit.Framework;
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Interface;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    using Object = UnityEngine.Object;

    /// <summary>Exercises the installed physical keys and grimoire.</summary>
    public sealed class SalonEscapeTests
    {
        /// <summary>Tests the hands on isolated physical props.</summary>
        /// <returns>Frames through contact and handoff.</returns>
        [UnityTest]
        public IEnumerator HandsPushAndPassObjects()
        {
            CheckPinchTolerance();
            yield return CheckTwoHandTurn();
            yield return CheckHandPush();
            yield return CheckRecallOfHeldBody();
        }

        /// <summary>
        /// Solves the real book shelf and deposits the required keys.
        /// </summary>
        /// <returns>
        /// Simulation frames through the complete victory gate.
        /// </returns>
        [UnityTest]
        public IEnumerator OpensOnlyAfterDepositingTheInstalledKeys()
        {
            string path = PrivateSalon();
            DesktopRoomInput.RequestLaunch();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                path,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
            yield return null;
            GrimoireController grimoire =
                Object.FindFirstObjectByType<GrimoireController>();
            SalonEscape escape = Object.FindFirstObjectByType<SalonEscape>();
            Assert.That(escape, Is.Not.Null);
            Assert.That(
                Read<DesktopRoomInput>(grimoire, "_desktop"),
                Is.Not.Null
            );
            Assert.That(Read<SalonProgress>(escape, "_progress"), Is.Null);
            EscapeMechanism[] beforeRun = Read<EscapeMechanism[]>(
                escape,
                "_stations"
            );
            Assert.That(
                beforeRun.All(station => !station.Key.gameObject.activeSelf),
                Is.True
            );
            GrimoireProp prop = Read<GrimoireProp>(grimoire, "_prop");
            Transform volume = Read<Transform>(prop, "_book");
            Vector3 volumePosition = volume.position;
            yield return StartFromBook(grimoire, prop);
            yield return CheckStationBooks(grimoire, escape);
            yield return CheckRoomFeedback();
            yield return CheckLaserReach();
            yield return CheckOpenHandRelease();
            yield return CheckHeldObstruction();
            yield return CheckMassTransfer();

            Assert.That(RenderSettings.sun, Is.Not.Null);
            Assert.That(
                RenderSettings.sun.type,
                Is.EqualTo(LightType.Directional)
            );
            bool cullsShadows = RenderSettings
                .sun
                .useViewFrustumForShadowCasterCull;
            Assert.That(cullsShadows, Is.False);
            Assert.That(escape.Total, Is.EqualTo(4));
            Assert.That(escape.Solved, Is.Zero);
            PuzzleControl handle = Read<PuzzleControl>(escape, "_handle");
            Assert.That(handle.Accepts(true), Is.False);
            grimoire.ToggleHint();
            Assert.That(
                Read<GrimoirePage>(grimoire, "_page"),
                Is.EqualTo(GrimoirePage.Journal)
            );
            Assert.That(Read<Transform>(prop, "_book"), Is.SameAs(volume));
            Assert.That(
                Vector3.Distance(volume.position, volumePosition),
                Is.LessThan(.001f)
            );
            Assert.That(
                Read<GrimoireView>(grimoire, "_hudView").gameObject.activeSelf,
                Is.False
            );
            GrimoireView view = Read<GrimoireView>(grimoire, "_view");
            RawImage engraving =
                view.CurrentPage.GetComponentInChildren<RawImage>();
            Assert.That(engraving.texture, Is.Not.Null);
            Assert.That(
                engraving.material.shader.name,
                Is.EqualTo("Tohannic/GUI/Engraving Ink")
            );
            Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));
            yield return CloseJournalAtDistance(grimoire, view.CurrentPage);
            Assert.That(
                Read<GrimoirePage>(grimoire, "_page"),
                Is.EqualTo(GrimoirePage.Hud)
            );

            yield return CheckRunActions(grimoire, prop);

            BookCabinet cabinet = escape.GetComponentInChildren<BookCabinet>();
            if (cabinet)
            {
                Assert.That(
                    Read<PuzzlePiece[]>(cabinet, "_otherVolumes").Length,
                    Is.GreaterThan(
                        Read<PuzzlePiece[]>(cabinet, "_books").Length
                    )
                );
                yield return CheckCabinet(cabinet);
                Assert.That(cabinet.Solved, Is.True);
                Assert.That(cabinet.Key.gameObject.activeSelf, Is.True);
            }

            EscapeMechanism[] stations = Read<EscapeMechanism[]>(
                escape,
                "_stations"
            );
            yield return SceneMechanismChecks.Solve(escape);
            Transform[] slots = Read<Transform[]>(escape, "_slots");
            for (int i = 0; i < stations.Length; i++)
            {
                EscapeMechanism station = stations[i];
                Assert.That(station.Solved, Is.True, station.Title);
                yield return null;
                if (i == stations.Length - 1)
                {
                    Assert.That(handle.Accepts(true), Is.False);
                }

                int slot = slots.Length - i - 1;
                float align = EscapeMechanicConstants.KeyAlignDuration;
                if (i == 0)
                {
                    DoorLockTarget target = slots[slot]
                        .parent.GetComponentsInChildren<DoorLockTarget>()
                        .Single(lockTarget =>
                            Read<int>(lockTarget, "_slot") == slot
                        );
                    Vector3 approach = slots[slot]
                        .TransformPoint(
                            Vector3.back * EscapeMechanicConstants.KeyApproach
                        );
                    station.Key.Body.useGravity = false;
                    station.Key.LocateAt(
                        approach - slots[slot].forward,
                        slots[slot].rotation
                    );
                    Assert.That(target.CanAccept(station.Key.Body), Is.True);
                    target.SetAimed(true);
                    Assert.That(
                        target.GetComponent<ItemGrabOutline>(),
                        Is.Not.Null
                    );
                    target.SetAimed(false);
                    target.Place(station.Key.Body);
                    Assert.That(target.CanAccept(station.Key.Body), Is.False);
                    align =
                        1f
                        / GameConfiguration.Float(
                            SettingId.Ui_Hands_LaserReelSpeed
                        );
                }
                else
                {
                    Place(station.Key, slots[slot]);
                }

                yield return null;
                yield return new WaitForSeconds(
                    align + EscapeMechanicConstants.KeyGlideDuration
                );
                yield return null;
            }

            Assert.That(handle.Accepts(true), Is.True);
            Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));
            object hand = new();
            Vector3 from = handle.transform.position;
            Assert.That(handle.Begin(hand, from), Is.True);
            handle.Slide(from - handle.transform.parent.parent.forward);
            handle.Release(hand);
            yield return null;
            yield return null;
            Assert.That(grimoire.State, Is.EqualTo(GameState.Won));

            grimoire.StartGame();
            Assert.That(escape.Solved, Is.Zero);
            Assert.That(handle.Accepts(true), Is.False);
            Assert.That(
                stations.All(station => !station.Key.gameObject.activeSelf),
                Is.True
            );
            CheckInjury(grimoire);
        }

        /// <summary>
        /// Exercises the pause gesture, boundary and book actions.
        /// </summary>
        /// <param name="grimoire">The active session controller.</param>
        /// <param name="prop">The book that animates the pages.</param>
        /// <returns>Time through hand presses and page changes.</returns>
        private static IEnumerator CheckRunActions(
            GrimoireController grimoire,
            GrimoireProp prop
        )
        {
            GrimoireView view = Read<GrimoireView>(grimoire, "_view");
            const BindingFlags Methods =
                BindingFlags.Instance | BindingFlags.NonPublic;
            Type controllerType = typeof(GrimoireController);
            Type handType = controllerType.Assembly.GetType(
                "Project.Interface.DesktopHand",
                true
            );
            object primary = Activator.CreateInstance(handType, true);
            object secondary = Activator.CreateInstance(handType, true);
            handType
                .GetMethod("Sample", Methods)
                .Invoke(
                    secondary,
                    new object[]
                    {
                        Pose.identity,
                        HandGesture.PinchMiddle,
                        true,
                    }
                );
            controllerType
                .GetMethod("HandleGameplayGestures", Methods)
                .Invoke(grimoire, new[] { primary, secondary, (object)false });
            Assert.That(grimoire.State, Is.EqualTo(GameState.Paused));
            Assert.That(MenuControl(view, TextId.Menu_Quit), Is.Not.Null);
            Assert.That(grimoire.CanResume, Is.True);
            MethodInfo headMethod = controllerType.GetMethod("Head", Methods);
            Transform head = (Transform)headMethod.Invoke(grimoire, null);
            Vector3 position = head.position;
            try
            {
                head.position +=
                    Vector3.right
                    * (
                        GameConfiguration.Float(SettingId.Ui_PauseZone_Radius)
                        * 2f
                    );
                Assert.That(grimoire.CanResume, Is.False);
                grimoire.Resume();
                Assert.That(grimoire.State, Is.EqualTo(GameState.Paused));
            }
            finally
            {
                head.position = position;
            }

            Assert.That(view.gameObject.activeSelf, Is.True);
            Assert.That(grimoire.State, Is.EqualTo(GameState.Paused));
            Assert.That(
                view.CurrentPage.GetComponentsInChildren<Button>(),
                Has.Length.EqualTo(4)
            );
            yield return PressWithRay(
                grimoire,
                view.CurrentPage,
                MenuControl(view, TextId.Pause_Restart)
            );
            yield return new WaitUntil(() => !prop.IsTurningPage);
            Assert.That(
                Read<GrimoirePage>(grimoire, "_page"),
                Is.EqualTo(GrimoirePage.ConfirmRestart)
            );
            yield return PressWithRay(
                grimoire,
                view.CurrentPage,
                MenuControl(view, TextId.Confirm_Accept)
            );
            Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));
            Assert.That(Read<int>(grimoire, "_revealedHints"), Is.Zero);
        }

        /// <summary>Checks the three-hit defeat and camera effects.</summary>
        /// <param name="grimoire">A freshly restarted Salon session.</param>
        private static void CheckInjury(GrimoireController grimoire)
        {
            const BindingFlags Runtime =
                BindingFlags.Instance | BindingFlags.NonPublic;
            MonsterSessionBridge bridge =
                grimoire.GetComponent<MonsterSessionBridge>();
            PlayerConditionView view =
                grimoire.GetComponent<PlayerConditionView>();
            MonsterProximityAudio audio =
                grimoire.GetComponent<MonsterProximityAudio>();
            Assert.That(view, Is.Not.Null);
            Assert.That(audio, Is.Not.Null);
            Assert.That(Read<AudioClip>(audio, "_clip"), Is.Not.Null);
            PlayerInjuryEffect injury = Read<PlayerInjuryEffect>(
                view,
                "_effect"
            );
            Assert.That(injury, Is.Not.Null);
            typeof(MonsterSessionBridge)
                .GetMethod("StartMonster", Runtime)
                .Invoke(bridge, new object[] { Difficulty.Normal });
            Assert.That(Read<int>(bridge, "_hearts"), Is.EqualTo(3));
            Assert.That(injury.enabled, Is.False);

            MethodInfo sample = typeof(MonsterProximityAudio).GetMethod(
                "Sample",
                Runtime
            );
            Vector3 near = Vector3.right;
            Vector3 far = Vector3.right * 5f;
            sample.Invoke(audio, new object[] { Vector3.zero, far });
            Assert.That(Read<bool>(audio, "_inside"), Is.False);
            typeof(MonsterProximityAudio)
                .GetField("_nextSample", Runtime)
                .SetValue(audio, 0f);
            sample.Invoke(audio, new object[] { Vector3.zero, near });
            Assert.That(Read<bool>(audio, "_inside"), Is.True);
            Assert.That(Read<AudioSource>(audio, "_source"), Is.Not.Null);

            MethodInfo hit = typeof(MonsterSessionBridge).GetMethod(
                "OnHit",
                Runtime
            );
            hit.Invoke(bridge, null);
            Assert.That(Read<int>(bridge, "_hearts"), Is.EqualTo(2));
            Assert.That(injury.enabled, Is.True);
            Assert.That(Read<bool>(injury, "_critical"), Is.False);
            Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));

            hit.Invoke(bridge, null);
            Assert.That(Read<int>(bridge, "_hearts"), Is.EqualTo(1));
            Assert.That(injury.enabled, Is.True);
            Assert.That(Read<bool>(injury, "_critical"), Is.True);
            Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));

            hit.Invoke(bridge, null);
            Assert.That(Read<int>(bridge, "_hearts"), Is.Zero);
            Assert.That(injury.enabled, Is.False);
            Assert.That(Read<bool>(audio, "_inside"), Is.False);
            Assert.That(grimoire.State, Is.EqualTo(GameState.Lost));
            Assert.That(
                Read<GrimoireDeathOverlay>(
                    grimoire,
                    "_deathOverlay"
                ).gameObject.activeSelf,
                Is.True
            );
        }

        /// <summary>
        /// Finds the locally baked private room when available.
        /// </summary>
        /// <returns>The scene asset path.</returns>
        private static string PrivateSalon()
        {
            string[] folders = { "Assets/_LocalRoomPreview" };
            string path = AssetDatabase.IsValidFolder(folders[0])
                ? AssetDatabase
                    .FindAssets("t:Scene", folders)
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(candidate =>
                        candidate.EndsWith(
                            "_ScanSpace/Salon.unity",
                            StringComparison.Ordinal
                        )
                    )
                : null;
            if (string.IsNullOrEmpty(path))
            {
                Assert.Ignore("The private calibrated Salon is unavailable.");
            }

            return path;
        }

        /// <summary>
        /// Checks that each station book opens on its own support.
        /// </summary>
        /// <param name="grimoire">The session that owns the books.</param>
        /// <param name="escape">Current set of puzzle stations.</param>
        /// <returns>Time through each physical cover opening.</returns>
        private static IEnumerator CheckStationBooks(
            GrimoireController grimoire,
            SalonEscape escape
        )
        {
            Assert.That(
                Read<PuzzleFolio[]>(grimoire, "_folios").Length,
                Is.EqualTo(escape.Total)
            );
            foreach (
                PuzzleFolio folio in Read<PuzzleFolio[]>(grimoire, "_folios")
            )
            {
                GrimoireView view =
                    folio.GetComponentInChildren<GrimoireView>();
                Vector3 anchored = folio.transform.position;
                EscapeMechanism station = Read<EscapeMechanism>(
                    folio,
                    "_station"
                );
                Assert.That(view.gameObject.activeInHierarchy, Is.True);
                Assert.That(MenuControl(view, TextId.Pause_Restart), Is.Null);
                string closeLabel = GameConfiguration.Text(
                    TextId.Escape_CloseFolio
                );
                Assert.That(
                    view.CurrentPage.GetComponentsInChildren<Button>()
                        .Any(button =>
                            button.name.EndsWith(
                                closeLabel,
                                StringComparison.Ordinal
                            )
                        ),
                    Is.False
                );
                Assert.That(
                    view.CurrentPage.GetComponentInChildren<RawImage>(),
                    Is.Not.Null
                );
                if (station is AlchemyLab lab)
                {
                    GrimoireProp book =
                        folio.GetComponentInChildren<GrimoireProp>();
                    Transform volume = Read<Transform>(book, "_book");
                    BoxCollider bookContact =
                        volume.GetComponent<BoxCollider>();
                    Assert.That(bookContact, Is.Not.Null);
                    Assert.That(bookContact.isTrigger, Is.False);
                    Assert.That(bookContact.attachedRigidbody, Is.Null);
                    float bottom = volume
                        .GetComponentsInChildren<MeshRenderer>()
                        .Where(renderer => renderer.enabled)
                        .Min(renderer => renderer.bounds.min.y);
                    BoxCollider table = Physics
                        .RaycastAll(
                            folio.transform.position + (Vector3.up * .02f),
                            Vector3.down,
                            .1f
                        )
                        .Select(hit => hit.collider)
                        .OfType<BoxCollider>()
                        .First(box =>
                            box.name.StartsWith(
                                "Table",
                                StringComparison.OrdinalIgnoreCase
                            )
                        );
                    Assert.That(
                        bottom,
                        Is.EqualTo(table.bounds.max.y).Within(.002f)
                    );
                    Assert.That(
                        Read<Transform>(book, "_stand").gameObject.activeSelf,
                        Is.False
                    );

                    Transform rim = Read<Transform>(lab, "_cauldron");
                    Collider pot = rim.GetComponentInParent<Collider>();
                    Assert.That(pot, Is.Not.Null);
                    Assert.That(pot.attachedRigidbody, Is.Null);
                    Assert.That(pot.GetComponent<ObjectGrip>(), Is.Null);

                    Light candle = lab.GetComponentInChildren<Light>();
                    Assert.That(candle, Is.Not.Null);
                    float roomPower = GameConfiguration.Float(
                        SettingId.Decor_CandlePower
                    );
                    Assert.That(candle.intensity, Is.LessThan(roomPower * .5f));
                    RawImage[] figures =
                        view.CurrentPage.GetComponentsInChildren<RawImage>();
                    Assert.That(figures.Length, Is.GreaterThanOrEqualTo(3));
                }

                if (!string.IsNullOrEmpty(station.JournalClues))
                {
                    string nextLabel = GameConfiguration.Text(
                        TextId.Escape_Next
                    );
                    Button next = view
                        .CurrentPage.GetComponentsInChildren<Button>()
                        .Single(button =>
                            button.name.EndsWith(
                                nextLabel,
                                StringComparison.Ordinal
                            )
                        );
                    RectTransform instructions = view.CurrentPage;
                    yield return PressWithRay(grimoire, instructions, next);
                    GrimoireProp prop =
                        folio.GetComponentInChildren<GrimoireProp>();
                    yield return new WaitUntil(() => !prop.IsTurningPage);
                    Assert.That(view.CurrentPage, Is.Not.SameAs(instructions));
                }

                Assert.That(folio.transform.position, Is.EqualTo(anchored));
                Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));
            }
        }

        /// <summary>Checks that a remote pinch keeps its target.</summary>
        /// <param name="grimoire">The running session interface.</param>
        /// <param name="page">The actual journal page and its buttons.</param>
        /// <returns>Time through the pinch dwell.</returns>
        private static IEnumerator CloseJournalAtDistance(
            GrimoireController grimoire,
            RectTransform page
        )
        {
            Button close = page.GetComponentsInChildren<Button>()
                .Single(button =>
                    button.name.Contains(
                        GameConfiguration.Text(TextId.Escape_CloseFolio)
                    )
                );
            yield return PressWithRay(grimoire, page, close);
        }

        /// <summary>
        /// Checks tolerance, release and competing fingertips.
        /// </summary>
        private static void CheckPinchTolerance()
        {
            float entry = GameConfiguration.Float(
                SettingId.Ui_Hands_BookPinchGap
            );
            float exit = GameConfiguration.Float(
                SettingId.Ui_Hands_BookPinchRelease
            );
            float margin = GameConfiguration.Float(
                SettingId.Ui_Hands_PinchFingerMargin
            );
            float[] other = { .004f, float.PositiveInfinity, .010f };
            Assert.That(
                IndexPinchContact.IsClosed(.031f * .031f, other, entry, margin),
                Is.True
            );
            Assert.That(
                IndexPinchContact.IsClosed(.047f * .047f, other, entry, margin),
                Is.False
            );
            Assert.That(
                IndexPinchContact.IsClosed(.047f * .047f, other, exit, 0f),
                Is.True
            );
            other[0] = .0003f;
            Assert.That(
                IndexPinchContact.IsClosed(.031f * .031f, other, entry, margin),
                Is.False
            );
        }

        /// <summary>Opens, selects and launches entirely by hand ray.</summary>
        /// <param name="grimoire">The running session interface.</param>
        /// <param name="prop">The book that animates its right leaf.</param>
        /// <returns>Time through each remote pinch and page turn.</returns>
        private static IEnumerator StartFromBook(
            GrimoireController grimoire,
            GrimoireProp prop
        )
        {
            GrimoireView view = Read<GrimoireView>(grimoire, "_view");
            yield return PressWithRay(
                grimoire,
                view.CurrentPage,
                MenuControl(view, TextId.Menu_Play),
                preview: true
            );
            yield return new WaitUntil(() => !prop.IsTurningPage);
            Assert.That(
                Read<GrimoirePage>(grimoire, "_page"),
                Is.EqualTo(GrimoirePage.Preparation)
            );
            Assert.That(MenuControl(view, TextId.Menu_Start), Is.Not.Null);
            while (grimoire.SelectedDifficulty != Difficulty.Easy)
            {
                yield return PressWithRay(
                    grimoire,
                    view.CurrentPage,
                    MenuControl(view, TextId.Menu_PreviousDifficulty)
                );
            }

            Assert.That(prop.IsTurningPage, Is.False);
            Assert.That(grimoire.State, Is.EqualTo(GameState.Ready));
            yield return PressWithRay(
                grimoire,
                view.CurrentPage,
                MenuControl(view, TextId.Menu_Start)
            );
            Assert.That(grimoire.State, Is.EqualTo(GameState.Playing));
        }

        /// <summary>Finds a control by its printed label.</summary>
        /// <param name="view">The opening spreads.</param>
        /// <param name="text">Localized label identifying the action.</param>
        /// <returns>The action on the current page, if any.</returns>
        private static Button MenuControl(GrimoireView view, TextId text)
        {
            string label = GameConfiguration.Text(text);
            return view
                .CurrentPage.GetComponentsInChildren<Button>()
                .SingleOrDefault(button =>
                    button.name.EndsWith(label, StringComparison.Ordinal)
                );
        }

        /// <summary>Sends a held laser pinch to a book control.</summary>
        /// <param name="grimoire">The running session interface.</param>
        /// <param name="page">The current target surface.</param>
        /// <param name="button">The control the laser points at.</param>
        /// <param name="preview">Whether to check the actual menu beam.</param>
        /// <returns>Time through the pinch dwell.</returns>
        private static IEnumerator PressWithRay(
            GrimoireController grimoire,
            RectTransform page,
            Button button,
            bool preview = false
        )
        {
            const BindingFlags Methods =
                BindingFlags.Instance | BindingFlags.NonPublic;
            Type pointerType = Field(grimoire, "_menuPointer").FieldType;
            object pointer = Activator.CreateInstance(pointerType, true);
            MethodInfo poll = pointerType.GetMethod("Poll", Methods);
            Type handType = typeof(GrimoireController).Assembly.GetType(
                "Project.Interface.DesktopHand",
                true
            );
            object hand = Activator.CreateInstance(handType, true);
            MethodInfo sample = handType.GetMethod("Sample", Methods);
            Transform head = new GameObject(nameof(PressWithRay)).transform;
            Canvas.ForceUpdateCanvases();
            Vector3 normal = button.transform.forward;
            head.SetPositionAndRotation(
                button.transform.position - (normal * .63f),
                Quaternion.LookRotation(normal)
            );
            Vector3 aim = head.position + (normal * .17f);
            Vector3 moved = aim + (head.right * .24f);

            try
            {
                MeshRenderer face =
                    button.GetComponentInChildren<MeshRenderer>();
                Material resting = face ? face.sharedMaterial : null;
                Send(aim, HandGesture.OpenHand);
                if (face)
                {
                    Assert.That(face.sharedMaterial, Is.Not.SameAs(resting));
                    Assert.That(
                        face.sharedMaterial.IsKeywordEnabled("_EMISSION"),
                        Is.True
                    );
                }

                if (preview)
                {
                    typeof(GrimoireController)
                        .GetMethod(
                            "PreviewBookRay",
                            Methods | BindingFlags.Static
                        )
                        .Invoke(
                            null,
                            new[]
                            {
                                hand,
                                Read<object>(grimoire, "_menuGrab"),
                                pointer,
                            }
                        );
                    Assert.That(
                        Read<LineRenderer>(grimoire, "_mainLaser").enabled,
                        Is.True
                    );
                }

                Send(moved, HandGesture.PinchIndex);
                yield return new WaitForSecondsRealtime(
                    GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
                );
                Send(moved, HandGesture.PinchIndex);
            }
            finally
            {
                poll.Invoke(pointer, new object[] { null, null, null });
                Object.Destroy(head.gameObject);
            }

            void Send(Vector3 tip, HandGesture gesture)
            {
                sample.Invoke(
                    hand,
                    new object[]
                    {
                        new Pose(tip, Quaternion.identity),
                        gesture,
                        false,
                    }
                );
                poll.Invoke(pointer, new[] { hand, page, head });
            }
        }

        /// <summary>
        /// Checks the mounted torch and the room's Foley bank.
        /// </summary>
        /// <returns>Time through a real finger-pad grip.</returns>
        private static IEnumerator CheckRoomFeedback()
        {
            InteractionAudio audio =
                Object.FindFirstObjectByType<InteractionAudio>();
            Assert.That(audio, Is.Not.Null);
            AudioClip[] clips = Read<AudioClip[]>(audio, "_clips");
            Assert.That(clips.Length, Is.EqualTo((int)WorldCue.Count));
            Assert.That(clips.All(clip => clip), Is.True);

            RoomAmbience ambience =
                Object.FindFirstObjectByType<RoomAmbience>();
            Assert.That(ambience, Is.Not.Null);
            yield return null;
            AudioSource score = Read<AudioSource>(ambience, "_score");
            Assert.That(score.clip.samples, Is.Positive);
            Assert.That(score.isPlaying, Is.True);
            Assert.That(
                ambience
                    .GetComponentsInChildren<AudioSource>(true)
                    .Any(voice =>
                        voice.clip && voice.clip.name == "PlayerBreathing"
                    ),
                Is.False
            );
            Assert.That(AudioListener.volume, Is.GreaterThan(0f));

            ObjectGrip[] props = Object.FindObjectsByType<ObjectGrip>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );
            ObjectGrip[] mounted = props
                .Where(prop =>
                    prop.DropsFromMount && prop.GetComponentInChildren<Light>()
                )
                .ToArray();
            Assert.That(mounted, Is.Not.Empty);
            ObjectGrip torch = mounted[0];
            Rigidbody body = torch.GetComponent<Rigidbody>();
            Assert.That(body.isKinematic, Is.True);
            Assert.That(
                torch.GetComponentsInChildren<Light>().Length,
                Is.Positive
            );
            Vector3 home = body.position;
            BoxCollider handle = torch.GetComponent<BoxCollider>();
            HandItemController hand = new();
            hand.SetSide(left: true);
            float span = handle.size.x * handle.transform.lossyScale.x * .5f;
            yield return SceneMechanismChecks.GripFromPads(hand, handle, span);
            Assert.That(hand.Held, Is.SameAs(body));
            Vector3 away = handle.bounds.center + Vector3.up;
            Vector3[] clasped = { away, away, away, away, away };
            Pose wrist = new(handle.bounds.center, handle.transform.rotation);
            Vector3 palmOffset = Read<Vector3>(hand, "_seatOffset");
            hand.Poll(true, HandGesture.Unknown, wrist, away, null, clasped);
            Assert.That(
                Read<Vector3>(hand, "_seatOffset"),
                Is.EqualTo(palmOffset)
            );
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_GripTrackingGrace)
            );
            hand.Poll(true, HandGesture.Unknown, wrist, away, null, clasped);
            Assert.That(hand.Held, Is.SameAs(body));
            hand.Cancel();
            Assert.That(body.isKinematic, Is.False);
            torch.GetComponent<ItemImpactEmitter>().ResetForSession();
            Assert.That(body.isKinematic, Is.True);
            Assert.That(
                Vector3.Distance(body.position, home),
                Is.LessThan(.001f)
            );
            BoxCollider[] candles = Object
                .FindObjectsByType<BoxCollider>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None
                )
                .Where(shape => shape.name == "Candle")
                .ToArray();
            Assert.That(candles, Is.Not.Empty);
            foreach (BoxCollider candle in candles)
            {
                Assert.That(candle.attachedRigidbody, Is.Null);
                Assert.That(candle.GetComponent<ObjectGrip>(), Is.Null);
                Assert.That(
                    candle.GetComponentInChildren<Light>(),
                    Is.Not.Null
                );
                Assert.That(
                    candle
                        .GetComponentsInChildren<ItemContact>()
                        .All(contact =>
                            !contact.TryGetComponent(out Renderer marker)
                            || !marker.enabled
                        ),
                    Is.True
                );
                Assert.That(
                    Vector3.Dot(candle.transform.up, Vector3.up),
                    Is.GreaterThan(.99f)
                );
            }

            AudioSource[] voices = Read<AudioSource[]>(audio, "_voices");
            Assert.That(
                voices.Any(voice => voice.clip == clips[(int)WorldCue.Grip])
            );
            ProbeFootstep(audio, clips, voices);
        }

        /// <summary>Checks reach on either side of the configured limit.</summary>
        /// <returns>Time through the pinch dwell.</returns>
        private static IEnumerator CheckLaserReach()
        {
            GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prop.transform.SetPositionAndRotation(
                new Vector3(100f, 3f, 100f),
                Quaternion.identity
            );
            prop.transform.localScale = Vector3.one * .04f;
            Rigidbody body = prop.AddComponent<Rigidbody>();
            body.isKinematic = true;
            prop.AddComponent<ObjectGrip>().Bind(prop.GetComponent<Collider>());
            prop.AddComponent<ItemImpactEmitter>();
            GameObject neighbor = Object.Instantiate(prop);
            neighbor.transform.position += Vector3.right * .08f;
            Physics.SyncTransforms();
            HandItemController hand = new();
            float limit = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserReach
            );
            Vector3 center = prop.transform.position;
            foreach (float margin in new[] { .07f, -.07f })
            {
                Vector3 position = center + (Vector3.back * (limit + margin));
                Pose wrist = new(position, Quaternion.identity);
                hand.SetAim(wrist);
                hand.Poll(true, HandGesture.Point, wrist, position, null);
                Quaternion towardNeighbor = Quaternion.LookRotation(
                    neighbor.transform.position - position
                );
                hand.SetAim(new Pose(position, towardNeighbor));
                hand.Poll(true, HandGesture.PinchIndex, wrist, position, null);
                yield return new WaitForSecondsRealtime(
                    GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
                );
                hand.Poll(true, HandGesture.PinchIndex, wrist, position, null);
                Assert.That(hand.Held, Is.SameAs(margin < 0f ? body : null));
                if (hand.Held)
                {
                    Assert.That(body.detectCollisions, Is.False);
                    float speed = GameConfiguration.Float(
                        SettingId.Ui_Hands_LaserReelSpeed
                    );
                    float travel = limit / speed;
                    int steps = Mathf.CeilToInt(travel / Time.fixedDeltaTime);
                    for (int step = 0; step < steps; step++)
                    {
                        hand.Move();
                        yield return new WaitForFixedUpdate();
                    }

                    Assert.That(body.detectCollisions, Is.True);
                }

                hand.Cancel();
            }

            Object.Destroy(neighbor);
            Object.Destroy(prop);
        }

        /// <summary>Checks that furniture cannot shift a held prop.</summary>
        /// <returns>Time through settling and crossing the surface.</returns>
        private static IEnumerator CheckHeldObstruction()
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject furniture = GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );
            Vector3 start = new(100f, 3f, 100f);
            item.transform.position = start;
            item.transform.localScale = Vector3.one * .06f;
            furniture.transform.position = start + (Vector3.forward * .18f);
            furniture.transform.localScale = new Vector3(.5f, .5f, .03f);
            Rigidbody body = item.AddComponent<Rigidbody>();
            body.isKinematic = true;
            item.AddComponent<ObjectGrip>().Bind(item.GetComponent<Collider>());
            item.AddComponent<ItemImpactEmitter>();
            Physics.SyncTransforms();

            HandItemController hand = new();
            Pose wrist = new(start, Quaternion.identity);
            hand.Poll(true, HandGesture.OpenHand, wrist, start, null);
            Hold(wrist);
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
            );
            Hold(wrist);
            Assert.That(hand.Held, Is.SameAs(body));
            Quaternion turn = Quaternion.Euler(0f, 0f, 45f);
            Vector3 seat = Read<Vector3>(hand, "_seatOffset");
            Vector3 at = furniture.transform.position - (turn * seat);
            Pose touching = new(at, turn);
            for (int step = 0; step < 15; step++)
            {
                Hold(touching);
                hand.Move();
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                Vector3.Distance(body.position, furniture.transform.position),
                Is.LessThan(.002f)
            );
            Assert.That(Quaternion.Angle(body.rotation, turn), Is.LessThan(1f));
            Assert.That(hand.Held, Is.SameAs(body));
            hand.Cancel();
            Object.Destroy(item);
            Object.Destroy(furniture);

            void Hold(Pose pose)
            {
                hand.Poll(
                    true,
                    HandGesture.ClosedHand,
                    pose,
                    pose.position,
                    null,
                    simulatedGrip: true
                );
            }
        }

        /// <summary>
        /// Checks that a held prop can dislodge a resting prop.
        /// </summary>
        /// <returns>Time through application of the contact impulse.</returns>
        private static IEnumerator CheckMassTransfer()
        {
            Vector3 at = new(100f, 4f, 101f);
            GameObject source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            source.transform.position = at;
            target.transform.position = at + (Vector3.forward * .15f);
            source.transform.localScale = target.transform.localScale =
                Vector3.one * .06f;
            Rigidbody driver = source.AddComponent<Rigidbody>();
            driver.isKinematic = true;
            driver.mass = .6f;
            target.SetActive(false);
            Rigidbody light = target.AddComponent<Rigidbody>();
            light.isKinematic = true;
            light.mass = .15f;
            target.AddComponent<ItemImpactEmitter>().BindPushableRest();
            target.SetActive(true);
            Physics.SyncTransforms();
            HeldItemContacts sweep = new();
            sweep.Bind(driver);
            sweep.Move(
                driver,
                at + (Vector3.forward * .25f),
                Quaternion.identity
            );
            Assert.That(light.isKinematic, Is.False);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(light.linearVelocity.z, Is.Positive);
            Object.Destroy(source);
            Object.Destroy(target);
        }

        /// <summary>Exercises the shared rotation and the handoff.</summary>
        /// <returns>Frames through the grab, rotation, and transfer.</returns>
        private static IEnumerator CheckTwoHandTurn()
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Vector3 at = new(101f, 4f, 101f);
            item.transform.position = at;
            item.transform.localScale = Vector3.one * .12f;
            Rigidbody body = item.AddComponent<Rigidbody>();
            body.isKinematic = true;
            ObjectGrip grip = item.AddComponent<ObjectGrip>();
            grip.Bind(item.GetComponent<Collider>());
            item.AddComponent<ItemImpactEmitter>();
            Physics.SyncTransforms();

            HandItemController left = new();
            HandItemController right = new();
            left.PairWith(right);
            Vector3 side = Vector3.right * .056f;
            Pose a = new(at - side, Quaternion.identity);
            Pose b = new(at + side, Quaternion.identity);
            float hold = GameConfiguration.Float(SettingId.Ui_Hands_PressHold);
            left.Poll(true, HandGesture.OpenHand, a, a.position, right.Held);
            Hold(left, a, right);
            yield return new WaitForSecondsRealtime(hold + .03f);
            Hold(left, a, right);
            Assert.That(left.Held, Is.SameAs(body));

            Hold(right, b, left);
            left.UpdateSupport();
            Assert.That(right.Busy, Is.True);
            Quaternion turn = Quaternion.Euler(0f, 90f, 0f);
            a = new(at - (turn * side), turn);
            b = new(at + (turn * side), turn);
            Hold(left, a, right);
            Hold(right, b, left);
            left.UpdateSupport();
            for (int step = 0; step < 15; step++)
            {
                left.Move();
                yield return new WaitForFixedUpdate();
            }

            Assert.That(Quaternion.Angle(body.rotation, turn), Is.LessThan(6f));
            left.Poll(true, HandGesture.OpenHand, a, a.position, right.Held);
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_GripGrace) + .03f
            );
            Hold(right, b, left);
            left.Poll(true, HandGesture.OpenHand, a, a.position, right.Held);
            Assert.That(right.Held, Is.SameAs(body));
            Assert.That(left.Held, Is.Null);
            right.Cancel();
            Object.Destroy(item);

            static void Hold(
                HandItemController hand,
                Pose pose,
                HandItemController other
            )
            {
                hand.Poll(
                    true,
                    HandGesture.ClosedHand,
                    pose,
                    pose.position,
                    other.Held,
                    simulatedGrip: true
                );
            }
        }

        /// <summary>Pushes a parked prop with the tracked hand.</summary>
        /// <returns>Time through application of the hand impulse.</returns>
        private static IEnumerator CheckHandPush()
        {
            GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Vector3 at = new(102f, 4f, 102f);
            prop.transform.position = at;
            prop.transform.localScale = Vector3.one * .06f;
            prop.SetActive(false);
            Rigidbody body = prop.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = .13f;
            prop.AddComponent<ObjectGrip>().Bind(prop.GetComponent<Collider>());
            prop.AddComponent<ItemImpactEmitter>().BindPushableRest();
            prop.SetActive(true);
            Physics.SyncTransforms();

            HandItemController hand = new();
            Vector3 near = at + (Vector3.back * .064f);
            SamplePalm(hand, near);
            yield return new WaitForFixedUpdate();
            SamplePalm(hand, near + (Vector3.forward * .005f));
            yield return new WaitForFixedUpdate();
            Assert.That(body.isKinematic, Is.True);

            hand.Cancel();
            SamplePalm(hand, at + (Vector3.back * .135f));
            yield return new WaitForFixedUpdate();
            SamplePalm(hand, at + (Vector3.back * .035f));
            yield return new WaitForFixedUpdate();
            Assert.That(body.isKinematic, Is.False);
            float limit = GameConfiguration.Float(
                SettingId.Ui_Hands_HandPushMaxSpeed
            );
            Assert.That(body.linearVelocity.z, Is.InRange(.01f, limit + .01f));
            Object.Destroy(prop);

            static void SamplePalm(HandItemController hand, Vector3 center)
            {
                Vector3 half = Vector3.forward * .04f;
                hand.Poll(
                    new GripObservation(
                        true,
                        HandGesture.OpenHand,
                        new Pose(center - half, Quaternion.identity),
                        center,
                        knuckles: center + half
                    ),
                    null,
                    default
                );
                hand.Move();
            }
        }

        /// <summary>Recalls a held prop and clears the grab.</summary>
        /// <returns>Frames through the grab and the recall.</returns>
        private static IEnumerator CheckRecallOfHeldBody()
        {
            GameObject vial = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Vector3 home = new(103f, 4f, 103f);
            vial.transform.position = home;
            vial.transform.localScale = Vector3.one * .06f;
            Rigidbody body = vial.AddComponent<Rigidbody>();
            body.isKinematic = true;
            ObjectGrip grip = vial.AddComponent<ObjectGrip>();
            grip.Bind(vial.GetComponent<Collider>(), mounted: true);
            ItemImpactEmitter item = vial.AddComponent<ItemImpactEmitter>();
            Physics.SyncTransforms();

            HandItemController hand = new();
            Pose wrist = new(home, Quaternion.identity);
            hand.Poll(true, HandGesture.OpenHand, wrist, home, null);
            hand.Poll(
                true,
                HandGesture.ClosedHand,
                wrist,
                home,
                null,
                simulatedGrip: true
            );
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
            );
            hand.Poll(
                true,
                HandGesture.ClosedHand,
                wrist,
                home,
                null,
                simulatedGrip: true
            );
            Assert.That(hand.Held, Is.SameAs(body));
            body.position = home + (Vector3.up * .2f);
            item.ResetForSession();
            hand.Move();
            Assert.That(hand.Held, Is.Null);
            Assert.That(body.position, Is.EqualTo(home));
            Assert.That(body.isKinematic, Is.True);
            Object.Destroy(vial);
        }

        /// <summary>A U grip releases only after opening the hand.</summary>
        /// <returns>
        /// Time through grabbing, an ambiguous pose and release.
        /// </returns>
        private static IEnumerator CheckOpenHandRelease()
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Vector3 center = new(100f, 3f, 100f);
            item.transform.position = center;
            item.transform.localScale = Vector3.one * .08f;
            Rigidbody body = item.AddComponent<Rigidbody>();
            body.isKinematic = true;
            item.AddComponent<ObjectGrip>()
                .Bind(item.GetComponent<Collider>(), mounted: true);
            item.AddComponent<ItemImpactEmitter>();
            Physics.SyncTransforms();
            Vector3 thumb = center + (Vector3.right * .043f);
            Vector3 middle = center - (Vector3.right * .043f);
            Vector3 far = Vector3.positiveInfinity;
            Vector3[] pads = { thumb, far, middle, far, far };
            HandItemController hand = new();
            Pose wrist = new(center, Quaternion.identity);
            hand.Poll(true, HandGesture.OpenHand, wrist, center, null);
            hand.Poll(true, HandGesture.Unknown, wrist, center, null, pads);
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
            );
            hand.Poll(true, HandGesture.Unknown, wrist, center, null, pads);
            Assert.That(hand.Held, Is.SameAs(body));
            float grace = GameConfiguration.Float(SettingId.Ui_Hands_GripGrace);
            hand.Poll(true, HandGesture.Point, wrist, center, null);
            yield return new WaitForSecondsRealtime(grace + .03f);
            hand.Poll(true, HandGesture.Unknown, wrist, center, null);
            Assert.That(hand.Held, Is.SameAs(body));

            hand.Poll(true, HandGesture.OpenHand, wrist, center, null);
            Assert.That(hand.Held, Is.SameAs(body));
            yield return new WaitForSecondsRealtime(grace + .03f);
            hand.Poll(true, HandGesture.OpenHand, wrist, center, null);
            Assert.That(hand.Held, Is.Null);
            Assert.That(body.isKinematic, Is.False);
            Object.Destroy(item);
        }

        /// <summary>Checks walking triggers a voice at floor level.</summary>
        /// <param name="audio">The actual room feedback controller.</param>
        /// <param name="clips">The localized world cue table.</param>
        /// <param name="voices">The scene's bounded sound sources.</param>
        private static void ProbeFootstep(
            InteractionAudio audio,
            AudioClip[] clips,
            AudioSource[] voices
        )
        {
            Collider floor = Read<Collider>(audio, "_floor");
            GameObject sample = new("Footstep test sample");
            Transform head = sample.transform;
            head.position = floor.bounds.center + Vector3.up;
            audio.Tick(head, false);
            audio.Tick(head, true);
            for (int i = 0; i < 4; ++i)
            {
                head.position += Vector3.right * .15f;
                audio.Tick(head, true);
            }

            AudioSource step = voices.FirstOrDefault(voice =>
                voice.clip == clips[(int)WorldCue.Step]
                || voice.clip == clips[(int)WorldCue.StepAlternate]
            );
            Assert.That(step, Is.Not.Null);
            Assert.That(
                step.transform.position.y,
                Is.EqualTo(floor.bounds.center.y).Within(.07f)
            );
            audio.Tick(null, false);
            Object.Destroy(sample);
        }

        /// <summary>
        /// Exercises both rejection and acceptance of a real shelf.
        /// </summary>
        /// <param name="cabinet">The installed cabinet.</param>
        /// <returns>Frames through the rejection feedback.</returns>
        private static IEnumerator CheckCabinet(BookCabinet cabinet)
        {
            PuzzlePiece[] books = Read<PuzzlePiece[]>(cabinet, "_books");
            ObjectGrip table = Object
                .FindObjectsByType<ObjectGrip>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None
                )
                .First(prop => prop.name == "Book");
            MeshRenderer shelf = books[0]
                .GetComponentInChildren<MeshRenderer>();
            MeshRenderer loose = table.GetComponentInChildren<MeshRenderer>();
            Assert.That(
                shelf.sharedMaterial.shader,
                Is.SameAs(loose.sharedMaterial.shader)
            );
            foreach (
                string texture in loose.sharedMaterial.GetTexturePropertyNames()
            )
            {
                Assert.That(
                    shelf.sharedMaterial.GetTexture(texture),
                    Is.SameAs(loose.sharedMaterial.GetTexture(texture))
                );
            }

            Assert.That(
                books
                    .Select(book =>
                        book.GetComponentInChildren<Renderer>().sharedMaterial
                    )
                    .Distinct()
                    .Count(),
                Is.EqualTo(books.Length)
            );
            Assert.That(
                shelf.GetComponent<MeshFilter>().sharedMesh,
                Is.SameAs(loose.GetComponent<MeshFilter>().sharedMesh)
            );
            Transform[] slots = Read<Transform[]>(cabinet, "_slots");
            BoxCollider envelope = Read<BoxCollider>(
                books[0],
                "_supportEnvelope"
            );
            Bounds interior = new(envelope.center, envelope.size);
            Assert.That(
                books.All(book =>
                    interior.Contains(
                        envelope.transform.InverseTransformPoint(
                            book.Body.position
                        )
                    )
                ),
                Is.True
            );
            HandItemController hand = new();
            BoxCollider cover = books[0].GetComponent<BoxCollider>();
            yield return SceneMechanismChecks.GripFromPads(
                hand,
                cover,
                cover.size.x * .5f
            );
            Assert.That(hand.Held, Is.SameAs(books[0].Body));
            hand.Cancel();
            books[0].LocateAtHome();

            ItemGrabOutline outline = ItemGrabOutline.For(books[0].gameObject);
            outline.Show();
            Assert.That(
                outline
                    .GetComponentsInChildren<MeshRenderer>()
                    .Any(surface =>
                        surface.enabled
                        && surface.gameObject.name == nameof(ItemGrabOutline)
                    ),
                Is.True
            );
            outline.Hide();
            BookChallenge challenge = Read<BookChallenge>(
                cabinet,
                "_challenge"
            );
            Transform[] previousSlots = slots.ToArray();
            int[] wrong = challenge.Answer.Reverse().ToArray();
            for (int i = 0; i < slots.Length; ++i)
            {
                Place(books[wrong[i]], slots[i]);
            }

            yield return null;
            yield return null;
            Assert.That(cabinet.Solved, Is.False);
            Assert.That(books[wrong[0]].Body.isKinematic, Is.True);
            yield return new WaitForSeconds(
                GameConfiguration.Float(SettingId.Escape_RejectTime)
                    + GameConfiguration.Float(SettingId.Escape_BookRecheck)
                    + .1f
            );
            Assert.That(books[wrong[0]].Body.isKinematic, Is.True);
            Assert.That(books.All(book => book.gameObject.activeSelf), Is.True);
            BookChallenge next = Read<BookChallenge>(cabinet, "_challenge");
            Assert.That(next.Answer, Is.Not.EqualTo(challenge.Answer));
            Transform[] freshSlots = Read<Transform[]>(cabinet, "_slots");
            Assert.That(freshSlots, Is.Not.EqualTo(previousSlots));
            challenge = next;
            for (int i = 0; i < slots.Length; ++i)
            {
                Place(books[challenge.Answer[i]], slots[i]);
            }

            yield return new WaitForSecondsRealtime(.52f);
        }

        /// <summary>Mimics a released clue at the intended location.</summary>
        /// <param name="piece">The physical body to release.</param>
        /// <param name="slot">The desired destination.</param>
        private static void Place(PuzzlePiece piece, Transform slot)
        {
            piece.Body.useGravity = false;
            piece.LocateAt(slot.position, slot.rotation);
        }

        /// <summary>
        /// Reads the actual authored fields used by the game.
        /// </summary>
        /// <typeparam name="T">The type of the field.</typeparam>
        /// <param name="target">The component under test.</param>
        /// <param name="name">Name of its private field.</param>
        /// <returns>The assigned field value.</returns>
        private static T Read<T>(object target, string name) =>
            (T)Field(target, name).GetValue(target);

        /// <summary>Finds a private serialized field.</summary>
        /// <param name="target">The authored fixture.</param>
        /// <param name="name">Name of the field.</param>
        /// <returns>Reflection access to the field.</returns>
        private static FieldInfo Field(object target, string name) =>
            target
                .GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    }
}
#endif
