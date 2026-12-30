#if UNITY_EDITOR
namespace Project.Tests.PlayMode
{
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using NUnit.Framework;
    using Project.Interactions;
    using Project.Monster;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using Object = UnityEngine.Object;

    /// <summary>Tests the behavior of monster behavior.</summary>
    public sealed class MonsterBehaviorTests
    {
        /// <summary>
        /// Verifies an accelerating strike with a stable commitment and elbow.
        /// </summary>
        /// <returns>Frames used to evaluate the imported rig.</returns>
        [UnityTest]
        public IEnumerator BackhandAcceleratesAndKeepsItsCommittedAim()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject player = new GameObject("Tracked player");
            try
            {
                const string clip = "attack_backhand";
                motion.BindRoom(player.transform, null);
                player.transform.position = new Vector3(.20f, 1.66f, .78f);
                motion.Request(clip, true);
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform shoulder = Joint(bones, "RightShoulder");
                Transform upper = Joint(bones, "RightArm");
                Transform elbow = Joint(bones, "RightForeArm");
                Transform wrist = Joint(bones, "RightHand");

                SampleStrike(animator, clip, .15f);
                motion.Tick(0f, 0f, 0f);
                float windup = animator.speed;
                SampleStrike(animator, clip, .40f);
                motion.Tick(0f, 0f, 0f);
                float accelerating = animator.speed;
                SampleStrike(animator, clip, .52f);
                Quaternion clavicle = shoulder.localRotation;
                float armLength = Vector3.Distance(
                    upper.position,
                    elbow.position
                );
                float forearmLength = Vector3.Distance(
                    elbow.position,
                    wrist.position
                );
                motion.Tick(0f, 0f, 0f);
                float impact = animator.speed;
                Assert.That(accelerating, Is.GreaterThan(windup));
                Assert.That(impact, Is.GreaterThan(accelerating));
                animator.speed = 0f;

                yield return null;
                yield return null;
                Vector3 committed = wrist.position;
                player.transform.position += Vector3.up * .32f;
                yield return null;
                yield return null;
                Assert.That(
                    Vector3.Distance(wrist.position, committed),
                    Is.LessThan(.025f)
                );
                Assert.That(
                    Quaternion.Angle(clavicle, shoulder.localRotation),
                    Is.LessThan(.12f)
                );
                Assert.That(
                    Vector3.Distance(upper.position, elbow.position),
                    Is.EqualTo(armLength).Within(.001f)
                );
                Assert.That(
                    Vector3.Distance(elbow.position, wrist.position),
                    Is.EqualTo(forearmLength).Within(.001f)
                );

                SampleStrike(animator, clip, .75f);
                motion.Tick(0f, 0f, 0f);
                Assert.That(animator.speed, Is.LessThan(impact));
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(player);
            }
        }

