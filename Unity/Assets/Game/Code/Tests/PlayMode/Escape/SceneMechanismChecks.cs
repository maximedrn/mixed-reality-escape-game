#if UNITY_EDITOR
namespace Project.Tests.PlayMode
{
    using System.Collections;
    using System.Linq;
    using System.Reflection;
    using NUnit.Framework;
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;

    /// <summary>
    /// Operates the actual physical fixtures from the captured room.
    /// </summary>
    internal static class SceneMechanismChecks
    {
        /// <summary>
        /// Earns each installed reward through its real conditions.
        /// </summary>
        /// <param name="escape">The live calibrated room.</param>
        /// <returns>Frames through the ball's physics state changes.</returns>
        internal static IEnumerator Solve(SalonEscape escape)
        {
            Transform head = Camera.main.transform;
            AlchemyLab lab = escape.GetComponentInChildren<AlchemyLab>();
            if (lab)
            {
                yield return Brew(lab);
            }

            CounterweightChain chain =
                escape.GetComponentInChildren<CounterweightChain>();
            if (chain)
            {
                Transform hook = Read<Transform>(chain, "_hook");
                PuzzleControl pull = Read<PuzzleControl>(chain, "_pull");
                CapsuleCollider grip = pull.GetComponent<CapsuleCollider>();
                HandItemController hand = new();
                yield return GripFromPads(hand, grip, grip.radius);
                Assert.That(pull.Held, Is.True);
                float hookHeight = hook.position.y;
                pull.Slide(pull.Grip + (Vector3.down * .04f));
                for (int step = 0; step < 12; ++step)
                {
                    chain.Tick(head, .02f);
                }

                Assert.That(hook.position.y, Is.LessThan(hookHeight));
                hand.Cancel();
                pull.ResetControl();
                Read<PuzzlePiece>(chain, "_weight")
                    .LocateAt(hook.position, hook.rotation);
                chain.Tick(head, 2f);
            }

            TiltMaze maze = escape.GetComponentInChildren<TiltMaze>();
            if (maze)
            {
                yield return Tilt(maze);
            }
        }

        /// <summary>Grabs a prop with thumb and two fingers.</summary>
        /// <param name="hand">The real hand input controller.</param>
        /// <param name="shape">The physical book or grip collider.</param>
        /// <param name="span">The distance of the pads from the center.</param>
        /// <returns>Frames through the input dwell.</returns>
        internal static IEnumerator GripFromPads(
            HandItemController hand,
            Collider shape,
            float span
        )
        {
            Physics.SyncTransforms();
            Vector3 center = shape.bounds.center;
            Vector3 across = shape.transform.right * span;
            Vector3 up = shape.transform.up * (span * .30f);
            Vector3 far = center + Vector3.up;
            Vector3[] tips =
            {
                center + across,
                center - across,
                center - across + up,
                far,
                far,
            };
            Pose wrist = new(center, shape.transform.rotation);
            hand.Poll(true, HandGesture.OpenHand, wrist, far, null);
            hand.Poll(true, HandGesture.Unknown, wrist, center, null, tips);
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
            );
            hand.Poll(true, HandGesture.Unknown, wrist, center, null, tips);
        }

