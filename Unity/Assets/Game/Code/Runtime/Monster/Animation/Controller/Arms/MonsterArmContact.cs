namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Monster.MonsterLimbSolver;

    /// <summary>Adapts an arm to a measured surface contact.</summary>
    internal sealed class MonsterArmContact
    {
        private readonly Transform _clavicle;
        private readonly MonsterFingerContact[] _digits;
        private readonly Transform _upper;
        private readonly Transform _elbow;
        private readonly Transform _wrist;
        private readonly Transform _index;
        private readonly Transform _middle;
        private readonly Transform _pinky;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterArmContact"/>
        /// class by binding the hand to the imported rig.
        /// </summary>
        /// <param name="bones">The avatar's cached transform hierarchy.</param>
        /// <param name="side">The skeleton's side prefix.</param>
        internal MonsterArmContact(Transform[] bones, string side)
        {
            string prefix = side;
            this._clavicle = Find(
                bones,
                side + MonsterContactConstants.Shoulder
            );
            string[] digits = MonsterGuardConstants.Digits;
            this._digits = new MonsterFingerContact[digits.Length];
            for (int i = 0; i < digits.Length; i++)
            {
                this._digits[i] = new MonsterFingerContact(
                    bones,
                    side + MonsterContactConstants.Hand + digits[i],
                    i == 0
                );
            }

            this._upper = Find(bones, prefix + MonsterContactConstants.Arm);
            this._elbow = Find(bones, prefix + MonsterContactConstants.ForeArm);
            this._wrist = Find(bones, prefix + MonsterContactConstants.Hand);
            this._index = Find(bones, prefix + MonsterContactConstants.Index);
            this._middle = Find(bones, prefix + MonsterContactConstants.Middle);
            this._pinky = Find(bones, prefix + MonsterContactConstants.Pinky);
        }

        /// <summary>Gets a value indicating whether bound.</summary>
        internal bool IsBound =>
            this._upper
            && this._elbow
            && this._wrist
            && this._index
            && this._middle;

        /// <summary>Gets the animated shoulder position.</summary>
        internal Vector3 Shoulder => this._upper.position;

        /// <summary>Gets the current reach without stretching bones.</summary>
        internal float Length =>
            Vector3.Distance(this._upper.position, this._elbow.position)
            + Vector3.Distance(this._elbow.position, this._wrist.position);

        /// <summary>Gets the animated palm center.</summary>
        internal Vector3 Palm =>
            Vector3.Lerp(
                this._wrist.position,
                this._middle.position,
                UnitConstants.Half
            );

        /// <summary>Gets the skin depth beneath the palm in metres.</summary>
        internal float PalmDepth =>
            Vector3.Distance(this._wrist.position, this._middle.position)
            * GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_PalmDepthRatio
            );

        /// <summary>Checks whether a surface point is reachable.</summary>
        /// <param name="point">The palm target in world space.</param>
        /// <param name="normal">The surface normal.</param>
        /// <param name="flat">Whether the palm rests on a plane.</param>
        /// <returns>Whether the target is reachable.</returns>
        internal bool CanReach(Vector3 point, Vector3 normal, bool flat)
        {
            if (!this.IsBound)
            {
                return false;
            }

            this.GetWristTarget(point, normal, flat, out Vector3 target, out _);
            float reach = this.Length;
            if (this._clavicle)
            {
                // A small clavicle arc can bridge a reach which the elbow
                // alone cannot. Keep the final two-bone solve length-limited.
                float swing =
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_ClavicleLimit
                    ) * Mathf.Deg2Rad;
                reach +=
                    Vector3.Distance(
                        this._clavicle.position,
                        this._upper.position
                    ) * Mathf.Sin(swing);
            }

            return Vector3.Distance(this._upper.position, target)
                <= reach
                    + GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_ReachTolerance
                    );
        }

        /// <summary>Solves the palm contact with a pose blend.</summary>
        /// <param name="point">The target palm position.</param>
        /// <param name="normal">The surface normal.</param>
        /// <param name="weight">The animation contact blend weight.</param>
        /// <param name="axis">Tangent along the grip.</param>
        /// <param name="radius">Radius of the grasped edge.</param>
        /// <param name="strike">
        /// Whether the contact is a directed swing.
        /// </param>
        /// <param name="clip">Authored finger shape for the action.</param>
        internal void Apply(
            Vector3 point,
            Vector3 normal,
            float weight,
            Vector3 axis,
            float radius,
            bool strike,
            string clip
        )
        {
            Vector3 target;
            Quaternion orientation;
            if (strike)
            {
                // Aim the claws, not the wrist, at the player. Keep reach
                // bounded by the lengths of the animated arm segments.
                Vector3 ray = (point - this._upper.position).normalized;
                Vector3 palm = this._middle.position - this._wrist.position;
                Quaternion aim = Quaternion.FromToRotation(palm, ray);
                orientation = aim * this._wrist.rotation;
                target = point - (ray * palm.magnitude);
                normal = -ray;
            }
            else if (clip == MonsterContactConstants.ChestOpen)
            {
                // Supination comes from the full arm in this take.
                orientation = this._wrist.rotation;
                target = point - (this.Palm - this._wrist.position);
            }
            else
            {
                this.GetWristTarget(
                    point,
                    normal,
                    clip == null,
                    out target,
                    out orientation
                );
            }

            Vector3 goal = Vector3.Lerp(this._wrist.position, target, weight);
            if (this._clavicle)
            {
                Vector3 pivot = this._clavicle.position;
                Quaternion shift = Quaternion.FromToRotation(
                    this._wrist.position - pivot,
                    goal - pivot
                );
                float swing =
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_ClavicleLimit
                    ) * weight;
                this._clavicle.rotation =
                    Quaternion.RotateTowards(Quaternion.identity, shift, swing)
                    * this._clavicle.rotation;
            }

            Quaternion wristRotation = Quaternion.Slerp(
                this._wrist.rotation,
                orientation,
                weight
            );
            float tolerance = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_Epsilon
            );
            if (
                !MonsterLimbSolver.TrySolve(
                    this._upper.position,
                    this._elbow.position,
                    this._wrist.position,
                    goal,
                    tolerance,
                    out Vector3 elbow,
                    out Vector3 wrist
                )
            )
            {
                return;
            }

            MonsterLimbSolver.Apply(
                this._upper,
                this._elbow,
                this._wrist,
                elbow,
                wrist,
                wristRotation
            );

            if (clip == null)
            {
                // Preserve the five baked pads. Correct only a digit whose
                // underside would cross the actual plane after arm IK.
                Vector3 plane = point - (normal * this.PalmDepth);
                foreach (MonsterFingerContact digit in this._digits)
                {
                    digit.ClearPlane(plane, normal, weight);
                }

                return;
            }

            if (
                clip
                is MonsterAnimationConstants.Up
                    or MonsterAnimationConstants.Down
                    or MonsterContactConstants.ChestOpen
            )
            {
                return;
            }

            if (clip == MonsterAnimationConstants.Final)
            {
                // Wrap the digits about the vertical neck axis. The thumb
                // follows the opposite side of the cylindrical grip.
                strike = false;
                axis = Vector3.up;
                normal = Vector3.ProjectOnPlane(normal, axis).normalized;
                point += normal * radius;
            }

            foreach (MonsterFingerContact digit in this._digits)
            {
                digit.Fit(point, normal, axis, radius, strike, weight);
            }
        }

        /// <summary>Keeps the palm and claws inside a narrow passage.</summary>
        /// <param name="door">The measured opening.</param>
        /// <param name="limit">Usable half-width in metres.</param>
        /// <param name="scale">Model to world scale.</param>
        /// <param name="front">Body direction.</param>
        internal void Tuck(
            MonsterDoorway door,
            float limit,
            float scale,
            Vector3 front
        )
        {
            if (!this.IsBound)
            {
                return;
            }

            Vector3 right = door.transform.right;
            float radius = MonsterGuardConstants.Palm * scale;
            float x = door.Local(this._wrist.position).x;
            float bound = Mathf.Max(0f, limit - radius);
            float dx = Mathf.Clamp(x, -bound, bound) - x;
            float tolerance = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_Epsilon
            );
            if (Mathf.Abs(dx) > tolerance)
            {
                // Reach in front of the thighs instead of pulling the claws
                // directly through the legs when the opening narrows.
                Vector3 goal =
                    this._wrist.position
                    + (right * dx)
                    + (front * Mathf.Abs(dx));
                if (
                    MonsterLimbSolver.TrySolve(
                        this._upper.position,
                        this._elbow.position,
                        this._wrist.position,
                        goal,
                        tolerance,
                        out Vector3 elbow,
                        out Vector3 wrist
                    )
                )
                {
                    MonsterLimbSolver.Apply(
                        this._upper,
                        this._elbow,
                        this._wrist,
                        elbow,
                        wrist,
                        this._wrist.rotation
                    );
                }
            }

            this.TuckElbow(
                door,
                limit - (MonsterGuardConstants.Wrist * scale),
                tolerance
            );
            float edge = limit - (MonsterGuardConstants.Tip * scale);
            foreach (MonsterFingerContact digit in this._digits)
            {
                if (!digit.Bound)
                {
                    continue;
                }

                Vector3 tip = digit.Tip;
                float side = door.Local(tip).x;
                if (Mathf.Abs(side) > edge)
                {
                    Vector3 grip =
                        tip + (right * ((Mathf.Sign(side) * edge) - side));
                    digit.Fit(grip, right, front, 0f, false, 1f);
                }
            }
        }

        /// <summary>Checks each terminal claw, beyond the last pivot.</summary>
        /// <param name="door">Door and panel.</param>
        /// <param name="delta">Whole intended step.</param>
        /// <param name="radius">Skin and clearance.</param>
        /// <returns>Whether every claw clears the frame.</returns>
        internal bool Clears(MonsterDoorway door, Vector3 delta, float radius)
        {
            foreach (MonsterFingerContact digit in this._digits)
            {
                if (digit.Bound && !door.Clears(digit.Tip, delta, radius))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Swivels the elbow on the shoulder-to-wrist axis. Keep the
        /// wrist fixed and take the nearest point inside the frame.
        /// </summary>
        /// <param name="door">Frame supplying the lateral axis.</param>
        /// <param name="edge">Allowed elbow distance from the centre.</param>
        /// <param name="epsilon">Minimum projected length.</param>
        private void TuckElbow(MonsterDoorway door, float edge, float epsilon)
        {
            Vector3 elbow = this._elbow.position;
            if (edge <= 0f || Mathf.Abs(door.Local(elbow).x) <= edge)
            {
                return;
            }

            Vector3 shoulder = this._upper.position;
            Vector3 wrist = this._wrist.position;
            Vector3 axis = (wrist - shoulder).normalized;
            Vector3 offset = Vector3.ProjectOnPlane(elbow - shoulder, axis);
            Vector3 centre = elbow - offset;
            Vector3 side = Vector3.ProjectOnPlane(door.transform.right, axis);
            float width = side.magnitude;
            if (width <= epsilon)
            {
                return;
            }

            side /= width;
            float x = door.Local(centre).x;
            float lateral =
                (Mathf.Clamp(door.Local(elbow).x, -edge, edge) - x) / width;
            lateral = Mathf.Clamp(lateral, -offset.magnitude, offset.magnitude);
            Vector3 tangent = Vector3.Cross(axis, side);
            float depth = Mathf.Sqrt(
                Mathf.Max(0f, offset.sqrMagnitude - (lateral * lateral))
            );
            depth *= Mathf.Sign(Vector3.Dot(tangent, offset));
            MonsterLimbSolver.Apply(
                this._upper,
                this._elbow,
                this._wrist,
                centre + (side * lateral) + (tangent * depth),
                wrist,
                this._wrist.rotation
            );
        }

        /// <summary>Aligns the palm plane to the surface.</summary>
        /// <param name="point">The palm target.</param>
        /// <param name="normal">The surface normal.</param>
        /// <param name="flat">Whether to use the whole knuckle line.</param>
        /// <param name="target">Receives the desired wrist position.</param>
        /// <param name="orientation">Receives the wrist rotation.</param>
        private void GetWristTarget(
            Vector3 point,
            Vector3 normal,
            bool flat,
            out Vector3 target,
            out Quaternion orientation
        )
        {
            Vector3 palmOffset = this.Palm - this._wrist.position;
            Vector3 palmNormal = Vector3
                .Cross(
                    this._index.position
                        - (
                            flat && this._pinky
                                ? this._pinky.position
                                : this._wrist.position
                        ),
                    this._middle.position - this._wrist.position
                )
                .normalized;
            if (Vector3.Dot(palmNormal, normal) < 0f)
            {
                palmNormal = -palmNormal;
            }

            Quaternion adjustment =
                palmNormal.sqrMagnitude > 0f
                    ? Quaternion.FromToRotation(palmNormal, normal)
                    : Quaternion.identity;
            if (!flat)
            {
                // When reaching down, let the fingers lead the wrist.
                // Roll around the contact normal without losing palm contact.
                Vector3 ray = point - this._upper.position;
                Vector3 along = Vector3.ProjectOnPlane(ray, normal);
                float excess =
                    (ray - (adjustment * palmOffset)).magnitude - this.Length;
                if (excess > 0f && along.sqrMagnitude > Mathf.Epsilon)
                {
                    float turn = Vector3.SignedAngle(
                        adjustment * palmOffset,
                        along,
                        normal
                    );
                    float limit = GameConfiguration.Float(
                        SettingId.Monster_Animation_Reach_WristRoll
                    );
                    float blend = Mathf.InverseLerp(
                        0f,
                        palmOffset.magnitude,
                        excess
                    );
                    adjustment =
                        Quaternion.AngleAxis(
                            Mathf.Clamp(turn, -limit, limit) * blend,
                            normal
                        ) * adjustment;
                }
            }

            orientation = adjustment * this._wrist.rotation;
            target = point - (adjustment * palmOffset);
        }
    }
}
