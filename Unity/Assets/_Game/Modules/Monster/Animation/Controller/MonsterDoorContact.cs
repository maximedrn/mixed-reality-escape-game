namespace Project.Monster
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Monster.MonsterLimbSolver;
    using Shape = Project.Monster.Constants.MonsterGuardConstants;

    /// <summary>
    /// Checks animated volumes before allowing navigation to advance.
    /// </summary>
    internal sealed class MonsterDoorContact
    {
        private readonly Animator _animator;
        private readonly MonsterDoorway[] _doors;
        private readonly List<(
            Transform Joint,
            float Radius,
            bool Shoe
        )> _probes = new();

        private readonly MonsterArmContact _left;
        private readonly MonsterArmContact _right;
        private readonly Transform _head;
        private readonly Transform _spine;
        private readonly Transform _neck;
        private readonly float _scale;
        private MonsterDoorway _door;
        private AnimatorCullingMode _culling;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterDoorContact"/>
        /// class.
        /// </summary>
        /// <param name="animator">The active rig.</param>
        /// <param name="doors">Room openings bound at calibration.</param>
        internal MonsterDoorContact(Animator animator, MonsterDoorway[] doors)
        {
            this._animator = animator;
            this._doors = doors;
            this._scale = Mathf.Abs(animator.transform.lossyScale.x);
            Transform[] bones = animator.GetComponentsInChildren<Transform>(
                true
            );
            this._left = new MonsterArmContact(
                bones,
                MonsterContactConstants.Left
            );
            this._right = new MonsterArmContact(
                bones,
                MonsterContactConstants.Right
            );
            this._head = Find(bones, MonsterContactConstants.Head);
            this._spine = Find(bones, Shape.Spine);
            this._neck = Find(bones, Shape.Neck);
            foreach ((string a, string b, float radius) in Shape.Torso)
            {
                this.Add(Find(bones, a), radius);
                this.Add(Find(bones, b), radius);
            }

            foreach (
                string side in new[]
                {
                    MonsterContactConstants.Left,
                    MonsterContactConstants.Right,
                }
            )
            {
                this.Add(
                    Find(bones, side + MonsterContactConstants.Arm),
                    Shape.Wrist
                );
                this.Add(
                    Find(bones, side + MonsterContactConstants.ForeArm),
                    Shape.Wrist
                );
                string hand = side + MonsterContactConstants.Hand;
                this.Add(Find(bones, hand), Shape.Palm);
                foreach (string digit in Shape.Digits)
                {
                    this.Add(
                        Find(bones, hand + digit + Shape.Third),
                        Shape.Tip
                    );
                }

                foreach ((string a, string b, float radius) in Shape.Limbs)
                {
                    this.Add(
                        Find(bones, side + a),
                        radius,
                        a == MonsterContactConstants.Ankle
                    );
                    bool shoe =
                        b == MonsterContactConstants.Toe
                        || b == MonsterContactConstants.Ankle;
                    this.Add(Find(bones, side + b), radius, shoe);
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether a doorway is active.
        /// </summary>
        internal bool Active => this._door;

        /// <summary>Gets the reference for an in-plane swing.</summary>
        internal Transform Frame => this._door ? this._door.transform : null;

        /// <summary>
        /// Gets the joint stopped by the last clearance test.
        /// </summary>
        internal Transform BlockedJoint { get; private set; }

        /// <summary>
        /// Releases the temporary offscreen pose requirement.
        /// </summary>
        internal void Release()
        {
            if (this._door != null && this._animator)
            {
                this._animator.cullingMode = this._culling;
            }

            this._door = null;
        }

        /// <summary>
        /// Reserves enough room to duck before reaching the plane.
        /// </summary>
        /// <param name="from">Current root.</param>
        /// <param name="next">Intended root.</param>
        /// <param name="clip">Current animation.</param>
        /// <returns>Whether the step clears the frame.</returns>
        internal bool Allows(Vector3 from, Vector3 next, string clip)
        {
            this.BlockedJoint = null;
            MonsterDoorway door = this.Nearby(from, next);
            if (!door)
            {
                this.Release();
                return true;
            }

            if (!door.Passable || !this._head || !this._neck || !this._spine)
            {
                return false;
            }

            if (door != this._door)
            {
                this.Release();
                this._door = door;
                this._culling = this._animator.cullingMode;
                this._animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                return false;
            }

            if (clip != MonsterContactConstants.Pass)
            {
                return false;
            }

            Vector3 delta = next - from;
            float margin = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_DoorMargin
            );
            float yaw = Mathf.Abs(
                Vector3.Dot(
                    this._animator.transform.forward,
                    door.transform.right
                )
            );
            foreach ((Transform joint, float radius, bool shoe) in this._probes)
            {
                float lateral = shoe
                    ? Mathf.Lerp(Shape.FootHalfWidth * this._scale, radius, yaw)
                        + margin
                    : 0f;
                if (
                    !door.Clears(
                        joint.position,
                        delta,
                        radius + margin,
                        lateral
                    )
                )
                {
                    this.BlockedJoint = joint;
                    return false;
                }
            }

            float tip = (Shape.Tip * this._scale) + margin;
            return this._left.Clears(door, delta, tip)
                && this._right.Clears(door, delta, tip);
        }

        /// <summary>
        /// Bends the spine only as far as the measured ceiling requires.
        /// </summary>
        /// <param name="root">Upright locomotion frame.</param>
        internal void Fit(Transform root)
        {
            if (!this._door || !this._door.Passable)
            {
                return;
            }

            float limit =
                this._door.Height
                - GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_DoorMargin
                );
            float extra = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_DoorBend
            );
            Vector3 axis = root.right;
            float angle = 0f;

            // Keep the pelvis and leg anchors untouched. If the upper body
            // still cannot fit, Allows rejects movement at the threshold.
            while (
                angle < extra
                && (
                    this.Above(this._head, limit)
                    || this.Above(this._neck, limit)
                )
            )
            {
                float step = Mathf.Min(extra - angle, Shape.Step);
                this._spine.rotation =
                    Quaternion.AngleAxis(step, axis) * this._spine.rotation;
                angle += step;
            }

            float side =
                this._door.HalfWidth
                - GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_DoorMargin
                )
                - GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_Clearance
                );
            this._left.Tuck(this._door, side, this._scale, root.forward);
            this._right.Tuck(this._door, side, this._scale, root.forward);
        }

        /// <summary>Checks the upper surface of the skull or neck.</summary>
        /// <param name="joint">Centre of the probe.</param>
        /// <param name="limit">Usable height in metres.</param>
        /// <returns>Whether the pose needs more flexion.</returns>
        private bool Above(Transform joint, float limit)
        {
            return this._door.Local(joint.position).y
                    + (Shape.HeadRadius * this._scale)
                > limit;
        }

        /// <summary>Caches a collision envelope at avatar scale.</summary>
        /// <param name="bone">Joint centre.</param>
        /// <param name="radius">Skin radius in model space.</param>
        /// <param name="shoe">Whether to use the measured shoe width.</param>
        private void Add(Transform bone, float radius, bool shoe = false)
        {
            if (bone)
            {
                this._probes.Add((bone, radius * this._scale, shoe));
            }
        }

        /// <summary>Finds a frame along the proposed step.</summary>
        /// <param name="from">Current root.</param>
        /// <param name="next">Proposed root.</param>
        /// <returns>The approached frame, if any.</returns>
        private MonsterDoorway Nearby(Vector3 from, Vector3 next)
        {
            float approach = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_DoorApproach
            );
            foreach (MonsterDoorway door in this._doors)
            {
                if (!door || !door.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 a = door.Local(from);
                Vector3 b = door.Local(next);
                float band = approach + door.HalfDepth;
                if (Mathf.Min(a.z, b.z) > band || Mathf.Max(a.z, b.z) < -band)
                {
                    continue;
                }

                if (door == this._door && Mathf.Abs(b.z) <= band)
                {
                    return door;
                }

                if (Mathf.Abs(b.z) >= Mathf.Abs(a.z) && a.z * b.z > 0f)
                {
                    continue;
                }

                float t = Mathf.InverseLerp(a.z, b.z, 0f);
                if (
                    Mathf.Abs(Mathf.Lerp(a.x, b.x, t))
                    <= door.HalfWidth + MonsterNavMeshBuilder.Radius
                )
                {
                    return door;
                }
            }

            return null;
        }
    }
}