        /// <summary>
        /// Brews the recipe and retrieves its key from the cauldron.
        /// </summary>
        /// <param name="lab">The installed alchemy table.</param>
        /// <returns>
        /// Simulation frames through the reaction.
        /// </returns>
        private static IEnumerator Brew(AlchemyLab lab)
        {
            PuzzlePiece[] vials = Read<PuzzlePiece[]>(lab, "_ingredients");
            AlchemyRecipe recipe = Read<AlchemyRecipe>(lab, "_recipe");
            Transform bowl = Read<Transform>(lab, "_cauldron");
            Assert.That(vials.Length, Is.EqualTo(5));
            MeshFilter shell = bowl
                .parent.GetComponentsInChildren<MeshFilter>()
                .Single(part => part.sharedMesh.name == "Pot");
            Assert.That(shell.sharedMesh.bounds.size.x, Is.InRange(.19f, .23f));
            foreach (PuzzlePiece vial in vials)
            {
                CheckObjectGrip(vial);
                Assert.That(vial.Body.isKinematic, Is.True);
                Assert.That(
                    vial.GetComponent<ObjectGrip>().DropsFromMount,
                    Is.True
                );
            }

            yield return CheckVialInPalm(vials[0]);
            yield return CheckCapAssist(vials[0]);
            ReleasePartialCap(vials[0]);
            Unscrew(vials[0], true);
            ScrewCapContact cap = vials[0]
                .GetComponentInChildren<ScrewCapContact>();
            Rigidbody loose = Read<Rigidbody>(cap, "_loose");
            yield return ThrowPastRange(vials[0]);
            Assert.That(cap.IsOpen || loose.gameObject.activeSelf, Is.False);
            Assert.That(
                Read<Transform>(cap, "_cap").parent,
                Is.SameAs(Read<Transform>(cap, "_neck"))
            );

            int unwanted = Enumerable
                .Range(0, vials.Length)
                .Except(recipe.Ingredients)
                .First();
            PuzzlePiece wrong = vials[unwanted];
            PourInto(wrong, bowl, true);
            wrong.transform.position += Vector3.right * .3f;
            PourVolume(lab, wrong, .20f);
            Assert.That(lab.Recipe, Is.SameAs(recipe));
            Assert.That(Read<Renderer>(lab, "_mix").enabled, Is.False);
            wrong.transform.position -= Vector3.right * .3f;
            PourVolume(lab, wrong, .20f, inspect: true);
            CheckRejected(lab, recipe);

            recipe = lab.Recipe;
            PuzzlePiece first = vials[recipe.Ingredients[0]];
            PuzzlePiece second = vials[recipe.Ingredients[1]];
            first.GetComponent<VialLiquid>().Refill();
            PourInto(first, bowl, false);
            PourVolume(lab, first, .40f);
            Assert.That(
                Read<float>(lab, "_dose"),
                Is.EqualTo(.40f).Within(.001f)
            );
            Renderer pool = Read<Renderer>(lab, "_mix");
            Assert.That(pool.enabled, Is.True);
            float firstLevel = pool.transform.localPosition.y;
            Assert.That(firstLevel, Is.GreaterThan(.081f));
            PourVolume(lab, first, .05f);
            Assert.That(
                pool.transform.localPosition.y,
                Is.GreaterThan(firstLevel)
            );
            Vector3 firstPour = first.transform.position;
            first.transform.position += Vector3.right * .3f;
            PourInto(second, bowl, true);
            PourVolume(lab, second, .10f);
            Assert.That(lab.Recipe, Is.SameAs(recipe));
            Assert.That(Read<int>(lab, "_ingredient"), Is.Zero);
            Assert.That(
                Read<float>(lab, "_dose"),
                Is.EqualTo(.45f).Within(.001f)
            );
            second.LocateAtHome();
            first.transform.position = firstPour;
            PourVolume(lab, first, 1f - .45f);
            first.LocateAtHome();
            PourInto(second, bowl, true);
            PourVolume(lab, second, .12f);
            Assert.That(lab.Recipe, Is.SameAs(recipe));
            Assert.That(Read<int>(lab, "_ingredient"), Is.EqualTo(1));
            second.LocateAtHome();

            int wrongIndex = Enumerable
                .Range(0, vials.Length)
                .Except(recipe.Ingredients)
                .First();
            PuzzlePiece recalled = vials[wrongIndex];
            Rigidbody body = recalled.Body;
            Vector3 home = body.position;
            HandItemController hand = new();
            Pose wrist = new(body.position, Quaternion.identity);
            hand.Poll(true, HandGesture.OpenHand, wrist, wrist.position, null);
            hand.Poll(
                true,
                HandGesture.ClosedHand,
                wrist,
                wrist.position,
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
                wrist.position,
                null,
                simulatedGrip: true
            );
            Assert.That(hand.Held, Is.SameAs(body));
            PourInto(recalled, bowl, true);
            PourVolume(lab, recalled, .96f, inspect: true);
            CheckRejected(lab, recipe);
            hand.Move();
            Assert.That(hand.Held, Is.Null);
            Assert.That(body.isKinematic, Is.True);
            Assert.That(
                Vector3.Distance(body.position, home),
                Is.LessThan(.002f)
            );
            foreach (PuzzlePiece vial in vials)
            {
                vial.LocateAtHome();
            }

            CheckShortDose(lab, bowl, vials);
            PuzzlePiece last = MixRecipe(lab, bowl, vials, lab.Recipe);
            Assert.That(lab.Solved, Is.True);
            Assert.That(lab.Key.gameObject.activeSelf, Is.True);
            Assert.That(lab.Key.Body.useGravity, Is.True);
            Assert.That(lab.Key.Body.isKinematic, Is.False);
            Assert.That(Read<Renderer>(lab, "_mix").enabled, Is.False);
            Assert.That(
                lab.GetComponentsInChildren<VialLiquid>().Length,
                Is.EqualTo(vials.Length)
            );
            MeshCollider metal = lab.Key.GetComponentInChildren<MeshCollider>();
            Assert.That(metal.convex, Is.True);
            Assert.That(lab.Key.Body.automaticCenterOfMass, Is.True);
            Assert.That(lab.Key.Body.automaticInertiaTensor, Is.True);
            Vector3 keyAt = bowl.InverseTransformPoint(lab.Key.Body.position);
            Assert.That(keyAt.x, Is.EqualTo(0f).Within(.002f));
            Assert.That(keyAt.z, Is.EqualTo(0f).Within(.002f));
            Assert.That(keyAt.y, Is.GreaterThan(.03f));
            MeshCollider pot =
                bowl.parent.GetComponentInChildren<MeshCollider>();
            Assert.That(pot.convex, Is.False);
            Physics.SyncTransforms();
            Ray dropAxis = new(bowl.position + Vector3.up, Vector3.down);
            Assert.That(
                pot.Raycast(dropAxis, out RaycastHit bottom, 2f),
                Is.True
            );
            Assert.That(bottom.point.y, Is.LessThan(bowl.position.y - .04f));
            Assert.That(metal.bounds.min.y, Is.GreaterThan(pot.bounds.max.y));

            Color pigment = Read<Color>(lab, "_lastPigment");
            ParticleSystem cloud = Read<ParticleSystem>(lab, "_smoke");
            Color tint = cloud.main.startColor.color;
            Assert.That(tint.r, Is.EqualTo(pigment.r));
            Assert.That(tint.g, Is.EqualTo(pigment.g));
            Assert.That(tint.b, Is.EqualTo(pigment.b));
            Assert.That(cloud.particleCount, Is.Positive);
            last.LocateAtHome();
            yield return new WaitForSeconds(.65f);
            float rest = lab.Key.Body.position.y;
            Assert.That(rest, Is.LessThan(bowl.position.y));
            Assert.That(rest, Is.GreaterThan(bottom.point.y));
            Assert.That(
                Mathf.Abs(Vector3.Dot(lab.Key.transform.up, Vector3.up)),
                Is.GreaterThan(.65f)
            );
            yield return CheckKeyRing(lab.Key);
        }

