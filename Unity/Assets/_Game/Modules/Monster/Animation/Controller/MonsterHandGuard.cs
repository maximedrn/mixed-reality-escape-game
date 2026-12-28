namespace Project.Monster
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Monster.MonsterLimbSolver;
    using Shape = Project.Monster.Constants.MonsterGuardConstants;

    /// <summary>Protects one palm and its five claws after prop IK.</summary>
    internal sealed class MonsterHandGuard
    {
        private readonly Transform _arm;
        private readonly Transform _opposite;
        private readonly Transform _knee;
        private readonly Transform _ankle;
        private readonly Transform _elbow;
        private readonly Transform _wrist;
        private readonly Transform _middle;
        private readonly List<(Transform Second, Transform Third)> _digits =
            new();

        private readonly List<(Transform A, Transform B, float Radius)> _bones =
            new();

        private readonly List<(Vector3 Center, float Radius)> _probes = new();
        private readonly List<MonsterBodyCapsule> _body = new();
        private float _angle;
        private Quaternion _swing = Quaternion.identity;
        private bool _settling;
        private float _floor;
        private MonsterTableEdge _edge;
        private float _shoulderGap;
        private Vector3 _forearm;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterHandGuard"/>
        /// class. All transform lookups occur once per rig.
        /// </summary>
        /// <param name="bones">The animator's skeleton.</param>
        /// <param name="side">The hand being protected.</param>
        /// <param name="other">The opposite side.</param>
        internal MonsterHandGuard(Transform[] bones, string side, string other)
        {
            this._arm = Find(bones, side + MonsterContactConstants.Arm);
            this._opposite = Find(bones, other + MonsterContactConstants.Arm);
            this._knee = Find(bones, side + MonsterContactConstants.Shin);
            this._ankle = Find(bones, side + MonsterContactConstants.Ankle);
            this._elbow = Find(bones, side + MonsterContactConstants.ForeArm);
            this._wrist = Find(bones, side + MonsterContactConstants.Hand);
            this._middle = Find(bones, side + MonsterContactConstants.Middle);
            foreach (string digit in Shape.Digits)
            {
                string prefix = side + MonsterContactConstants.Hand + digit;
                Transform second = Find(bones, prefix + Shape.Second);
                Transform third = Find(bones, prefix + Shape.Third);
                if (second && third)
                {
                    this._digits.Add((second, third));
                }
            }

            this.Bind(bones, string.Empty, Shape.Torso);
            this.Bind(bones, side, Shape.Limbs);
            this.Bind(bones, other, Shape.Limbs);
            this.Bind(bones, other, Shape.Opposite);
        }

        /// <summary>Rotates the arm while retaining the finger pose.</summary>
        /// <param name="forward">Character facing inside the room.</param>
        /// <param name="scale">Model to world scale.</param>
        /// <param name="padding">Clearance in model metres.</param>
        /// <param name="release">Maximum angular decay on this frame.</param>
        /// <param name="frame">Optional door blocking a sideways swing.</param>
        /// <param name="floor">Floor height measured under the feet.</param>
        /// <param name="edge">Optional limit on the free arm.</param>
        internal void Protect(
            Vector3 forward,
            float scale,
            float padding,
            float release,
            Transform frame,
            float floor,
            MonsterTableEdge edge = default
        )
        {
            if (
                !this._arm
                || !this._opposite
                || !this._elbow
                || !this._wrist
                || !this._middle
                || scale <= Mathf.Epsilon
            )
            {
                return;
            }

            Vector3 pivot = this._arm.position;
            this._floor = ((floor - pivot.y) / scale) + padding;
            this._edge = edge;
            if (edge.Active)
            {
                // Work in the same shoulder space as the body capsules.
                this._shoulderGap = (edge.Distance(pivot) / scale) - padding;
            }

            Vector3 side = (pivot - this._opposite.position).normalized;
            Vector3 front = Vector3.Cross(side, Vector3.up);
            if (Vector3.Dot(front, forward) < 0f)
            {
                front = -front;
            }

            this._body.Clear();
            foreach (
                (Transform A, Transform B, float Radius) bone in this._bones
            )
            {
                this._body.Add(
                    new MonsterBodyCapsule(
                        (bone.A.position - pivot) / scale,
                        (bone.B.position - pivot) / scale,
                        bone.Radius + padding
                    )
                );
            }

            this.FollowKnee(pivot, side);
            this.Sample(pivot, scale);
            this.Lift(pivot, scale);
            Vector3 direction = side + (front * Shape.ForwardBias);
            Vector3 palm = this._probes[1].Center;
            Vector3 axis = Vector3.Cross(palm, direction);
            if (this.TryRelax(frame, axis, side, front, release))
            {
                return;
            }

            float start = Mathf.Max(0f, this._angle - release);

            // Swing forward around the lintel axis. The hand then keeps
            // the lateral clearance that the arm solver just established.
            if (frame)
            {
                Vector3 hinge = frame.right;
                if (
                    Vector3.Dot(
                        Vector3.Cross(hinge, this._probes[1].Center),
                        forward
                    ) < 0f
                )
                {
                    hinge = -hinge;
                }

                if (this.TrySwing(hinge, start))
                {
                    return;
                }
            }

            if (
                this.TrySwing(axis, start)
                || this.TrySwing(Vector3.Cross(palm, side), 0f)
            )
            {
                return;
            }

            // A folded elbow may leave every shoulder arc inside the chest.
            // Open it outboard without translating joints or stretching.
            this._arm.rotation =
                Quaternion.FromToRotation(
                    this._elbow.position - pivot,
                    side + Vector3.down
                ) * this._arm.rotation;
            this._elbow.rotation =
                Quaternion.FromToRotation(
                    this._wrist.position - this._elbow.position,
                    side
                ) * this._elbow.rotation;
            this._angle = 0f;
            this._swing = Quaternion.identity;
            this.Sample(pivot, scale);
            this.TrySwing(Vector3.Cross(this._probes[1].Center, side), 0f);
        }

        /// <summary>Move the resting arm with the spreading knee.</summary>
        /// <param name="pivot">Shoulder position.</param>
        /// <param name="side">Outward direction.</param>
        private void FollowKnee(Vector3 pivot, Vector3 side)
        {
            // The dangling arm must start moving out with the knee.
            // Waiting for a penetration makes the elbow jerk on ascent.
            if (this._edge.Active && this._knee && this._ankle)
            {
                float spread = Vector3.Dot(
                    this._knee.position - this._ankle.position,
                    side
                );
                Vector3 arm = this._wrist.position - pivot;
                if (spread > 0f)
                {
                    this._arm.rotation =
                        Quaternion.FromToRotation(arm, arm + (side * spread))
                        * this._arm.rotation;
                }
            }
        }

        /// <summary>
        /// Release the table correction without crossing a leg.
        /// </summary>
        /// <param name="frame">Active doorway.</param>
        /// <param name="axis">Default shoulder correction axis.</param>
        /// <param name="side">Outward direction.</param>
        /// <param name="front">Avatar forward.</param>
        /// <param name="release">Maximum rotation on this frame.</param>
        /// <returns>Whether a safe recovery pose was found.</returns>
        private bool TryRelax(
            Transform frame,
            Vector3 axis,
            Vector3 side,
            Vector3 front,
            float release
        )
        {
            if (this._edge.Active)
            {
                this._settling = true;
            }
            else if (this._settling && !frame)
            {
                if (this.ReturnToIdle(axis, side, front, release))
                {
                    return true;
                }

                this._settling = false;
            }

            if ((this._edge.Active || this._angle > 0f) && !frame)
            {
                // An angle alone is ambiguous when the table releases:
                // the preferred rotation axis changes sides at that point.
                // Unwind the actual correction while testing each pose.
                Quaternion relax = Quaternion.RotateTowards(
                    this._swing,
                    Quaternion.identity,
                    release
                );
                if (this.IsClear(relax))
                {
                    this._arm.rotation = relax * this._arm.rotation;
                    this._swing = relax;
                    this._angle = Mathf.Max(0f, this._angle - release);
                    return true;
                }

                if (this._edge.Active && this.Slide(relax, side, front))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Ease toward the same collision-free arm pose as standing.
        /// The uncorrected idle fingers can already intersect the thigh.
        /// </summary>
        /// <param name="axis">Default idle correction axis.</param>
        /// <param name="side">Outward direction.</param>
        /// <param name="front">Avatar forward.</param>
        /// <param name="release">Maximum rotation on this frame.</param>
        /// <returns>Whether a safe return pose was found.</returns>
        private bool ReturnToIdle(
            Vector3 axis,
            Vector3 side,
            Vector3 front,
            float release
        )
        {
            for (float a = 0f; a <= Shape.MaxSwing; a += Shape.Step)
            {
                Quaternion target = Quaternion.AngleAxis(a, axis);
                if (!this.IsClear(target))
                {
                    continue;
                }

                Quaternion pose = Quaternion.RotateTowards(
                    this._swing,
                    target,
                    release
                );
                if (!this.IsClear(pose))
                {
                    return this.Slide(pose, side, front);
                }

                this._arm.rotation = pose * this._arm.rotation;
                this._swing = pose;
                this._angle = Quaternion.Angle(Quaternion.identity, pose);
                this._settling = pose != target;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Continue from the last shoulder pose when the free hand is
        /// between the table and a moving knee. Compare small corrections
        /// on several arcs before considering a large shoulder swing.
        /// </summary>
        /// <param name="prior">Previous swing after partial release.</param>
        /// <param name="side">Outward shoulder direction.</param>
        /// <param name="front">Facing direction.</param>
        /// <returns>Whether a nearby pose clears every contact.</returns>
        private bool Slide(Quaternion prior, Vector3 side, Vector3 front)
        {
            Vector3 palm = prior * this._probes[1].Center;
            Vector3 outward = Vector3.Cross(palm, side);
            Vector3 normal = this._edge.Active ? this._edge.Normal : -front;
            Vector3 away = Vector3.Cross(palm, normal);
            Vector3 around = Vector3.Cross(palm, side + front);
            Vector3 behind = Vector3.Cross(palm, side + normal);
            for (
                float step = Shape.Step;
                step <= Shape.MaxSwing;
                step += Shape.Step
            )
            {
                if (
                    this.Offset(prior, outward, step)
                    || this.Offset(prior, behind, step)
                    || this.Offset(prior, away, step)
                    || this.Offset(prior, around, step)
                )
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Accept only a safe shoulder rotation.</summary>
        /// <param name="prior">Last relaxed pose.</param>
        /// <param name="axis">Correction axis in world space.</param>
        /// <param name="step">Angular change in degrees.</param>
        /// <returns>Whether the correction was applied.</returns>
        private bool Offset(Quaternion prior, Vector3 axis, float step)
        {
            Quaternion swing = Quaternion.AngleAxis(step, axis) * prior;
            float angle = Quaternion.Angle(Quaternion.identity, swing);
            if (angle > Shape.MaxSwing || !this.IsClear(swing))
            {
                return false;
            }

            this._arm.rotation = swing * this._arm.rotation;
            this._angle = angle;
            this._swing = swing;
            return true;
        }

        /// <summary>Lift the lowest claw by bending the elbow.</summary>
        /// <param name="pivot">Shoulder in world space.</param>
        /// <param name="scale">Unit conversion from model to world.</param>
        private void Lift(Vector3 pivot, float scale)
        {
            float rise = 0f;
            foreach ((Vector3 Center, float Radius) probe in this._probes)
            {
                rise = Mathf.Max(
                    rise,
                    this._floor + probe.Radius - probe.Center.y
                );
            }

            if (rise <= 0f)
            {
                return;
            }

            float epsilon = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_Epsilon
            );
            Vector3 goal =
                this._wrist.position
                + (Vector3.up * ((rise * scale) + epsilon));
            if (
                TrySolve(
                    pivot,
                    this._elbow.position,
                    this._wrist.position,
                    goal,
                    epsilon,
                    out Vector3 elbow,
                    out Vector3 wrist
                )
            )
            {
                Apply(
                    this._arm,
                    this._elbow,
                    this._wrist,
                    elbow,
                    wrist,
                    this._wrist.rotation
                );
                this.Sample(pivot, scale);
            }
        }

        /// <summary>Caches each available body segment.</summary>
        /// <param name="bones">The avatar hierarchy.</param>
        /// <param name="prefix">The optional side prefix.</param>
        /// <param name="segments">Pairs of joint names and radii.</param>
        private void Bind(
            Transform[] bones,
            string prefix,
            (string A, string B, float Radius)[] segments
        )
        {
            foreach ((string A, string B, float Radius) segment in segments)
            {
                Transform a = Find(bones, prefix + segment.A);
                Transform b = Find(bones, prefix + segment.B);
                if (a && b)
                {
                    this._bones.Add((a, b, segment.Radius));
                }
            }
        }

        /// <summary>Samples all probes relative to the upper arm.</summary>
        /// <param name="pivot">Shoulder pivot in world space.</param>
        /// <param name="scale">Model to world scale.</param>
        private void Sample(Vector3 pivot, float scale)
        {
            this._probes.Clear();
            this._forearm = (this._elbow.position - pivot) / scale;
            Vector3 wrist = (this._wrist.position - pivot) / scale;
            Vector3 middle = (this._middle.position - pivot) / scale;
            this._probes.Add((wrist, Shape.Wrist));
            this._probes.Add(
                ((wrist + middle) * UnitConstants.Half, Shape.Palm)
            );
            this._probes.Add((middle, Shape.Knuckle));
            foreach ((Transform Second, Transform Third) digit in this._digits)
            {
                Vector3 second = (digit.Second.position - pivot) / scale;
                Vector3 third = (digit.Third.position - pivot) / scale;
                Vector3 tip =
                    third + ((third - second).normalized * Shape.Claw);
                this._probes.Add((second, Shape.Finger));
                this._probes.Add((third, Shape.Finger));
                this._probes.Add(
                    ((third + tip) * UnitConstants.Half, Shape.Tip)
                );
                this._probes.Add((tip, Shape.Tip));
            }
        }

        /// <summary>Finds the first safe deflection along an arc.</summary>
        /// <param name="axis">Axis of the shoulder correction.</param>
        /// <param name="start">Remaining angle from the previous pose.</param>
        /// <returns>Whether every probe cleared the body.</returns>
        private bool TrySwing(Vector3 axis, float start)
        {
            float angle = start;
            while (angle <= Shape.MaxSwing)
            {
                Quaternion swing = Quaternion.AngleAxis(angle, axis);
                if (this.IsClear(swing))
                {
                    this._arm.rotation = swing * this._arm.rotation;
                    this._angle = angle;
                    this._swing = swing;
                    return true;
                }

                // Recheck the previous angle before increasing it. Otherwise
                // a still hand can oscillate by one step at high frame rates.
                float next = angle + Shape.Step;
                angle =
                    this._angle > angle && this._angle < next
                        ? this._angle
                        : next;
            }

            return false;
        }

        /// <summary>Tests probes before moving the arm.</summary>
        /// <param name="swing">The candidate shoulder rotation.</param>
        /// <returns>Whether the hand is clear of every segment.</returns>
        private bool IsClear(Quaternion swing)
        {
            if (
                this._edge.Active
                && this.Crosses(swing * this._forearm, Shape.Knuckle)
            )
            {
                return false;
            }

            foreach ((Vector3 Center, float Radius) probe in this._probes)
            {
                Vector3 center = swing * probe.Center;
                if (center.y - probe.Radius < this._floor)
                {
                    return false;
                }

                if (this._edge.Active && this.Crosses(center, probe.Radius))
                {
                    return false;
                }

                foreach (MonsterBodyCapsule capsule in this._body)
                {
                    if (capsule.Overlaps(center, probe.Radius))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Check the elbow, wrist and claws at the edge.</summary>
        /// <param name="center">Candidate in shoulder-relative space.</param>
        /// <param name="radius">Skin radius in model units.</param>
        /// <returns>Whether the volume crosses the table boundary.</returns>
        private bool Crosses(Vector3 center, float radius) =>
            this._shoulderGap + Vector3.Dot(this._edge.Normal, center) < radius;
    }
}
