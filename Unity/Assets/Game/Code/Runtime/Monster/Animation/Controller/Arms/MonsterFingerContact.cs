namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Monster.MonsterLimbSolver;

    /// <summary>
    /// Fits a three-joint digit to a surface or a moving grip.
    /// </summary>
    internal sealed class MonsterFingerContact
    {
        private readonly Transform _base;
        private readonly Transform _middle;
        private readonly Transform _end;
        private readonly bool _thumb;
        private readonly Vector3 _tip;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterFingerContact"/>
        /// class.
        /// </summary>
        /// <param name="bones">The unmodified rig.</param>
        /// <param name="stem">The joint prefix.</param>
        /// <param name="thumb">
        /// Whether this digit opposes the other four.
        /// </param>
        internal MonsterFingerContact(
            Transform[] bones,
            string stem,
            bool thumb
        )
        {
            this._base = Find(bones, stem + MonsterContactConstants.First);
            this._middle = Find(bones, stem + MonsterGuardConstants.Second);
            this._end = Find(bones, stem + MonsterGuardConstants.Third);
            this._thumb = thumb;
            if (this._end && this._middle)
            {
                // Extend the terminal segment in its own moving frame.
                Vector3 axis = (
                    this._end.position - this._middle.position
                ).normalized;
                this._tip =
                    this._end.InverseTransformDirection(axis)
                    * (MonsterGuardConstants.Claw * this._end.lossyScale.x);
            }
        }

        /// <summary>
        /// Gets a value indicating whether the three phalanges are present.
        /// </summary>
        internal bool Bound => this._base && this._middle && this._end;

        /// <summary>Gets the claw tip, including terminal rotation.</summary>
        internal Vector3 Tip =>
            this._end.position + (this._end.rotation * this._tip);

        /// <summary>Binds the fingers of one imported hand.</summary>
        /// <param name="bones">The avatar's imported hierarchy.</param>
        /// <param name="side">Prefix of the imported hand.</param>
        /// <returns>The finger chains, starting with the thumb.</returns>
        internal static MonsterFingerContact[] BindHand(
            Transform[] bones,
            string side
        )
        {
            string[] digits = MonsterGuardConstants.Digits;
            MonsterFingerContact[] fingers = new MonsterFingerContact[
                digits.Length
            ];
            for (int i = 0; i < digits.Length; i++)
            {
                fingers[i] = new MonsterFingerContact(
                    bones,
                    side + MonsterContactConstants.Hand + digits[i],
                    i == 0
                );
            }

            return fingers;
        }

        /// <summary>
        /// Lift a penetrating claw without flattening its arch.
        /// </summary>
        /// <param name="plane">Point on the tabletop.</param>
        /// <param name="normal">Outward surface normal.</param>
        /// <param name="weight">Current fraction of contact.</param>
        internal void ClearPlane(Vector3 plane, Vector3 normal, float weight)
        {
            if (!this.Bound)
            {
                return;
            }

            float depth = Mathf.Min(
                Vector3.Dot(this.Tip - plane, normal),
                Mathf.Min(
                    Vector3.Dot(this._middle.position - plane, normal),
                    Vector3.Dot(this._end.position - plane, normal)
                )
            );
            if (depth < 0f)
            {
                this.Solve(this.Tip - (normal * depth), weight);
            }
        }

        /// <summary>Solves from the distal joint back to the knuckle.</summary>
        /// <param name="point">Palm contact or strike target.</param>
        /// <param name="normal">
        /// Outward normal of the contacted surface.
        /// </param>
        /// <param name="axis">Tangent along the handle.</param>
        /// <param name="radius">Handle radius, or zero for a plane.</param>
        /// <param name="weight">Contact influence.</param>
        internal void Fit(
            Vector3 point,
            Vector3 normal,
            Vector3 axis,
            float radius,
            float weight
        )
        {
            if (!this._base || !this._middle || !this._end)
            {
                return;
            }

            Vector3 start = this.Tip;
            Vector3 target;
            if (radius > 0f)
            {
                // Project each knuckle separately so fingers never converge
                // on a single point. The thumb stays on the opposing side.
                Vector3 lane = Vector3.Project(
                    this._base.position - point,
                    axis
                );
                Vector3 across = Vector3.Cross(axis, normal).normalized;
                Vector3 along = start - this._base.position;
                if (Vector3.Dot(across, along) < 0f)
                {
                    across = -across;
                }

                target =
                    point
                    + lane
                    - (normal * radius)
                    + (across * (this._thumb ? -radius : radius));
            }
            else
            {
                target = start - Vector3.Project(start - point, normal);
            }

            this.Solve(target, weight);
        }

        /// <summary>Restores FK during the release phase.</summary>
        /// <param name="joint">Phalanx being blended.</param>
        /// <param name="animated">Authored local rotation.</param>
        /// <param name="weight">Contact influence.</param>
        private static void Blend(
            Transform joint,
            Quaternion animated,
            float weight
        )
        {
            joint.localRotation = Quaternion.Slerp(
                animated,
                joint.localRotation,
                weight
            );
        }

        /// <summary>
        /// Apply bounded rotations without scaling the digit.
        /// </summary>
        /// <param name="target">Requested fingertip position.</param>
        /// <param name="weight">Fraction of the solved pose to keep.</param>
        private void Solve(Vector3 target, float weight)
        {
            Quaternion a = this._base.localRotation;
            Quaternion b = this._middle.localRotation;
            Quaternion c = this._end.localRotation;
            float limit = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_FingerLimit
            );
            int passes = GameConfiguration.Integer(
                SettingId.Monster_Animation_Contact_FingerPasses
            );
            float epsilon = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_Epsilon
            );
            for (
                int i = 0;
                i < passes
                    && (target - this.Tip).sqrMagnitude > epsilon * epsilon;
                i++
            )
            {
                this.Aim(this._end, c, target, limit);
                this.Aim(this._middle, b, target, limit);
                this.Aim(this._base, a, target, limit);
            }

            Blend(this._base, a, weight);
            Blend(this._middle, b, weight);
            Blend(this._end, c, weight);
        }

        /// <summary>Turns a joint towards its independent tip target.</summary>
        /// <param name="joint">Current pivot.</param>
        /// <param name="animated">Original local rotation.</param>
        /// <param name="goal">Desired claw position.</param>
        /// <param name="limit">Maximum angular deviation.</param>
        private void Aim(
            Transform joint,
            Quaternion animated,
            Vector3 goal,
            float limit
        )
        {
            Vector3 origin = joint.position;
            Vector3 to = goal - origin;
            if (to.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            Quaternion delta = Quaternion.FromToRotation(this.Tip - origin, to);
            Quaternion local =
                Quaternion.Inverse(joint.parent.rotation)
                * delta
                * joint.rotation;
            joint.localRotation = Quaternion.RotateTowards(
                animated,
                local,
                limit
            );
        }
    }
}