        /// <summary>Checks the key's authored finger contact in use.</summary>
        /// <param name="key">The physical reward from the cauldron.</param>
        /// <returns>Time through grasping the key.</returns>
        private static IEnumerator CheckKeyRing(PuzzlePiece key)
        {
            ObjectGrip grip = key.GetComponent<ObjectGrip>();
            Transform ring = Read<Transform>(grip, "_fingerAnchor");
            key.LocateAt(
                key.Body.position + (Vector3.up * .32f),
                key.Body.rotation
            );
            key.Body.isKinematic = true;
            Physics.SyncTransforms();

            Vector3 at = ring.position;
            Pose wrist = new(at + (Vector3.back * .06f), Quaternion.identity);
            Vector3[] pads =
            {
                at - (Vector3.right * .01f),
                at + (Vector3.right * .01f),
                Vector3.positiveInfinity,
                Vector3.positiveInfinity,
                Vector3.positiveInfinity,
            };
            HandItemController hand = new();
            hand.Poll(true, HandGesture.OpenHand, wrist, at, null);
            Hold();
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
            );
            Hold();
            Assert.That(hand.Held, Is.SameAs(key.Body));
            for (int step = 0; step < 15; step++)
            {
                hand.Move();
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                Vector3.Distance(ring.position, at),
                Is.LessThan(.003f)
            );
            hand.Cancel();
            key.LocateAtHome();