        /// <summary>
        /// Verifies the four imported attacks and the tracked neck target.
        /// </summary>
        /// <returns>Time for the arm to reach the player.</returns>
        [UnityTest]
        public IEnumerator AimsAtHeadsetExceptForFinalNeckGrip()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject player = new GameObject("Attack reference");
            try
            {
                motion.BindRoom(player.transform, null);
                player.transform.position = new Vector3(.1f, 1.6f, .78f);
                player.transform.rotation = Quaternion.Euler(50f, 75f, 0f);
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform hand = Joint(bones, "RightHand");
                Transform finger = Joint(bones, "RightHandMiddle1");
                string[] attacks =
                {
                    "attack_backhand",
                    "attack_down",
                    "attack_up",
                    "attack_final",
                };
                foreach (string clip in attacks)
                {
                    motion.Request(clip, true);
                    animator.Play(clip, 0, .52f);
                    animator.speed = 0f;
                    animator.Update(0f);
                    Assert.That(
                        animator.GetCurrentAnimatorStateInfo(0).IsName(clip),
                        Is.True,
                        clip
                    );
                    yield return new WaitForSeconds(.4f);
                    Vector3 target = player.transform.position;
                    if (clip == "attack_final")
                    {
                        target -= Vector3.up * .10f;
                    }

                    float error = Vector3.Distance(finger.position, target);
                    Debug.Log($"{clip} target {target}, gap {error} m");
                    Assert.Less(error, .075f, clip);
                }

                float y = finger.position.y;
                Assert.That(y, Is.EqualTo(1.5f).Within(.12f));
                animator.Play("attack_final", 0, .94f);
                animator.Update(0f);
                player.transform.position -= Vector3.up * .15f;
                yield return new WaitForSeconds(.15f);
                Assert.That(finger.position.y, Is.LessThan(y - .06f));
                Assert.That(hand.position.y, Is.GreaterThan(1.1f));
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(player);
            }
        }

        /// <summary>Fits grips to furniture in a rotated room.</summary>
        /// <param name="name">Name exported by the furniture importer.</param>
        /// <param name="height">Fitted size in metres.</param>
        /// <param name="ratio">Expected height of the grip.</param>
        [TestCase("storage test (Cabinet)", 1.65f, .61f)]
        [TestCase("storage test (Crate_Wooden)", .82f, 1f)]
        [TestCase("Barrel", 1.05f, 1f)]
        [TestCase("Barrel", .55f, 1f)]
        [TestCase("CurtainLeft", 1.7f, .61f)]
        [TestCase("CurtainRight", 2f, .61f)]
        public void FitsMeasuredGrip(string name, float height, float ratio)
        {
            GameObject room = new GameObject("Calibrated room");
            GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                room.transform.position = new Vector3(2f, .4f, -3f);
                room.transform.rotation = Quaternion.Euler(0f, 57f, 0f);
                prop.name = name;
                prop.transform.SetParent(room.transform, false);
                prop.transform.localScale = new Vector3(.65f, height, .5f);
                prop.transform.localPosition = Vector3.up * (height * .5f);
                BoxCollider volume = prop.GetComponent<BoxCollider>();
                Vector3 before = volume.size;
                MonsterRoomContacts.Bind(room.transform);
                MonsterRoomContacts.Bind(room.transform);
                MonsterOpening[] grips =
                    room.GetComponentsInChildren<MonsterOpening>();
                Assert.That(grips.Length, Is.EqualTo(1));
                Vector3 point = room.transform.InverseTransformPoint(
                    grips[0].transform.position
                );
                Assert.That(point.y, Is.EqualTo(height * ratio).Within(.001f));
                Assert.That(volume.size, Is.EqualTo(before));
            }
            finally
            {
                Object.Destroy(room);
            }
        }

        /// <summary>Check fitted meshes when the scan is available.</summary>
        [Test]
        public void BindsFittedSalonMeshes()
        {
            const string asset =
                "Assets/_LocalRoomPreview/"
                + "Salon_Fixe_20261218_233412_ScanSpace/"
                + "Geometry/Furniture/ScanSpaceFurniture.asset";
            Mesh[] meshes = AssetDatabase
                .LoadAllAssetsAtPath(asset)
                .OfType<Mesh>()
                .Where(m =>
                    m.name.Contains("(Cabinet)")
                    || m.name.Contains("(Crate_Wooden)")
                )
                .ToArray();
            if (meshes.Length == 0)
            {
                Assert.Ignore("The optional local salon is absent.");
            }

            GameObject room = new GameObject("Fitted room");
            try
            {
                foreach (Mesh mesh in meshes)
                {
                    GameObject item = new GameObject(mesh.name);
                    item.transform.SetParent(room.transform, false);
                    item.transform.localPosition =
                        Vector3.down * mesh.bounds.min.y;
                    item.AddComponent<MeshFilter>().sharedMesh = mesh;
                    item.AddComponent<MeshRenderer>();
                    BoxCollider box = item.AddComponent<BoxCollider>();
                    box.center = mesh.bounds.center;
                    box.size = mesh.bounds.size;
                }

                MonsterRoomContacts.Bind(room.transform);
                Assert.That(
                    room.GetComponentsInChildren<MonsterOpening>().Length,
                    Is.EqualTo(meshes.Length)
                );
            }
            finally
            {
                Object.Destroy(room);
            }
        }

        /// <summary>Change elevation during a single table action.</summary>
        /// <returns>Time to settle at the extreme measured heights.</returns>
        [UnityTest]
        public IEnumerator SupportsMeasuredTableRange()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject platform = new GameObject("Floor");
            GameObject table = new GameObject("Table");
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = Vector3.down * .05f;
                floor.size = new Vector3(4f, .1f, 4f);
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform wrist = Joint(bones, "RightHand");
                Transform ankle = Joint(bones, "RightFoot");
                Transform head = Joint(bones, "Head");
                motion.Request("look_under_table", true);
                animator.Update(.3f);
                animator.Play("look_under_table", 0, .5f);
                animator.speed = 0f;
                animator.Update(0f);
                BoxCollider top = table.AddComponent<BoxCollider>();
                top.size = new Vector3(1.2f, .04f, .45f);
                top.center = Vector3.forward * wrist.position.z;
                motion.SetTableSupport(top);
                foreach (float height in new[] { .715f, 1.015f, .58f })
                {
                    table.transform.position = Vector3.up * (height - .02f);
                    yield return new WaitForSeconds(.65f);
                    AssertPlantedHand(actor, wrist, top);
                    Assert.Less(head.position.y + .15f, top.bounds.min.y);
                    Assert.That(
                        SoleHeight(actor, ankle),
                        Is.EqualTo(0f).Within(.006f)
                    );
                }
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(table);
                Object.Destroy(platform);
            }
        }

        /// <summary>A chair beside a knee must block the inspection.</summary>
        [Test]
        public void ReservesClearanceBesideTable()
        {
            GameObject actor = new GameObject("Inspection");
            GameObject seat = new GameObject("Seat");
            GameObject table = new GameObject("Table");
            try
            {
                BoxCollider support = table.AddComponent<BoxCollider>();
                BoxCollider chair = seat.AddComponent<BoxCollider>();
                chair.size = new Vector3(.4f, .8f, .4f);
                seat.transform.SetPositionAndRotation(
                    new Vector3(-.72f, .4f, .1f),
                    Quaternion.Euler(0f, 35f, 0f)
                );
                Physics.SyncTransforms();
                BoxCollider[] room = { support, chair };
                bool Fits() =>
                    MonsterRoomContacts.HasInspectionSpace(
                        actor.transform,
                        support,
                        room
                    );
                Assert.IsFalse(Fits());
                seat.transform.position += Vector3.left;
                Physics.SyncTransforms();
                Assert.IsTrue(Fits());
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(seat);
                Object.Destroy(table);
            }
        }

        /// <summary>Check the saved preview during playback.</summary>
        /// <returns>Frames through all three heights and the loop.</returns>
        [UnityTest]
        public IEnumerator CyclesTablePreview()
        {
            const string path =
                "Assets/Game/Content/Scenes/Tests/MonsterTable.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                path,
                new LoadSceneParameters(LoadSceneMode.Additive)
            );
            float previous = Time.captureDeltaTime;
            Mesh sample = new Mesh();
            try
            {
                Time.captureDeltaTime = 1f / 72f;
                foreach (float height in new[] { .715f, 1.015f, .58f, .715f })
                {
                    yield return CheckHeight(height, sample);
                }
            }
            finally
            {
                Object.Destroy(sample);
                Time.captureDeltaTime = previous;
                SceneManager.UnloadSceneAsync(
                    SceneManager.GetSceneByPath(path)
                );
            }
        }

        /// <summary>Follow a grip independently of the wrist.</summary>
        /// <returns>Frames spanning the arm and leg corrections.</returns>
        [UnityTest]
        public IEnumerator ReachesMeasuredHeights()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject platform = new GameObject("Floor");
            GameObject handle = new GameObject("Handle");
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = Vector3.down * .05f;
                floor.size = new Vector3(4f, .1f, 4f);
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform wrist = Joint(bones, "RightHand");
                Transform middle = Joint(bones, "RightHandMiddle1");
                Transform ankle = Joint(bones, "RightFoot");
                MonsterOpening opening = handle.AddComponent<MonsterOpening>();
                foreach (
                    (
                        MonsterOpeningKind kind,
                        string clip,
                        float height
                    ) in new[]
                    {
                        (MonsterOpeningKind.Barrel, "barrel_open", .85f),
                        (MonsterOpeningKind.Chest, "chest_open", .76f),
                        (MonsterOpeningKind.Locker, "locker_open", 1.4f),
                        (MonsterOpeningKind.Locker, "locker_open", .55f),
                    }
                )
                {
                    handle.transform.position = new Vector3(.16f, height, .59f);
                    handle.transform.up =
                        kind == MonsterOpeningKind.Locker
                            ? Vector3.back
                            : Vector3.up;
                    opening.Configure(kind, false, .03f);
                    Assert.That(motion.RequestOpening(opening), Is.Positive);
                    animator.Play(clip, 0, .4f);
                    animator.speed = 0f;
                    animator.Update(0f);
                    yield return new WaitForSeconds(.72f);
                    Vector3 palm = (wrist.position + middle.position) * .5f;
                    float gap = Vector3.Distance(
                        palm,
                        handle.transform.position
                    );
                    Debug.Log($"{clip} at {height} m, gap {gap}, palm {palm}");
                    Assert.Less(gap, .08f, clip);
                    Assert.That(
                        SoleHeight(actor, ankle),
                        Is.EqualTo(0f).Within(.012f)
                    );
                    motion.Cancel();
                }
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(handle);
                Object.Destroy(platform);
            }
        }

        /// <summary>Keep the final grip through a crouch.</summary>
        /// <returns>Time to settle at each new headset elevation.</returns>
        [UnityTest]
        public IEnumerator TracksMeasuredPlayer()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject platform = new GameObject("Floor");
            GameObject head = new GameObject("Headset");
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = Vector3.down * .05f;
                floor.size = new Vector3(4f, .1f, 4f);
                motion.BindRoom(head.transform, null);
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform wrist = Joint(bones, "RightHand");
                Transform finger = Joint(bones, "RightHandMiddle1");
                Transform ankle = Joint(bones, "RightFoot");
                motion.Request("attack_final", true);
                animator.Play("attack_final", 0, .94f);
                animator.speed = 0f;
                animator.Update(0f);
                foreach (float height in new[] { 1.9f, 1.3f, .8f, 1.6f })
                {
                    head.transform.position = new Vector3(.1f, height, .68f);
                    yield return new WaitForSeconds(.72f);
                    Vector3 grip = (finger.position + wrist.position) * .5f;
                    float gap = Mathf.Abs(grip.y - (height - .10f));
                    Debug.Log($"Headset {height} m, vertical gap {gap}");
                    Assert.Less(gap, .12f);
                    Assert.That(
                        SoleHeight(actor, ankle),
                        Is.EqualTo(0f).Within(.012f)
                    );
                }
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(head);
                Object.Destroy(platform);
            }
        }

        /// <summary>Check that a fitted grip moves the lid.</summary>
        /// <returns>Time to reach the lid and complete the pull.</returns>
        [UnityTest]
        public IEnumerator RaisesAndResetsMeasuredLid()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject platform = new GameObject("Floor");
            GameObject room = new GameObject("Measured room");
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = Vector3.down * .05f;
                floor.size = new Vector3(4f, .1f, 4f);
                barrel.name = "Barrel";
                barrel.transform.SetParent(room.transform, false);
                barrel.transform.localScale = new Vector3(.6f, .85f, .6f);
                barrel.transform.localPosition = new Vector3(.16f, .425f, .89f);
                MonsterRoomContacts.Bind(room.transform);
                MonsterOpening opening =
                    barrel.GetComponentInChildren<MonsterOpening>();
                Vector3 closed = opening.transform.position;
                Assert.That(motion.RequestOpening(opening), Is.Positive);
                animator.speed = 0f;
                foreach (float phase in new[] { .4f, .51f, .65f, .85f })
                {
                    animator.Play("barrel_open", 0, phase);
                    animator.Update(0f);
                    yield return new WaitForSeconds(.45f);
                }

                Assert.That(opening.Opened, Is.True);
                Assert.That(
                    opening.transform.position.y,
                    Is.GreaterThan(closed.y + .25f)
                );
                Assert.IsTrue(
                    barrel.GetComponent<MeshRenderer>().forceRenderingOff
                );
                motion.Cancel();
                MonsterRoomContacts.Bind(room.transform);
                Assert.That(opening.Opened, Is.False);
                Assert.Less(
                    Vector3.Distance(opening.transform.position, closed),
                    .001f
                );
                Assert.IsFalse(
                    barrel.GetComponent<MeshRenderer>().forceRenderingOff
                );
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(room);
                Object.Destroy(platform);
            }
        }

        /// <summary>Distinguish a free passage from a solid door.</summary>
        [Test]
        public void UsesOnlyMeasuredPassageVolumes()
        {
            GameObject room = new GameObject("Calibrated floor");
            GameObject door = new GameObject("Doorway");
            GameObject high = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                high.name = "Chest";
                high.transform.SetParent(room.transform, false);
                high.transform.localPosition = Vector3.up * 2f;
                door.transform.SetParent(room.transform, false);
                BoxCollider volume = door.AddComponent<BoxCollider>();
                volume.size = new Vector3(.9f, 2f, .1f);
                volume.center = Vector3.up;
                MonsterRoomContacts.Bind(room.transform);
                Assert.IsNull(room.GetComponentInChildren<MonsterOpening>());
                Assert.IsNull(room.GetComponentInChildren<MonsterDoorway>());
                volume.isTrigger = true;
                MonsterRoomContacts.Bind(room.transform);
                MonsterDoorway passage =
                    room.GetComponentInChildren<MonsterDoorway>();
                Assert.IsTrue(passage.Passable);
                Assert.That(passage.transform.position.y, Is.EqualTo(0f));
                passage.Open = false;
                Assert.IsFalse(passage.Passable);
            }
            finally
            {
                Object.Destroy(room);
            }
        }

        /// <summary>Checks imported clip transitions.</summary>
        /// <param name="previous">Clip finishing at the join.</param>
        /// <param name="next">Clip starting at the join.</param>
        [TestCase("barrel_open", "barrel_close")]
        [TestCase("barrel_open", "barrel_drop")]
        [TestCase("barrel_close", "idle")]
        [TestCase("barrel_drop", "idle")]
        [TestCase("idle", "walk_start")]
        [TestCase("walk_start", "limp_walk")]
        [TestCase("limp_walk", "walk_stop")]
        [TestCase("walk_stop", "idle")]
        [TestCase("idle", "door_duck")]
        [TestCase("door_duck", "door_walk")]
        [TestCase("door_walk", "door_stand")]
        [TestCase("door_stand", "idle")]
        [TestCase("hit_reaction", "hit_to_stunned")]
        [TestCase("hit_to_stunned", "stunned")]
        [TestCase("stunned", "stun_recovery")]
        [TestCase("stun_recovery", "idle")]
        public void MatchesTransition(string previous, string next)
        {
            GameObject actor = SpawnRig(out Animator animator, out _);
            try
            {
                Transform[] bones =
                    animator.GetComponentsInChildren<Transform>();
                float exit = previous == "hit_reaction" ? .4f : .99999f;
                animator.Play(previous, 0, exit);
                animator.Update(0f);
                Assert.That(
                    animator.GetCurrentAnimatorStateInfo(0).IsName(previous)
                );
                Vector3[] end = System.Array.ConvertAll(bones, b => b.position);
                animator.Play(next, 0, 0f);
                animator.Update(0f);
                Assert.That(
                    animator.GetCurrentAnimatorStateInfo(0).IsName(next)
                );
                for (int i = 0; i < bones.Length; ++i)
                {
                    Assert.That(
                        Vector3.Distance(bones[i].position, end[i]),
                        Is.LessThan(.002f),
                        bones[i].name
                    );
                }
            }
            finally
            {
                Object.Destroy(actor);
            }
        }

        /// <summary>Checks balance and inspection depth.</summary>
        [Test]
        public void PreservesSupportsAndHeadClearance()
        {
            GameObject actor = SpawnRig(out Animator animator, out _);
            try
            {
                Transform[] bones =
                    animator.GetComponentsInChildren<Transform>();
                AssertFixedPose(
                    animator,
                    bones,
                    new[]
                    {
                        "LeftFoot",
                        "RightFoot",
                        "LeftToeBase",
                        "RightToeBase",
                    },
                    "stunned"
                );
                Transform hips = Joint(bones, "Hips");
                Vector3 atRest = hips.position;
                animator.Play("stunned", 0, .3f);
                animator.Update(0f);
                Assert.That(
                    Vector3.Distance(hips.position, atRest),
                    Is.GreaterThan(.002f)
                );
                animator.Play("look_under_table", 0, .5f);
                animator.Update(0f);
                Assert.Less(
                    Joint(bones, "Head").position.y,
                    Joint(bones, "RightHand").position.y
                );
                Transform ankle = Joint(bones, "RightFoot");
                foreach (
                    string clip in new[]
                    {
                        "walk_start",
                        "limp_walk",
                        "walk_stop",
                        "turn_left",
                        "turn_right",
                        "door_walk",
                    }
                )
                {
                    animator.Play(clip, 0, 0f);
                    animator.Update(0f);

                    // The shin deforms the weighted heel as the knee bends.
                    // Measure the actual mesh touching the ground.
                    float height = SoleHeight(actor, ankle);
                    for (int frame = 1; frame < 60; frame++)
                    {
                        animator.Play(clip, 0, frame / 60f);
                        animator.Update(0f);
                        Assert.That(
                            SoleHeight(actor, ankle),
                            Is.EqualTo(height).Within(.002f),
                            clip
                        );
                    }
                }
            }
            finally
            {
                Object.Destroy(actor);
            }
        }

        /// <summary>Checks the timing of the restored turn takes.</summary>
        /// <param name="angle">Heading error in degrees.</param>
        /// <param name="clip">Original turn.</param>
        /// <param name="duration">Original duration in seconds.</param>
        [TestCase(-90f, "turn_left", 2.375f)]
        [TestCase(90f, "turn_right", 2.5f)]
        public void UsesOriginalTurn(float angle, string clip, float duration)
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            try
            {
                Quaternion start = actor.transform.localRotation;
                Vector3 position = actor.transform.position;
                motion.Tick(.01f, 0f, angle);
                animator.Update(.4f);
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(
                    0
                );
                Assert.That(state.IsName(clip));
                Assert.That(
                    state.length * animator.speed,
                    Is.EqualTo(duration).Within(.002f)
                );
                for (int step = 1; step <= 20; ++step)
                {
                    animator.Play(clip, 0, step / 20f);
                    animator.Update(0f);
                    motion.Tick(.01f, 0f, 0f);
                    float yaw = Vector3.SignedAngle(
                        start * Vector3.forward,
                        actor.transform.forward,
                        Vector3.up
                    );
                    Assert.That(Mathf.Abs(yaw), Is.LessThanOrEqualTo(90.01f));
                    if (step == 10)
                    {
                        Assert.That(yaw, Is.EqualTo(angle / 2f).Within(.05f));
                    }
                }

                Assert.That(
                    Quaternion.Angle(
                        actor.transform.localRotation,
                        start * Quaternion.AngleAxis(angle, Vector3.up)
                    ),
                    Is.LessThan(.05f)
                );
                Assert.That(actor.transform.position, Is.EqualTo(position));
                animator.Update(.4f);
                Assert.That(
                    animator.GetCurrentAnimatorStateInfo(0).IsName("idle")
                );
            }
            finally
            {
                Object.Destroy(actor);
            }
        }

        /// <summary>Rejects a grounded but motionless right leg.</summary>
        /// <param name="clip">Imported gait or pivot.</param>
        /// <param name="steps">Expected left foot clearances.</param>
        /// <param name="travel">Minimum right ankle travel in metres.</param>
        [TestCase("walk_start", 1, .32f)]
        [TestCase("limp_walk", 2, .40f)]
        [TestCase("walk_stop", 1, .32f)]
        [TestCase("door_walk", 1, .3f)]
        public void StepsAndDrags(string clip, int steps, float travel)
        {
            GameObject actor = SpawnRig(out Animator animator, out _);
            try
            {
                Transform[] bones =
                    animator.GetComponentsInChildren<Transform>();
                Transform left = Joint(bones, "LeftFoot");
                Transform right = Joint(bones, "RightFoot");
                animator.Play(clip, 0, 0f);
                animator.Update(0f);
                float support = left.position.y;
                float drag = right.position.y;
                Bounds sweep = new Bounds(right.position, Vector3.zero);
                bool up = false;
                int count = 0;
                for (int i = 1; i < 72; ++i)
                {
                    animator.Play(clip, 0, i / 72f);
                    animator.Update(0f);
                    sweep.Encapsulate(right.position);
                    Assert.That(
                        right.position.y,
                        Is.EqualTo(drag).Within(.009f)
                    );
                    bool lifted = left.position.y > support + .07f;
                    if (lifted && !up)
                    {
                        count++;
                    }

                    up = lifted;
                }

                Assert.That(count, Is.EqualTo(steps));
                Assert.That(sweep.size.magnitude, Is.GreaterThan(travel));
            }
            finally
            {
                Object.Destroy(actor);
            }
        }

        /// <summary>Checks dragging after the terrain solver runs.</summary>
        /// <returns>Sampled frames on the actual floor collider.</returns>
        [UnityTest]
        public IEnumerator DragsRightSoleAlongTheFloor()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject platform = new GameObject("Floor");
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = new Vector3(0f, -.05f, 0f);
                floor.size = new Vector3(4f, .1f, 4f);
                Transform ankle = Joint(
                    actor.GetComponentsInChildren<Transform>(),
                    "RightFoot"
                );
                motion.Request("limp_walk", true);
                animator.Update(.3f);
                animator.speed = 0f;
                for (int step = 0; step < 12; step++)
                {
                    animator.Play("limp_walk", 0, step / 12f);
                    animator.Update(0f);
                    yield return null;
                    Assert.That(
                        SoleHeight(actor, ankle),
                        Is.EqualTo(floor.bounds.max.y).Within(.006f),
                        step.ToString()
                    );
                }
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(platform);
            }
        }

        /// <summary>Checks a table lower than the captured support.</summary>
        /// <returns>Time for the planted feet and hand to settle.</returns>
        [UnityTest]
        public IEnumerator LowersHeadWithTheTable()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject platform = new GameObject("Floor");
            GameObject table = new GameObject("Table");
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = new Vector3(0f, -.05f, 0f);
                floor.size = new Vector3(4f, .1f, 4f);
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform head = Joint(bones, "Head");
                Transform wrist = Joint(bones, "RightHand");
                motion.Request("look_under_table", true);
                animator.Update(.3f);
                animator.Play("look_under_table", 0, .5f);
                animator.speed = 0f;
                animator.Update(0f);
                BoxCollider top = table.AddComponent<BoxCollider>();
                top.size = new Vector3(1.2f, .03f, .45f);
                top.center = new Vector3(0f, .665f, wrist.position.z);
                motion.SetTableSupport(top);
                yield return new WaitForSeconds(.45f);
                AssertPlantedHand(actor, wrist, top);

                // Include the measured distance from head pivot to crown.
                Assert.Less(head.position.y + .15f, top.bounds.min.y);
                Assert.That(
                    SoleHeight(actor, Joint(bones, "RightFoot")),
                    Is.EqualTo(0f).Within(.006f)
                );

                // Exercise both ends of the planted interval and the same
                // IK anchor on a higher, slightly inclined tabletop.
                foreach (float phase in new[] { .30f, .72f })
                {
                    animator.Play("look_under_table", 0, phase);
                    animator.Update(0f);
                    yield return new WaitForSeconds(.3f);
                    AssertPlantedHand(actor, wrist, top);
                }

                table.transform.position = Vector3.up * .14f;
                table.transform.rotation = Quaternion.Euler(0f, 0f, 3f);
                animator.Play("look_under_table", 0, .50f);
                animator.Update(0f);
                yield return new WaitForSeconds(.3f);
                AssertPlantedHand(actor, wrist, top);
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(table);
                Object.Destroy(platform);
            }
        }

        /// <summary>Checks a released barrel lid.</summary>
        /// <returns>Time for the grip and subsequent fall.</returns>
        [UnityTest]
        public IEnumerator DropsBarrelAfterSeeingPlayer()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject panel = new GameObject("Lid");
            GameObject target = new GameObject("Raised");
            GameObject grip = new GameObject("Handle");
            grip.transform.SetParent(panel.transform);
            try
            {
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                actor.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                Vector3 right = actor.transform.right;
                Transform hand = Joint(bones, "RightHand");
                Transform finger = Joint(bones, "RightHandMiddle1");
                MonsterOpening lid = grip.AddComponent<MonsterOpening>();
                target.transform.position = Vector3.up * .035f;
                lid.Configure(
                    MonsterOpeningKind.Barrel,
                    false,
                    .035f,
                    panel.transform,
                    target.transform
                );
                Assert.That(lid.DropLid(), Is.False);
                Assert.That(motion.RequestOpening(lid), Is.Positive);
                animator.Update(.3f);
                Assert.That(motion.InspectBarrel(true), Is.True);
                Assert.That(lid.Inspected, Is.False);
                animator.Play("barrel_open", 0, .78f);
                animator.speed = 0f;
                animator.Update(0f);
                grip.transform.position =
                    (hand.position + finger.position) * .5f;
                yield return new WaitForSeconds(.4f);
                Assert.That(
                    panel.transform.position.y,
                    Is.EqualTo(.035f).Within(.001f)
                );
                Assert.That(motion.InspectBarrel(false), Is.True);
                Assert.That(lid.Opened, Is.True);
                Assert.That(motion.InspectBarrel(true), Is.True);
                animator.speed = 1f;
                animator.Update(.25f);
                Assert.That(
                    animator
                        .GetCurrentAnimatorStateInfo(0)
                        .IsName("barrel_drop")
                );
                animator.speed = 0f;
                animator.Play("barrel_drop", 0, .18f);
                animator.Update(0f);
                yield return null;
                Assert.That(lid.Opened, Is.True);
                Assert.That(
                    Vector3.Dot(panel.transform.position, right),
                    Is.InRange(.11f, .16f)
                );
                Assert.That(
                    panel.transform.position.y,
                    Is.EqualTo(.035f).Within(.001f)
                );
                animator.Play("barrel_drop", 0, .34f);
                animator.Update(0f);
                yield return null;
                Assert.That(lid.DropLid(), Is.False);
                Assert.That(lid.Inspected, Is.True);
                Assert.That(
                    Vector3.Dot(panel.transform.position, right),
                    Is.EqualTo(.235175f).Within(.002f)
                );
                motion.Cancel();
                yield return new WaitForSeconds(.4f);
                Assert.That(
                    panel.transform.position.y,
                    Is.EqualTo(0f).Within(.001f)
                );
                Assert.That(lid.Opened, Is.False);
                Assert.That(
                    Vector3.Distance(
                        panel.transform.position,
                        right * .235175f
                    ),
                    Is.LessThan(.002f)
                );
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(panel);
                Object.Destroy(target);
            }
        }

        /// <summary>Checks fixed supports on the actual Unity clips.</summary>
        [Test]
        public void LocksHipsAndFeetDuringObservation()
        {
            GameObject actor = SpawnRig(out Animator animator, out _);
            try
            {
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                string[] fixedJoints =
                {
                    "Hips",
                    "LeftLeg",
                    "RightLeg",
                    "LeftFoot",
                    "RightFoot",
                    "LeftToeBase",
                    "RightToeBase",
                };
                string[] clips =
                {
                    "idle",
                    "idle_exhausted",
                    "alert",
                    "look_around",
                    "look_down",
                    "target_lost",
                    "hit_reaction",
                    "locker_close",
                    "locker_open",
                    "barrel_open",
                    "barrel_close",
                    "barrel_drop",
                    "chest_open",
                };
                foreach (string name in clips)
                {
                    AssertFixedPose(animator, bones, fixedJoints, name);
                }
            }
            finally
            {
                Object.Destroy(actor);
            }
        }

        /// <summary>
        /// Validates actual clip binding and all movable grip types.
        /// </summary>
        /// <returns>Frames containing a simulated pull per clip.</returns>
        [UnityTest]
        public IEnumerator FollowsFiveMovingHandles()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject panel = new GameObject("Moving part");
            GameObject target = new GameObject("Open pose");
            GameObject grip = new GameObject("Grip");
            grip.transform.SetParent(panel.transform);
            MonsterOpening opening = grip.AddComponent<MonsterOpening>();
            try
            {
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform hand = Joint(bones, "RightHand");
                Transform index = Joint(bones, "RightHandIndex1");
                Transform middle = Joint(bones, "RightHandMiddle1");
                Vector3 Palm() => (hand.position + middle.position) * .5f;
                foreach (
                    MonsterOpeningKind kind in System.Enum.GetValues(
                        typeof(MonsterOpeningKind)
                    )
                )
                {
                    panel.transform.position = Vector3.zero;
                    target.transform.position = Vector3.up * .035f;
                    opening.Configure(
                        kind,
                        false,
                        .035f,
                        panel.transform,
                        target.transform
                    );
                    int token = motion.RequestOpening(opening);
                    Assert.That(token, Is.Positive, kind.ToString());
                    animator.Update(.3f);
                    AnimatorStateInfo state =
                        animator.GetCurrentAnimatorStateInfo(0);
                    Assert.That(
                        state.length,
                        Is.GreaterThan(.5f),
                        kind.ToString()
                    );
                    animator.Play(state.fullPathHash, 0, .5f);
                    animator.speed = 0f;
                    animator.Update(0f);
                    yield return null;
                    Vector3 initial = Palm();
                    grip.transform.position = initial + (Vector3.up * .025f);
                    grip.transform.up = Vector3
                        .Cross(
                            index.position - hand.position,
                            middle.position - hand.position
                        )
                        .normalized;
                    yield return new WaitForSeconds(.4f);
                    Assert.That(
                        panel.transform.position.y,
                        Is.GreaterThan(.005f),
                        kind.ToString()
                    );
                    Assert.That(
                        Vector3.Distance(Palm(), grip.transform.position),
                        Is.LessThan(.025f),
                        kind.ToString()
                    );

                    // Request the last contact frame, keeping the grip in
                    // reach to isolate the panel trajectory from arm limits.
                    animator.Play(state.fullPathHash, 0, .78f);
                    animator.Update(0f);
                    grip.transform.position = Palm();
                    yield return new WaitForSeconds(.35f);
                    Assert.That(opening.Opened, Is.True);
                    Assert.That(
                        panel.transform.position.y,
                        Is.EqualTo(.035f).Within(.001f),
                        kind.ToString()
                    );
                    if (kind == MonsterOpeningKind.Barrel)
                    {
                        Assert.That(opening.Inspected, Is.False);
                        Assert.That(motion.InspectBarrel(false), Is.True);
                        animator.Play("barrel_open", 0, .995f);
                        animator.Update(0f);
                        motion.Tick(.01f, 0f, 0f);
                        animator.speed = 1f;
                        animator.Update(.2f);
                        Assert.That(
                            animator
                                .GetCurrentAnimatorStateInfo(0)
                                .IsName("barrel_close")
                        );
                        animator.Play("barrel_close", 0, .43f);
                        animator.speed = 0f;
                        animator.Update(0f);
                        grip.transform.position = Palm();
                        yield return new WaitForSeconds(.4f);
                        Assert.That(opening.Opened, Is.False);
                        Assert.That(
                            panel.transform.position.y,
                            Is.EqualTo(0f).Within(.001f)
                        );
                    }

                    Assert.That(opening.Inspected, Is.True, kind.ToString());
                    motion.Cancel();
                    if (kind == MonsterOpeningKind.Locker)
                    {
                        // An attack can own the hand while the door stays open.
                        motion.Request("attack_backhand");
                        animator.Update(.3f);
                        yield return null;
                        Assert.That(opening.Opened, Is.True);
                        Assert.That(
                            motion.RequestClosing(opening),
                            Is.Positive
                        );
                        animator.Update(.3f);
                        animator.Play("locker_close", 0, .78f);
                        animator.speed = 0f;
                        animator.Update(0f);
                        grip.transform.position = Palm();
                        yield return new WaitForSeconds(.4f);
                        Assert.That(opening.Inspected, Is.True);
                        Assert.That(opening.Opened, Is.False);
                        Assert.That(
                            panel.transform.position.y,
                            Is.EqualTo(0f).Within(.001f)
                        );
                        motion.Cancel();
                    }

                    grip.transform.position = Vector3.up * 5f;
                }
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(panel);
                Object.Destroy(target);
            }
        }

        /// <summary>
        /// Blocks a closed leaf, a low lintel and a displaced head.
        /// </summary>
        /// <returns>Frames while the door pose is sampled.</returns>
        [UnityTest]
        public IEnumerator ChecksActualHeadDuringPassage()
        {
            GameObject actor = SpawnRig(
                out Animator animator,
                out MonsterAnimation motion
            );
            GameObject frame = new GameObject("Door frame");
            try
            {
                MonsterDoorway door = frame.AddComponent<MonsterDoorway>();
                door.Configure(.69f, 1.97f, .15f, false);
                actor.transform.position = Vector3.back * .9f;
                motion.BindRoom(null, frame.transform);
                Vector3 next = Vector3.back * .85f;
                Assert.That(motion.AllowsStep(next), Is.False);
                door.Configure(.69f, 1.3f, .15f, true);
                Assert.That(motion.AllowsStep(next), Is.False);
                door.Configure(.40f, 1.97f, .15f, true);
                Assert.That(motion.AllowsStep(next), Is.False);
                door.Configure(.71f, 1.97f, .15f, true);
                Assert.That(motion.AllowsStep(next), Is.False);
                motion.Tick(.01f, 0f, 0f);
                Assert.That(motion.PreparingPassage, Is.True);
                animator.Play("door_duck", 0, .995f);
                animator.Update(0f);
                motion.Tick(.01f, 0f, 0f);
                animator.Play("door_walk", 0, .45f);
                animator.Update(0f);
                yield return null;
                Assert.That(motion.AllowsStep(next), Is.True);
                Transform head = Joint(
                    actor.GetComponentsInChildren<Transform>(),
                    "Head"
                );
                Vector3 saved = head.position;
                head.position = new Vector3(0f, 1.92f, 0f);
                Assert.That(motion.AllowsStep(next), Is.False);
                head.position = saved;
                door.Open = false;
                Assert.That(motion.AllowsStep(next), Is.False);
                BoxCollider panel = frame.AddComponent<BoxCollider>();
                panel.size = new Vector3(.69f, 1.97f, .04f);
                panel.center = Vector3.up * .985f;
                door.Configure(.6912f, 1.971f, .15f, true, panel);
                Vector3 crossing = Vector3.forward * .2f;
                Assert.That(motion.AllowsStep(crossing), Is.False);
                panel.enabled = false;
                for (int step = 1; step <= 48; step++)
                {
                    animator.Play("door_walk", 0, step / 48f);
                    animator.Update(0f);
                    yield return null;
                    next = Vector3.forward * Mathf.Lerp(-.9f, 1.2f, step / 48f);
                    bool allowed = motion.AllowsStep(next);
                    string context =
                        $"Step {step}, z={next.z}, {motion.BlockedJoint} "
                        + $"{motion.BlockedJoint?.position}";
                    Assert.That(allowed, Is.True, context);
                    actor.transform.position = next;
                }

                motion.Tick(.01f, .4f, 0f);
                animator.Update(.25f);
                Assert.That(
                    animator
                        .GetCurrentAnimatorStateInfo(0)
                        .IsName("Base Layer.door_stand"),
                    Is.True
                );
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(frame);
            }
        }

        /// <summary>Rejects both grips inside the moving torso.</summary>
        /// <returns>The simulation of an impossible contact.</returns>
        [UnityTest]
        public IEnumerator ProtectsHandsFromAnAnchorInsideTheTorso()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Content/Prefabs/Monster/Monster.prefab"
            );
            GameObject actor = Object.Instantiate(prefab);
            try
            {
                Animator animator = actor.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                MonsterAnimation adapter =
                    actor.GetComponent<MonsterAnimation>();
                adapter.Request("idle", true);
                Assert.That(animator.speed, Is.EqualTo(.8f).Within(.001f));
                yield return new WaitForSeconds(.4f);
                animator.speed = 0f;
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform Bone(string suffix) =>
                    System.Array.Find(
                        bones,
                        bone =>
                            bone.name.EndsWith(
                                suffix,
                                System.StringComparison.Ordinal
                            )
                    );
                Transform chest = Bone("Spine2");
                foreach (bool left in new[] { true, false })
                {
                    adapter.SetHandContact(
                        chest,
                        Vector3.zero,
                        Vector3.up,
                        left,
                        0f,
                        1f
                    );
                }

                Transform[] probes = System.Array.FindAll(
                    bones,
                    bone =>
                        bone.name.Contains(
                            "Hand",
                            System.StringComparison.Ordinal
                        )
                );
                Assert.That(probes.Length, Is.GreaterThanOrEqualTo(32));
                float scale = animator.transform.lossyScale.x;
                for (float end = Time.time + .6f; Time.time < end; )
                {
                    yield return null;
                    foreach (Transform joint in probes)
                    {
                        float gap = Vector3.Distance(
                            joint.position,
                            chest.position
                        );
                        Assert.That(gap / scale, Is.GreaterThan(.1f));
                    }
                }
            }
            finally
            {
                Object.Destroy(actor);
            }
        }

        /// <summary>Grounds the avatar and tracks both prop anchors.</summary>
        /// <returns>The scene simulation.</returns>
        [UnityTest]
        public IEnumerator AdaptsBothHandsAndFeetOnTheGamePrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Content/Prefabs/Monster/Monster.prefab"
            );
            GameObject actor = Object.Instantiate(prefab);
            GameObject platform = new GameObject("Step");
            GameObject prop = new GameObject("Moving support");
            try
            {
                BoxCollider floor = platform.AddComponent<BoxCollider>();
                floor.center = new Vector3(0f, -.01f, 0f);
                floor.size = new Vector3(4f, .1f, 4f);
                Animator animator = actor.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                MonsterAnimation adapter =
                    actor.GetComponent<MonsterAnimation>();
                adapter.Request("idle", true);
                yield return new WaitForSeconds(.4f);
                animator.speed = 0f;
                Transform[] bones = actor.GetComponentsInChildren<Transform>();
                Transform Bone(string suffix) =>
                    System.Array.Find(
                        bones,
                        bone =>
                            bone.name.EndsWith(
                                suffix,
                                System.StringComparison.Ordinal
                            )
                    );
                Vector3 Palm(string side) =>
                    (
                        Bone(side + "Hand").position
                        + Bone(side + "HandMiddle1").position
                    ) / 2f;
                Vector3 Grip(string side)
                {
                    Vector3 hand = Bone(side + "Hand").position;
                    Vector3 normal = Vector3
                        .Cross(
                            Bone(side + "HandIndex1").position - hand,
                            Bone(side + "HandMiddle1").position - hand
                        )
                        .normalized;
                    Vector3 goal = Palm(side) + (Vector3.up * .04f);
                    adapter.SetHandContact(
                        prop.transform,
                        goal,
                        normal,
                        side == "Left",
                        0f,
                        1f
                    );
                    return goal;
                }

                Vector3 left = Grip("Left");
                Vector3 right = Grip("Right");
                prop.transform.position = Vector3.up * .02f;
                yield return new WaitForSeconds(.4f);
                foreach (string side in new[] { "Left", "Right" })
                {
                    float sole = SoleHeight(actor, Bone(side + "Foot"));
                    Assert.That(
                        sole,
                        Is.EqualTo(floor.bounds.max.y).Within(.006f),
                        side
                    );
                    Vector3 grip = side == "Left" ? left : right;
                    Assert.That(
                        Vector3.Distance(
                            Palm(side),
                            prop.transform.TransformPoint(grip)
                        ),
                        Is.LessThan(.006f)
                    );
                }

                adapter.Cancel();
                yield return null;
                Assert.That(
                    Vector3.Distance(Palm("Left"), left),
                    Is.GreaterThan(.02f)
                );
                Assert.That(actor.transform.position, Is.EqualTo(Vector3.zero));
            }
            finally
            {
                Object.Destroy(actor);
                Object.Destroy(platform);
                Object.Destroy(prop);
            }
        }

        /// <summary>
        /// Verifies that monster leaves space for the real player and has
        /// spatial sound.
        /// </summary>
        /// <returns>
        /// The coroutine that exercises the expected behavior.
        /// </returns>
        [UnityTest]
        public IEnumerator MonsterMaintainsClearanceAndSpatialSound()
        {
            GameObject root = new GameObject("Clearance test room");
            GameObject player = new GameObject("Player head");
            try
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Game/Content/Prefabs/Monster/Monster.prefab"
                );
                MonsterBrain monster = Object
                    .Instantiate(prefab, root.transform)
                    .GetComponent<MonsterBrain>();
                monster.transform.localPosition = new Vector3(0, 0, 1f);
                player.transform.position = new Vector3(0, 1.65f, 1.95f);
                MonsterNavigation graph = new MonsterNavigation(
                    new[]
                    {
                        new Vector3(-3, 0, -1),
                        new Vector3(3, 0, -1),
                        new Vector3(3, 0, 5),
                        new Vector3(-3, 0, 5),
                    },
                    new[] { 0, 1, 2, 0, 2, 3 }
                );
                monster.Initialize(
                    root.transform,
                    player.transform,
                    graph,
                    DifficultyProfile.Create(2)
                );
                float Distance() =>
                    Vector3
                        .ProjectOnPlane(
                            monster.transform.position
                                - player.transform.position,
                            Vector3.up
                        )
                        .magnitude;
                for (float until = Time.time + 3f; Time.time < until; )
                {
                    Assert.That(Distance(), Is.GreaterThanOrEqualTo(.67f));
                    yield return null;
                }

                player.transform.position =
                    monster.transform.position
                    + (monster.transform.forward * .15f)
                    + (Vector3.up * 1.65f);
                float before = Distance();
                yield return new WaitForSeconds(.7f);
                Assert.That(Distance(), Is.GreaterThan(before + .2f));
                AudioSource[] sources =
                    monster.GetComponentsInChildren<AudioSource>();
                Assert.That(
                    System.Array.Exists(
                        sources,
                        source =>
                            source.loop
                            && source.clip
                            && source.spatialBlend > .9f
                    ),
                    Is.True
                );
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(player);
            }
        }

        /// <summary>
        /// Verifies that attack window cannot hit through an obstacle and hits
        /// only once.
        /// </summary>
        /// <returns>
        /// The coroutine that exercises the expected behavior.
        /// </returns>
        [UnityTest]
        public IEnumerator AttackCannotHitThroughObstaclesOrHitTwice()
        {
            GameObject root = new GameObject("Combat test room");
            GameObject player = new GameObject("Player head");
            try
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Game/Content/Prefabs/Monster/Monster.prefab"
                );
                MonsterBrain monster = Object
                    .Instantiate(prefab, root.transform)
                    .GetComponent<MonsterBrain>();
                monster.transform.localPosition = new Vector3(0, 0, .3f);
                MonsterNavigation graph = new MonsterNavigation(
                    new[]
                    {
                        new Vector3(-2, 0, 0),
                        new Vector3(2, 0, 0),
                        new Vector3(2, 0, 5),
                        new Vector3(-2, 0, 5),
                    },
                    new[] { 0, 1, 2, 0, 2, 3 }
                );
                void KeepPlayerInFront() =>
                    player.transform.position =
                        monster.transform.position
                        + (monster.transform.forward * .75f)
                        + (Vector3.up * 1.65f);
                KeepPlayerInFront();
                monster.Initialize(
                    root.transform,
                    player.transform,
                    graph,
                    DifficultyProfile.Create(2)
                );
                int hits = 0;
                monster.PlayerHit += () => hits++;
                float deadline = Time.time + 6f;
                while (
                    monster.State != MonsterState.Attack && Time.time < deadline
                )
                {
                    KeepPlayerInFront();
                    yield return null;
                }

                Assert.That(monster.State, Is.EqualTo(MonsterState.Attack));
                KeepPlayerInFront();
                GameObject wall = GameObject.CreatePrimitive(
                    PrimitiveType.Cube
                );
                wall.transform.SetParent(root.transform, false);
                wall.transform.position =
                    monster.transform.position
                    + (monster.transform.forward * .4f)
                    + Vector3.up;
                wall.transform.rotation = monster.transform.rotation;
                wall.transform.localScale = new Vector3(.9f, 2f, .12f);
                Physics.SyncTransforms();
                deadline = Time.time + 5.5f;
                while (
                    monster.State == MonsterState.Attack && Time.time < deadline
                )
                {
                    yield return null;
                }

                Assert.That(hits, Is.EqualTo(0));
                monster.LethalHit = true;
                Object.Destroy(wall);
                yield return null;
                deadline = Time.time + 8f;
                while (
                    monster.State != MonsterState.Attack && Time.time < deadline
                )
                {
                    KeepPlayerInFront();
                    yield return null;
                }

                Assert.That(monster.State, Is.EqualTo(MonsterState.Attack));
                KeepPlayerInFront();

                // Contact occurs near the middle of the fatal gesture.
                // Death is deferred until the end of the held pose.
                Animator animator = monster.GetComponentInChildren<Animator>();
                yield return new WaitForSeconds(1.7f);
                Assert.That(
                    animator
                        .GetCurrentAnimatorStateInfo(0)
                        .IsName("attack_final"),
                    Is.True
                );
                Assert.That(hits, Is.Zero);
                deadline = Time.time + 3f;
                while (hits == 0 && Time.time < deadline)
                {
                    yield return null;
                }

                Assert.That(hits, Is.EqualTo(1));
                yield return new WaitForSeconds(.3f);
                Assert.That(hits, Is.EqualTo(1));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(player);
            }
        }

        /// <summary>
        /// Verifies that patrol hearing and stun run on the actual animated
        /// prefab.
        /// </summary>
        /// <returns>
        /// The coroutine that exercises the expected behavior.
        /// </returns>
        [UnityTest]
        public IEnumerator PatrolHearingAndStunRunOnTheActualAnimatedPrefab()
        {
            GameObject root = new GameObject("Test room");
            GameObject player = new GameObject("Hidden player");
            GameObject source = new GameObject("Noise source");
            try
            {
                player.transform.position = new Vector3(20, 1.65f, 20);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Game/Content/Prefabs/Monster/Monster.prefab"
                );
                Assert.That(prefab, Is.Not.Null);
                MonsterBrain monster = Object
                    .Instantiate(prefab, root.transform)
                    .GetComponent<MonsterBrain>();
                monster.transform.localPosition = new Vector3(.3f, 0, .3f);

                // Face both possible patrol points. A random initial pivot
                // can otherwise occupy the whole movement sample.
                monster.transform.localRotation = Quaternion.Euler(0, 45, 0);
                MonsterNavigation graph = new MonsterNavigation(
                    new[]
                    {
                        new Vector3(0, 0, 0),
                        new Vector3(5, 0, 0),
                        new Vector3(5, 0, 5),
                        new Vector3(0, 0, 5),
                    },
                    new[] { 0, 1, 2, 0, 2, 3 }
                );
                monster.Initialize(
                    root.transform,
                    player.transform,
                    graph,
                    DifficultyProfile.Create(2)
                );
                Assert.That(monster.State, Is.EqualTo(MonsterState.Patrol));
                Vector3 start = monster.transform.position;
                yield return new WaitForSeconds(2.5f);
                Assert.That(
                    Vector3.Distance(start, monster.transform.position),
                    Is.GreaterThan(.05f)
                );

                PhysicalItemEvents.Publish(
                    new NoiseEvent(
                        monster.transform.position
                            + monster.transform.forward
                            + Vector3.up,
                        3f,
                        NoiseKind.ThrownItem,
                        source
                    )
                );
                yield return new WaitForSeconds(.35f);
                Assert.That(monster.State, Is.EqualTo(MonsterState.Alert));

                ImpactRule stun = new ImpactRule
                {
                    Effect = ImpactEffect.Stun,
                    MinImpactStrength = .2f,
                    Duration = 1.1f,
                };
                PhysicalItemEvents.Publish(
                    new ImpactEvent(
                        source,
                        monster.GetComponent<Collider>(),
                        monster.transform.position,
                        3f,
                        1f,
                        new[] { stun }
                    )
                );
                Assert.That(
                    monster.State,
                    Is.EqualTo(MonsterState.HitReaction)
                );
                Animator animator = monster.GetComponentInChildren<Animator>();
                bool sawCollapse = false;
                float deadline = Time.time + 3f;
                while (
                    monster.State != MonsterState.Stunned
                    && Time.time < deadline
                )
                {
                    sawCollapse |= animator
                        .GetCurrentAnimatorStateInfo(0)
                        .IsName("hit_to_stunned");
                    yield return null;
                }

                Assert.That(sawCollapse, Is.True);

                Assert.That(monster.State, Is.EqualTo(MonsterState.Stunned));
                Vector3 stopped = monster.transform.position;
                yield return new WaitForSeconds(.25f);
                Assert.That(
                    Vector3.Distance(stopped, monster.transform.position),
                    Is.LessThan(.001f)
                );
                deadline = Time.time + 6f;
                while (
                    monster.State
                        is MonsterState.Stunned
                            or MonsterState.Recover
                    && Time.time < deadline
                )
                {
                    yield return null;
                }

                Assert.That(
                    monster.State,
                    Is.Not.EqualTo(MonsterState.Stunned)
                );
                Assert.That(
                    monster.State,
                    Is.Not.EqualTo(MonsterState.Recover)
                );
                stun.Effect = ImpactEffect.Reaction;
                PhysicalItemEvents.Publish(
                    new ImpactEvent(
                        source,
                        monster.GetComponent<Collider>(),
                        monster.transform.position,
                        3f,
                        1f,
                        new[] { stun }
                    )
                );
                Assert.That(
                    monster.State,
                    Is.EqualTo(MonsterState.HitReaction)
                );
                deadline = Time.time + 3f;
                while (
                    monster.State == MonsterState.HitReaction
                    && Time.time < deadline
                )
                {
                    Assert.That(
                        animator
                            .GetCurrentAnimatorStateInfo(0)
                            .IsName("hit_to_stunned"),
                        Is.False
                    );
                    yield return null;
                }

                Assert.That(monster.State, Is.EqualTo(MonsterState.Recover));
                monster.SetPlaying(false);
                stopped = monster.transform.position;
                yield return new WaitForSeconds(.3f);
                Assert.That(
                    Vector3.Distance(stopped, monster.transform.position),
                    Is.LessThan(.001f)
                );
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(player);
                Object.Destroy(source);
            }
        }

        /// <summary>
        /// Verifies that falling item publishes one noise and impact for its
        /// contact.
        /// </summary>
        /// <returns>
        /// The coroutine that exercises the expected behavior.
        /// </returns>
        [UnityTest]
        public IEnumerator FallingItemPublishesOneNoiseAndImpactForItsContact()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Vector3.down * .5f;
            floor.transform.localScale = new Vector3(4, 1, 4);
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.transform.localScale = Vector3.one * .15f;
            item.transform.position = Vector3.up;
            Rigidbody rigidbody = item.AddComponent<Rigidbody>();
            rigidbody.mass = .5f;
            item.AddComponent<ItemImpactEmitter>();
            int noises = 0,
                impacts = 0;
            void Hear(NoiseEvent noise)
            {
                if (noise.Source == item)
                {
                    noises++;
                }
            }

            void Hit(ImpactEvent impact)
            {
                if (impact.Item == item)
                {
                    impacts++;
                }
            }

            PhysicalItemEvents.Noise += Hear;
            PhysicalItemEvents.Impact += Hit;
            try
            {
                float deadline = Time.time + 2f;
                while (impacts == 0 && Time.time < deadline)
                {
                    yield return null;
                }

                Assert.That(impacts, Is.EqualTo(1));
                Assert.That(noises, Is.EqualTo(1));
                yield return new WaitForSeconds(.2f);
                Assert.That(impacts, Is.EqualTo(noises));
            }
            finally
            {
                PhysicalItemEvents.Noise -= Hear;
                PhysicalItemEvents.Impact -= Hit;
                Object.Destroy(item);
                Object.Destroy(floor);
            }
        }

        /// <summary>Check contact and recovery for one table size.</summary>
        /// <param name="height">Expected surface height.</param>
        /// <param name="sample">Reusable deformed mesh.</param>
        /// <returns>Frames through the full inspection.</returns>
        private static IEnumerator CheckHeight(float height, Mesh sample)
        {
            MonsterTablePreview view =
                Object.FindFirstObjectByType<MonsterTablePreview>();
            MonsterAnimation motion =
                view.GetComponentInChildren<MonsterAnimation>(true);
            GameObject actor = motion.gameObject;
            Assert.AreEqual(
                1,
                actor.GetComponentsInChildren<LODGroup>(true).Length
            );
            Animator animator = actor.GetComponentInChildren<Animator>(true);
            Transform[] bones = actor.GetComponentsInChildren<Transform>(true);
            Transform head = Joint(bones, "Head");
            Transform hand = Joint(bones, "RightHand");
            Transform left = Joint(bones, "LeftLeg");
            Transform right = Joint(bones, "RightLeg");
            Transform chest = Joint(bones, "Spine2");
            Transform[] free = Joint(bones, "LeftHand")
                .GetComponentsInChildren<Transform>();
            BoxCollider top = view.GetComponentsInChildren<BoxCollider>(true)
                .Single(box => box.name == "Table");
            MeshRenderer mesh = top.GetComponentInChildren<MeshRenderer>(true);
            SkinnedMeshRenderer skin = actor
                .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .OrderByDescending(item => item.sharedMesh.vertexCount)
                .First();
            Transform wrist = Joint(bones, "LeftHand");
            List<Vector3> vertices = new();
            float deadline = Time.time + 30f;
            float nearest = float.PositiveInfinity;
            float handGap = float.PositiveInfinity;
            float thighGap = float.PositiveInfinity;
            float lowest = float.PositiveInfinity;
            WristTravel travel = new WristTravel(wrist.position);
            bool checkedPalm = false;
            while (Time.time < deadline)
            {
                yield return null;
                AnimatorStateInfo pose = animator.GetCurrentAnimatorStateInfo(
                    0
                );
                travel.Sample(
                    wrist.position,
                    pose.normalizedTime,
                    motion.Busy,
                    checkedPalm
                );
                if (!motion.Busy)
                {
                    if (
                        checkedPalm
                        && pose.IsName("idle")
                        && !animator.IsInTransition(0)
                    )
                    {
                        break;
                    }

                    continue;
                }

                if (!pose.IsName("look_under_table"))
                {
                    continue;
                }

                lowest = LowestPoint(wrist, skin, sample, vertices, lowest);

                Vector3 edge = top.transform.TransformPoint(
                    top.center - (Vector3.forward * top.size.z * .5f)
                );
                Vector3 normal = top.transform.forward;
                nearest = Mathf.Min(
                    nearest,
                    Vector3.Dot(edge - head.position, normal)
                );
                foreach (Transform digit in free)
                {
                    handGap = Mathf.Min(
                        handGap,
                        Vector3.Dot(edge - digit.position, normal)
                    );
                }

                thighGap = Mathf.Min(
                    thighGap,
                    Mathf.Min(
                        Vector3.Distance(chest.position, left.position),
                        Vector3.Distance(chest.position, right.position)
                    )
                );
                if (checkedPalm || pose.normalizedTime < .5f)
                {
                    continue;
                }

                checkedPalm = true;
                float spread = Vector3.Distance(left.position, right.position);
                Debug.Log($"TablePreview {height} m, knees {spread}");
                Assert.Greater(spread, .75f);

                Assert.That(top.bounds.max.y, Is.EqualTo(height).Within(.001f));
                Assert.That(
                    mesh.bounds.max.y,
                    Is.EqualTo(height).Within(.001f)
                );
                Vector3 grip = actor.transform.InverseTransformPoint(
                    hand.position
                );
                Debug.Log(
                    $"TablePreview {height} m, head {head.position}, "
                        + $"wrist {grip}"
                );
                Assert.Less(head.position.y + .15f, top.bounds.min.y);
                AssertPlantedHand(actor, hand, top);
            }

            Debug.Log(
                $"TablePreview head {nearest}, hand {handGap}, "
                    + $"knee to chest {thighGap}"
            );
            Debug.Log(
                $"TablePreview floor {lowest}, step {travel.Jump} "
                    + $"at {travel.Worst}, "
                    + $"idle {travel.Handoff}"
            );
            Assert.Less(Time.time, deadline);
            Assert.IsTrue(checkedPalm);
            Assert.IsFalse(motion.Busy);
            Assert.Greater(nearest, .18f);
            Assert.Greater(handGap, .045f);
            Assert.Greater(thighGap, .30f);
            Assert.Less(travel.Jump, .055f);
            Assert.Less(travel.Handoff, .035f);
            Assert.IsFalse(float.IsInfinity(lowest));
            Assert.GreaterOrEqual(lowest, 0f);
        }

        /// <summary>Sample deformed fingertips near the ground.</summary>
        /// <param name="wrist">Free hand.</param>
        /// <param name="skin">Visible mesh.</param>
        /// <param name="sample">Bake destination.</param>
        /// <param name="vertices">Reusable vertex list.</param>
        /// <param name="lowest">Smallest height so far.</param>
        /// <returns>Smallest height including this frame.</returns>
        private static float LowestPoint(
            Transform wrist,
            SkinnedMeshRenderer skin,
            Mesh sample,
            List<Vector3> vertices,
            float lowest
        )
        {
            if (wrist.position.y < .55f)
            {
                skin.BakeMesh(sample, true);
                sample.GetVertices(vertices);
                Matrix4x4 world = skin.transform.localToWorldMatrix;
                foreach (Vector3 vertex in vertices)
                {
                    Vector3 point = world.MultiplyPoint3x4(vertex);
                    if ((point - wrist.position).sqrMagnitude < .2f)
                    {
                        lowest = Mathf.Min(lowest, point.y);
                    }
                }
            }

            return lowest;
        }

        /// <summary>Samples all constrained joints across one action.</summary>
        /// <param name="animator">The active animator.</param>
        /// <param name="bones">Instantiated transforms.</param>
        /// <param name="fixedJoints">Anatomical landmarks to check.</param>
        /// <param name="name">Name of the action state.</param>
        private static void AssertFixedPose(
            Animator animator,
            Transform[] bones,
            string[] fixedJoints,
            string name
        )
        {
            animator.Play(name, 0, 0f);
            animator.Update(0f);
            Transform[] joints = System.Array.ConvertAll(
                fixedJoints,
                suffix => Joint(bones, suffix)
            );
            Vector3[] start = System.Array.ConvertAll(
                joints,
                joint => joint.position
            );
            foreach (float time in new[] { .15f, .5f, .83f, .98f })
            {
                animator.Play(name, 0, time);
                animator.Update(0f);
                for (int i = 0; i < joints.Length; i++)
                {
                    float drift = Vector3.Distance(
                        start[i],
                        joints[i].position
                    );
                    Assert.That(
                        drift,
                        Is.LessThan(.001f),
                        name + fixedJoints[i]
                    );
                }
            }
        }

        /// <summary>Checks the skin against the support plane.</summary>
        /// <param name="actor">Production rig.</param>
        /// <param name="wrist">Root of the planted hand.</param>
        /// <param name="table">Surface under the hand.</param>
        private static void AssertPlantedHand(
            GameObject actor,
            Transform wrist,
            BoxCollider table
        )
        {
            SkinnedMeshRenderer skin = actor
                .GetComponentsInChildren<SkinnedMeshRenderer>()
                .OrderByDescending(renderer => renderer.sharedMesh.vertexCount)
                .First();
            Vector3 up = table.transform.up;
            Vector3 top = table.transform.TransformPoint(
                table.center + (Vector3.up * table.size.y * .5f)
            );
            Transform[] joints = wrist.GetComponentsInChildren<Transform>();
            Transform middle = Joint(joints, "RightHandMiddle1");
            Vector3 forward = (middle.position - wrist.position).normalized;
            float length = Vector3.Distance(wrist.position, middle.position);
            float lowest = float.PositiveInfinity;
            float palm = float.PositiveInfinity;
            Mesh mesh = new Mesh();
            try
            {
                // The runtime mesh is not CPU readable. Sample the deformed
                // skin around every phalanx, excluding the forearm.
                skin.BakeMesh(mesh, true);
                foreach (Vector3 vertex in mesh.vertices)
                {
                    Vector3 point = skin.transform.TransformPoint(vertex);
                    Vector3 delta = point - wrist.position;
                    float along = Vector3.Dot(delta, forward);
                    if (along < 0f || delta.sqrMagnitude > .45f * .45f)
                    {
                        continue;
                    }

                    if (
                        !joints.Any(j =>
                            (point - j.position).sqrMagnitude <= .01f
                        )
                    )
                    {
                        continue;
                    }

                    float gap = Vector3.Dot(point - top, up);
                    lowest = Mathf.Min(lowest, gap);
                    if (along <= length)
                    {
                        palm = Mathf.Min(palm, gap);
                    }
                }

                Assert.That(lowest, Is.GreaterThanOrEqualTo(0f));
                Assert.That(palm, Is.InRange(0f, .006f));
            }
            finally
            {
                Object.Destroy(mesh);
            }
        }

        /// <summary>Measures skin below the ankle.</summary>
        /// <param name="actor">The skinned production model.</param>
        /// <param name="ankle">Ankle identifying one foot.</param>
        /// <returns>Lowest world-space vertex near that ankle.</returns>
        private static float SoleHeight(GameObject actor, Transform ankle)
        {
            SkinnedMeshRenderer skin = actor
                .GetComponentsInChildren<SkinnedMeshRenderer>()
                .OrderByDescending(renderer => renderer.sharedMesh.vertexCount)
                .First();
            Mesh mesh = new Mesh();
            try
            {
                // TransformPoint applies the scale of the production prefab.
                // Ask for local vertices so it is applied exactly once.
                skin.BakeMesh(mesh, true);
                float bottom = float.PositiveInfinity;
                foreach (Vector3 vertex in mesh.vertices)
                {
                    Vector3 point = skin.transform.TransformPoint(vertex);
                    Vector3 offset = point - ankle.position;
                    offset.y = 0f;
                    if (offset.magnitude < .18f)
                    {
                        bottom = Mathf.Min(bottom, point.y);
                    }
                }

                return bottom;
            }
            finally
            {
                Object.Destroy(mesh);
            }
        }

        /// <summary>Samples the requested phase at fixed time.</summary>
        /// <param name="animator">The active test rig.</param>
        /// <param name="clip">The attack state on the base layer.</param>
        /// <param name="phase">The normalized point to sample.</param>
        private static void SampleStrike(
            Animator animator,
            string clip,
            float phase
        )
        {
            animator.Play(clip, 0, phase);
            animator.speed = 0f;
            animator.Update(0f);
        }

        /// <summary>Loads the production rig with offscreen updates.</summary>
        /// <param name="animator">Player of the imported clips.</param>
        /// <param name="motion">Runtime contact adapter.</param>
        /// <returns>Instance owned by the test.</returns>
        private static GameObject SpawnRig(
            out Animator animator,
            out MonsterAnimation motion
        )
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Content/Prefabs/Monster/Monster.prefab"
            );
            GameObject actor = Object.Instantiate(prefab);
            animator = actor.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            motion = actor.GetComponent<MonsterAnimation>();
            return actor;
        }

        /// <summary>Finds one anatomical joint in the imported rig.</summary>
        /// <param name="bones">Instantiated transforms.</param>
        /// <param name="suffix">Bone without its FBX namespace.</param>
        /// <returns>Actual transform used by the skin.</returns>
        private static Transform Joint(Transform[] bones, string suffix) =>
            System.Array.Find(
                bones,
                j => j.name.EndsWith(suffix, System.StringComparison.Ordinal)
            );

        /// <summary>Track wrist movement on the return to idle.</summary>
        private sealed class WristTravel
        {
            private Vector3 _last;

            /// <summary>
            /// Initializes a new instance of the
            /// <see cref="WristTravel"/> class.
            /// </summary>
            /// <param name="start">Position before the movement.</param>
            internal WristTravel(Vector3 start) => this._last = start;

            /// <summary>Gets the largest displacement in a frame.</summary>
            internal float Jump { get; private set; }

            /// <summary>Gets the phase of maximum displacement.</summary>
            internal float Worst { get; private set; }

            /// <summary>Gets the largest displacement on release.</summary>
            internal float Handoff { get; private set; }

            /// <summary>Record an inspection or idle transition.</summary>
            /// <param name="point">Current wrist position.</param>
            /// <param name="phase">Normalized time.</param>
            /// <param name="busy">Inspection in progress.</param>
            /// <param name="checkedPalm">Reached contact.</param>
            internal void Sample(
                Vector3 point,
                float phase,
                bool busy,
                bool checkedPalm
            )
            {
                float step = Vector3.Distance(this._last, point);
                this._last = point;
                if ((busy || checkedPalm) && step > this.Jump)
                {
                    this.Jump = step;
                    this.Worst = phase;
                }

                if (checkedPalm && (!busy || phase >= .95f))
                {
                    this.Handoff = Mathf.Max(this.Handoff, step);
                }
            }
        }
    }
}
#endif