            void Hold() =>
                hand.Poll(
                    true,
                    HandGesture.PinchIndex,
                    wrist,
                    at,
                    null,
                    pads,
                    simulatedGrip: true
                );
        }

        /// <summary>Checks that an interrupted twist frees the cap.</summary>
        /// <param name="vial">An ingredient bottle in its rest pose.</param>
        /// <returns>
        /// Time through a partial twist and assisted opening.
        /// </returns>
        private static IEnumerator CheckCapAssist(PuzzlePiece vial)
        {
            ReleasePartialCap(vial);
            ScrewCapContact cap =
                vial.GetComponentInChildren<ScrewCapContact>();
            float delay = GameConfiguration.Float(
                SettingId.Escape_CapAssistDelay
            );
            float speed = GameConfiguration.Float(
                SettingId.Escape_CapAssistSpeed
            );
            float angle = GameConfiguration.Float(SettingId.Escape_CapTurn);
            yield return new WaitForSeconds(delay + (angle / speed) + .08f);
            Assert.That(cap.IsOpen, Is.True);
            Rigidbody loose = Read<Rigidbody>(cap, "_loose");
            Assert.That(
                loose.gameObject.activeSelf && loose.useGravity,
                Is.True
            );
            vial.GetComponent<ItemImpactEmitter>().ResetForSession();
        }

        /// <summary>Checks the wrist-relative pose of a capped vial.</summary>
        /// <param name="vial">A real ingredient bottle from the table.</param>
        /// <returns>Frames through settling into the palm.</returns>
        private static IEnumerator CheckVialInPalm(PuzzlePiece vial)
        {
            foreach (bool left in new[] { false, true })
            {
                vial.LocateAt(
                    vial.Body.position + (Vector3.up * .35f),
                    vial.Body.rotation
                );
                vial.Body.isKinematic = true;
                Physics.SyncTransforms();
                CapsuleCollider glass = vial.GetComponent<CapsuleCollider>();
                ScrewCapContact cap =
                    vial.GetComponentInChildren<ScrewCapContact>();
                Vector3 center = glass.bounds.center;
                Pose wrist = new(center, Quaternion.identity);
                Vector3 knuckles = center + (Vector3.forward * .08f);
                Vector3 thumbSide = left ? Vector3.left : Vector3.right;
                Vector3 gap = knuckles + (thumbSide * .025f);
                HandItemController hand = new();
                hand.SetSide(left);
                hand.Poll(true, HandGesture.OpenHand, wrist, center, null);
                Hold();
                yield return new WaitForSecondsRealtime(
                    GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
                );
                Hold();
                Assert.That(hand.Held, Is.SameAs(vial.Body));
                for (int step = 0; step < 15; ++step)
                {
                    hand.Move();
                    yield return new WaitForFixedUpdate();
                }

                Vector3 palm = (knuckles + center) * .5f;
                Vector3 normal = left ? Vector3.up : Vector3.down;
                float depth = GameConfiguration.Float(
                    SettingId.Ui_Hands_PalmGripDepth
                );
                Vector3 expected = palm + (normal * depth);
                Vector3 opening = cap.transform.position - glass.bounds.center;
                Assert.That(
                    Vector3.Distance(glass.bounds.center, expected),
                    Is.LessThan(.003f)
                );
                Assert.That(
                    Vector3.Angle(opening, gap - palm),
                    Is.LessThan(3f)
                );
                yield return OpenCapInOtherHand(hand, vial.Body, cap);
                hand.Cancel();
                vial.GetComponent<ItemImpactEmitter>().ResetForSession();

                void Hold()
                {
                    hand.Poll(
                        new GripObservation(
                            true,
                            HandGesture.ClosedHand,
                            wrist,
                            center,
                            simulated: true,
                            knuckles: knuckles,
                            fingerWeb: gap
                        ),
                        null,
                        default
                    );
                }
            }
        }

        /// <summary>Pulls a capped vial without taking over its body.</summary>
        /// <param name="owner">The hand holding the glass.</param>
        /// <param name="body">The held bottle.</param>
        /// <param name="cap">The bottle's threaded cap.</param>
        /// <returns>Time through the cap pinch dwell.</returns>
        private static IEnumerator OpenCapInOtherHand(
            HandItemController owner,
            Rigidbody body,
            ScrewCapContact cap
        )
        {
            HandItemController free = new();
            owner.PairWith(free);
            Vector3 center = cap.transform.position;
            Vector3 pull = cap.transform.up;
            float radius = cap.GetComponent<CapsuleCollider>().radius;
            float span = Mathf.Min(radius + .005f, .019f);
            Vector3 side = cap.transform.right * span;
            free.Poll(
                true,
                HandGesture.OpenHand,
                new Pose(center, cap.transform.rotation),
                center,
                body
            );
            Sample(center);
            Assert.That(free.TargetsHeldCap(Pads(center)), Is.True);
            yield return new WaitForSecondsRealtime(
                GameConfiguration.Float(SettingId.Ui_Hands_PressHold) + .03f
            );
            Sample(center);
            Assert.That(Read<HandContact>(free, "_contact"), Is.SameAs(cap));
            Assert.That(free.Held, Is.Null);
            Assert.That(owner.Held, Is.SameAs(body));
            for (int step = 0; step <= 10; step++)
            {
                Sample(center + (pull * (.006f * step)));
            }

            Assert.That(cap.IsOpen, Is.True);
            free.Cancel();
            Rigidbody loose = Read<Rigidbody>(cap, "_loose");
            Assert.That(loose && loose.useGravity, Is.True);
            Assert.That(owner.Held, Is.SameAs(body));

            Vector3[] Pads(Vector3 at) =>
                new[]
                {
                    at - side,
                    at + side,
                    Vector3.positiveInfinity,
                    Vector3.positiveInfinity,
                    Vector3.positiveInfinity,
                };

            void Sample(Vector3 at)
            {
                free.Poll(
                    true,
                    HandGesture.Unknown,
                    new Pose(at, cap.transform.rotation),
                    at,
                    body,
                    Pads(at)
                );
                owner.UpdateSupport();
            }
        }

        /// <summary>
        /// Rejects an empty vial that lost liquid off target.
        /// </summary>
        /// <param name="lab">The installed alchemy table.</param>
        /// <param name="bowl">The cauldron opening.</param>
        /// <param name="vials">The five ingredient bottles.</param>
        private static void CheckShortDose(
            AlchemyLab lab,
            Transform bowl,
            PuzzlePiece[] vials
        )
        {
            AlchemyRecipe recipe = lab.Recipe;
            PuzzlePiece vial = vials[recipe.Ingredients[0]];
            PourInto(vial, bowl, true);
            Vector3 overBowl = vial.transform.position;
            vial.transform.position += Vector3.right * 2f;
            PourVolume(lab, vial, .14f);
            vial.transform.position = overBowl;
            PourVolume(lab, vial, .86f, inspect: true);
            CheckRejected(lab, recipe);
        }

        /// <summary>
        /// Pours each exact dose and leaves the last vial tilted.
        /// </summary>
        /// <param name="lab">The installed alchemy table.</param>
        /// <param name="bowl">The cauldron opening.</param>
        /// <param name="vials">The five ingredient bottles.</param>
        /// <param name="recipe">The recipe for this run.</param>
        /// <returns>The last vial, still over the cauldron.</returns>
        private static PuzzlePiece MixRecipe(
            AlchemyLab lab,
            Transform bowl,
            PuzzlePiece[] vials,
            AlchemyRecipe recipe
        )
        {
            PuzzlePiece last = null;
            for (int i = 0; i < recipe.Ingredients.Length; ++i)
            {
                PuzzlePiece vial = vials[recipe.Ingredients[i]];
                PourInto(vial, bowl, i == 0);

                PourVolume(lab, vial, .96f, inspect: true);
                Assert.That(vial.GetComponent<VialLiquid>().HasLiquid, Is.True);
                Assert.That(Read<bool>(lab, "_doseAccepted"), Is.False);
                Assert.That(lab.Key.gameObject.activeSelf, Is.False);

                PourVolume(lab, vial, .04f, inspect: true);
                Assert.That(lab.Recipe, Is.SameAs(recipe), $"Recipe step {i}");
                Assert.That(Read<bool>(lab, "_doseAccepted"), Is.True);
                Assert.That(
                    Read<float>(lab, "_dose"),
                    Is.EqualTo(1f).Within(.0001f),
                    $"Recipe step {i}"
                );

                last = vial;
                if (i < recipe.Ingredients.Length - 1)
                {
                    vial.LocateAtHome();
                }
            }

            return last;
        }

        /// <summary>Tips a vial and checks the stream from its neck.</summary>
        /// <param name="vial">An installed ingredient bottle.</param>
        /// <param name="bowl">The cauldron opening.</param>
        /// <param name="lift">Whether to assist the cork by lifting.</param>
        private static void PourInto(
            PuzzlePiece vial,
            Transform bowl,
            bool lift
        )
        {
            // Open the bottle on its rest before tipping it over the pot.
            vial.LocateAtHome();
            Unscrew(vial, lift);
            vial.Body.isKinematic = true;
            Vector3 pour = bowl.position + (Vector3.up * .13f);
            vial.transform.SetPositionAndRotation(
                pour,
                Quaternion.Euler(180f, 0f, 0f)
            );
            VialLiquid liquid = vial.GetComponent<VialLiquid>();
            Assert.That(liquid, Is.Not.Null);
            Vector3 lip = bowl.position + (Vector3.up * .055f);
            vial.transform.position += lip - liquid.Mouth;
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Runs the normal liquid simulation for a known volume.
        /// </summary>
        /// <param name="lab">The receiver and its recipe state.</param>
        /// <param name="vial">An open bottle in the pouring pose.</param>
        /// <param name="volume">The part of a full vial to drain.</param>
        /// <param name="inspect">Check the stream path before using it.</param>
        private static void PourVolume(
            AlchemyLab lab,
            PuzzlePiece vial,
            float volume,
            bool inspect = false
        )
        {
            Physics.SyncTransforms();
            VialLiquid liquid = vial.GetComponent<VialLiquid>();
            float seconds = GameConfiguration.Float(SettingId.Escape_PourTime);
            typeof(VialLiquid)
                .GetMethod(
                    "SimulateFlow",
                    BindingFlags.Instance | BindingFlags.NonPublic
                )
                .Invoke(liquid, new object[] { seconds * volume });
            LineRenderer stream = Read<LineRenderer>(liquid, "_stream");
            Assert.That(stream.enabled, Is.True);
            if (inspect)
            {
                Transform rim = Read<Transform>(lab, "_cauldron");
                string path = string.Join(
                    ", ",
                    Enumerable
                        .Range(0, stream.positionCount)
                        .Select(index =>
                            rim.InverseTransformPoint(stream.GetPosition(index))
                                .ToString("F4")
                        )
                );
                Assert.That(
                    Read<float>(liquid, "_received"),
                    Is.EqualTo(volume).Within(.0001f),
                    path
                );
            }

            lab.Tick(null, 0f);
        }

        /// <summary>
        /// Verifies that a mistake clears and replaces the recipe.
        /// </summary>
        /// <param name="lab">The installed alchemy table.</param>
        /// <param name="previous">The recipe that was attempted.</param>
        private static void CheckRejected(
            AlchemyLab lab,
            AlchemyRecipe previous
        )
        {
            Assert.That(Read<float>(lab, "_dose"), Is.Zero);
            Assert.That(Read<int>(lab, "_ingredient"), Is.Zero);
            Assert.That(lab.Key.gameObject.activeSelf, Is.False);
            Assert.That(lab.Solved, Is.False);
            Assert.That(Read<Renderer>(lab, "_mix").enabled, Is.False);
            Assert.That(
                lab.Recipe.Ingredients.SequenceEqual(previous.Ingredients),
                Is.False
            );
            Assert.That(
                Read<ParticleSystem>(lab, "_smoke").particleCount,
                Is.Positive
            );
        }

        /// <summary>
        /// Exercises the limit without colliding with anything.
        /// </summary>
        /// <param name="vial">An ingredient at its authored rest pose.</param>
        /// <returns>Time through its simulated return.</returns>
        private static IEnumerator ThrowPastRange(PuzzlePiece vial)
        {
            Rigidbody body = vial.Body;
            Vector3 home = body.position;
            ItemImpactEmitter glass = vial.GetComponent<ItemImpactEmitter>();
            MovePastRange(body, glass);
            yield return AwaitItemReturn(body, glass, home);
            Assert.That(vial.GetComponent<VialLiquid>().HasLiquid, Is.True);
        }

        /// <summary>
        /// Moves a released prop past its configured travel range.
        /// </summary>
        /// <param name="body">The physical tabletop item.</param>
        /// <param name="item">The observer of release and recovery.</param>
        private static void MovePastRange(
            Rigidbody body,
            ItemImpactEmitter item
        )
        {
            body.isKinematic = false;
            body.position += Vector3.up * 3f;
            item.MarkRelease(Vector3.up);
            body.position += Vector3.up * 2.4f;
            body.WakeUp();
        }

        /// <summary>Checks that an item disappears before respawning.</summary>
        /// <param name="body">The existing physical prop.</param>
        /// <param name="glass">The component watching its travel.</param>
        /// <param name="home">The authored rest position to check.</param>
        /// <returns>Time for contact, fragments and return.</returns>
        private static IEnumerator AwaitItemReturn(
            Rigidbody body,
            ItemImpactEmitter glass,
            Vector3 home
        )
        {
            for (int step = 0; step < 20 && !glass.IsBroken; ++step)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(glass.IsBroken, Is.True);
            Assert.That(
                body.GetComponentsInChildren<Collider>()
                    .All(surface => !surface.enabled),
                Is.True
            );
            for (int step = 0; step < 70 && glass.IsBroken; ++step)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(glass.IsBroken, Is.False);
            Assert.That(body.isKinematic, Is.True);
            Assert.That(
                Vector3.Distance(body.position, home),
                Is.LessThan(.002f)
            );
        }

        /// <summary>Tests finger contact on the built glass.</summary>
        /// <param name="vial">An installed ingredient bottle.</param>
        private static void CheckObjectGrip(PuzzlePiece vial)
        {
            ObjectGrip grip = vial.GetComponent<ObjectGrip>();
            Assert.That(grip, Is.Not.Null);
            CapsuleCollider glass = vial.GetComponent<CapsuleCollider>();
            Physics.SyncTransforms();
            Vector3 center = glass.bounds.center;
            Vector3 axis = vial.transform.right * (glass.radius * .95f);
            Vector3 upper = vial.transform.up * (glass.radius * .40f);
            Vector3 far = center + Vector3.up;
            Vector3[] contacts =
            {
                center + axis,
                center - axis,
                far,
                far,
                far,
            };
            const float Radius = .014f;
            Assert.That(grip.CanHold(contacts, Radius), Is.True);
            contacts[2] = center - axis + upper;
            Assert.That(grip.CanHold(contacts, Radius), Is.True);
            contacts[1] = center + axis - upper;
            contacts[2] = center + axis + upper;
            Assert.That(grip.CanHold(contacts, Radius), Is.False);
        }

        /// <summary>Checks that an incomplete pull seats the lid.</summary>
        /// <param name="vial">A supported bottle with a closed cap.</param>
        private static void ReleasePartialCap(PuzzlePiece vial)
        {
            ScrewCapContact cap =
                vial.GetComponentInChildren<ScrewCapContact>();
            Transform lid = Read<Transform>(cap, "_cap");
            Transform neck = Read<Transform>(cap, "_neck");
            Vector3 home = lid.localPosition;
            Vector3 point = lid.position;
            object hand = new();
            Assert.That(cap.Begin(hand, point), Is.True);
            cap.Track(point, neck.rotation);
            cap.Track(point + (neck.up * .016f), neck.rotation);
            Assert.That(cap.IsOpen, Is.False);
            Assert.That((lid.localPosition - home).sqrMagnitude, Is.Positive);
            Vector3 onThread = lid.localPosition;
            cap.Release(hand);
            Assert.That(lid.parent, Is.SameAs(neck));
            Assert.That(lid.localPosition, Is.EqualTo(onThread));
            Assert.That(cap.Begin(hand, lid.position), Is.True);
            cap.Release(hand);
        }

        /// <summary>Turns the original Cork mesh and releases it.</summary>
        /// <param name="vial">The supported bottle being opened.</param>
        /// <param name="lift">Whether to assist the thread by lifting.</param>
        private static void Unscrew(PuzzlePiece vial, bool lift)
        {
            ScrewCapContact cap =
                vial.GetComponentInChildren<ScrewCapContact>();
            Assert.That(cap, Is.Not.Null);
            Assert.That(cap.IsOpen, Is.False);
            object hand = new();
            Vector3 point = cap.transform.position;
            Assert.That(cap.Begin(hand, point + Vector3.right), Is.False);
            Assert.That(cap.Begin(hand, point), Is.True);
            Transform neck = Read<Transform>(cap, "_neck");
            if (lift)
            {
                for (int step = 0; step <= 10; step++)
                {
                    cap.Track(
                        point + (neck.up * (.005f * step)),
                        neck.rotation
                    );
                }
            }
            else
            {
                for (int step = 0; step <= 10; step++)
                {
                    Quaternion rotation =
                        Quaternion.AngleAxis(-20f * step, neck.up)
                        * neck.rotation;
                    cap.Track(Read<Transform>(cap, "_cap").position, rotation);
                }
            }

            Assert.That(cap.IsOpen, Is.True);
            Transform lid = Read<Transform>(cap, "_cap");
            Assert.That(lid.parent, Is.Null);
            cap.Release(hand);
            Rigidbody loose = Read<Rigidbody>(cap, "_loose");
            Assert.That(
                loose.gameObject.activeSelf && loose.useGravity,
                Is.True
            );
            Assert.That(loose.isKinematic, Is.False);
            Assert.That(lid.parent, Is.SameAs(loose.transform));
        }

        /// <summary>
        /// Exercises the board's two-hand gate, pause and goal.
        /// </summary>
        /// <param name="maze">The installed maze.</param>
        /// <returns>Frames on the fixed physics clock.</returns>
        private static IEnumerator Tilt(TiltMaze maze)
        {
            PuzzleControl left = Read<PuzzleControl>(maze, "_left");
            PuzzleControl right = Read<PuzzleControl>(maze, "_right");
            Rigidbody ball = Read<Rigidbody>(maze, "_ball");
            Rigidbody tray = Read<Rigidbody>(maze, "_tray");
            HandItemController leftHand = new();
            HandItemController rightHand = new();
            SphereCollider leftShape = left.GetComponent<SphereCollider>();
            SphereCollider rightShape = right.GetComponent<SphereCollider>();
            yield return GripFromPads(leftHand, leftShape, leftShape.radius);
            Assert.That(left.Held, Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(ball.isKinematic, Is.True);
            yield return GripFromPads(rightHand, rightShape, rightShape.radius);
            Assert.That(right.Held, Is.True);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(ball.isKinematic, Is.False);
            Vector3 initial = tray.position;
            Vector3 lift = Vector3.up * .05f;
            Vector3 leftGrip = left.Grip;
            Vector3 rightGrip = right.Grip;
            left.Track(leftGrip + lift, Quaternion.identity);
            right.Track(rightGrip + lift, Quaternion.identity);
            for (int step = 0; step < 8; ++step)
            {
                yield return new WaitForFixedUpdate();
            }

            yield return null;
            Assert.That(tray.position.y, Is.GreaterThan(initial.y));
            right.Track(rightGrip + (lift * 2f), Quaternion.identity);

            // Sample the physics pose after the kinematic move.
            for (int step = 0; step < 3; step++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                Vector3.Angle(tray.rotation * Vector3.up, Vector3.up),
                Is.GreaterThan(1f)
            );
            rightHand.Cancel();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(ball.isKinematic, Is.True);
            Assert.That(
                right.Begin(rightHand, right.transform.position),
                Is.True
            );
            yield return new WaitForFixedUpdate();
            yield return null;
            BallMazeLayout layout = Read<BallMazeLayout>(maze, "_layout");
            float ballHeight = GameConfiguration.Float(
                SettingId.Escape_MazeBallHeight
            );
            ball.position = tray.transform.TransformPoint(
                TiltMaze.Cell(layout.Exit) + (Vector3.up * ballHeight)
            );
            ball.linearVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(maze.Solved, Is.True);
        }

        /// <summary>
        /// Reads the exact parts configured by the scene installer.
        /// </summary>
        /// <typeparam name="T">The fixture field type.</typeparam>
        /// <param name="target">The mechanism under test.</param>
        /// <param name="name">The name of its serialized field.</param>
        /// <returns>The installed instance.</returns>
        private static T Read<T>(object target, string name)
        {
            FieldInfo field = target
                .GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            return (T)field.GetValue(target);
        }
    }
}
#endif
