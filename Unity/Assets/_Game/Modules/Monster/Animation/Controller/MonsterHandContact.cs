namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Maintains a palm anchor on an actual room collider.</summary>
    internal sealed class MonsterHandContact
    {
        private readonly MonsterArmContact _left;
        private readonly MonsterArmContact _right;
        private BoxCollider _surface;
        private Transform _target;
        private MonsterArmContact _active;
        private Vector3 _localAnchor;
        private Vector3 _localNormal;
        private float _radius;
        private bool _strike;
        private float _weight;
        private float _start;
        private float _end;
        private string _clip;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterHandContact"/>
        /// class by caching the avatar joints for both arms.
        /// </summary>
        /// <param name="animator">The monster animator.</param>
        internal MonsterHandContact(Animator animator)
        {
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
        }

        /// <summary>Gets the supporting table while it remains solid.</summary>
        internal BoxCollider Surface =>
            this._surface
            && this._surface.enabled
            && this._surface.gameObject.activeInHierarchy
                ? this._surface
                : null;

        /// <summary>Gets the last distance to the active grip.</summary>
        internal float Gap
        {
            get
            {
                if (this._active == null || !this._target)
                {
                    return float.PositiveInfinity;
                }

                return Vector3.Distance(
                    this._active.Palm,
                    this._target.TransformPoint(this._localAnchor)
                );
            }
        }

        /// <summary>Selects an actual surface for the current action.</summary>
        /// <param name="surface">The room collider supporting the hand.</param>
        internal void SetSurface(BoxCollider surface)
        {
            this.Clear();
            this._surface = surface;
            this._target = surface ? surface.transform : null;
            this._localNormal = Vector3.up;
        }

        /// <summary>Locks a hand to a moving object's contact point.</summary>
        /// <param name="target">The transform owning the contact.</param>
        /// <param name="point">The palm position in target coordinates.</param>
        /// <param name="normal">The local surface normal.</param>
        /// <param name="left">Whether to use the left hand.</param>
        /// <param name="clip">The action owning the contact.</param>
        /// <param name="start">Normalized contact start.</param>
        /// <param name="end">Normalized contact end.</param>
        internal void SetTarget(
            Transform target,
            Vector3 point,
            Vector3 normal,
            bool left,
            string clip,
            float start,
            float end
        )
        {
            this.Clear();
            MonsterArmContact arm = left ? this._left : this._right;
            if (!target || !arm.IsBound || normal.sqrMagnitude <= 0f)
            {
                return;
            }

            this._target = target;
            this._active = arm;
            this._localAnchor = point;
            this._localNormal = normal.normalized;
            this._clip = clip;
            this._start = Mathf.Clamp01(start);
            this._end = Mathf.Clamp(end, this._start, 1f);
        }

        /// <summary>Binds the right arm to the tracked player.</summary>
        /// <param name="player">Player head in world space.</param>
        /// <param name="clip">The requested strike.</param>
        internal void Aim(Transform player, string clip)
        {
            this.SetTarget(
                player,
                Vector3.zero,
                Vector3.up,
                false,
                clip,
                GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_StrikeStart
                ),
                GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_StrikeEnd
                )
            );
            this._strike = true;
            if (clip == MonsterAnimationConstants.Final)
            {
                this._radius = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_NeckRadius
                );
            }
        }

        /// <summary>Tracks a grip in the moving panel's local frame.</summary>
        /// <param name="opening">Authored handle on a moving part.</param>
        internal void Grip(MonsterOpening opening)
        {
            if (opening.IsBarrel && this._target == opening.transform)
            {
                // Both clips share the grip. Keep the current IK weight.
                this._clip = opening.Clip;
                this._start = opening.GripStart;
                this._end = opening.GripEnd;
                return;
            }

            this.SetTarget(
                opening.transform,
                Vector3.zero,
                Vector3.up,
                opening.Left,
                opening.Clip,
                opening.GripStart,
                opening.GripEnd
            );

            // The upturned palm supports the chest lid without wrapping.
            this._radius =
                opening.Clip == MonsterContactConstants.ChestOpen
                    ? 0f
                    : opening.Radius;
        }

        /// <summary>Blends one hand independently of the other.</summary>
        /// <param name="clip">Current animation name.</param>
        /// <param name="progress">Normalized playback time.</param>
        /// <param name="dt">Elapsed time in seconds.</param>
        internal void Follow(string clip, float progress, float dt)
        {
            bool contact =
                this._clip == clip
                && progress >= this._start
                && (
                    progress < this._end
                    || (this._strike && clip == MonsterAnimationConstants.Final)
                );
            this.Apply(contact ? 1f : 0f, dt);
        }

        /// <summary>
        /// Prepares the trunk before the hand takes ownership of a contact.
        /// The target is sampled again after the feet and spine are solved.
        /// </summary>
        /// <param name="clip">Current action.</param>
        /// <param name="progress">Normalized playback time.</param>
        /// <returns>Desired stance or a zero-weight request.</returns>
        internal MonsterReach Plan(string clip, float progress)
        {
            if (!this._target || !this._target.gameObject.activeInHierarchy)
            {
                return default;
            }

            bool table =
                this._surface
                && this._surface.enabled
                && clip == MonsterBrainConstants.LookUnderTable;
            MonsterArmContact arm = table ? this._right : this._active;
            if (arm == null || !arm.IsBound || (!table && this._clip != clip))
            {
                return default;
            }

            float lead = GameConfiguration.Float(
                SettingId.Monster_Animation_Reach_Anticipation
            );
            float start = this._start;
            float end = this._end;
            if (table)
            {
                start = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_PlantProgress
                );
                end = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_LiftProgress
                );
            }

            float weight = Mathf.InverseLerp(start - lead, start, progress);
            if (clip != MonsterAnimationConstants.Final && end < 1f)
            {
                weight *= 1f - Mathf.InverseLerp(end, end + lead, progress);
            }

            if (weight <= 0f)
            {
                return default;
            }

            Vector3 point = this.TargetPoint();
            float underside = float.PositiveInfinity;
            if (table)
            {
                Vector3 local = this.SurfaceAnchor(arm.Palm, arm.PalmDepth);
                point = this._target.TransformPoint(local);
                float thickness = Mathf.Min(
                    this._surface.size.y * Mathf.Abs(this._target.lossyScale.y),
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Reach_TopThickness
                    )
                );
                underside = point.y - arm.PalmDepth - thickness;
            }

            return new MonsterReach(
                point,
                arm.Palm,
                arm.Shoulder,
                arm.Length,
                weight,
                underside
            );
        }

        /// <summary>Blends onto the tabletop during the single dip.</summary>
        /// <param name="progress">Normalized time in the inspection.</param>
        /// <param name="dt">Elapsed time in seconds.</param>
        internal void Support(float progress, float dt)
        {
            float reach = Mathf.InverseLerp(
                GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_StartProgress
                ),
                GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_PlantProgress
                ),
                progress
            );
            float release = Mathf.InverseLerp(
                GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_LiftProgress
                ),
                GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_ReleaseProgress
                ),
                progress
            );

            // The hand starts beside the thigh. Projecting it just once
            // there would lock the palm to the near edge for the entire
            // dip. Follow the animated approach until the hand plants.
            if (reach < 1f)
            {
                this._active = null;
            }

            this.Apply(Mathf.Min(reach, 1f - release), dt);
        }

        /// <summary>Releases the active contact.</summary>
        internal void Clear()
        {
            this._surface = null;
            this._clip = null;
            this._target = null;
            this._active = null;
            this._weight = 0f;
            this._radius = 0f;
            this._strike = false;
        }

        /// <summary>Applies contact after animation evaluation.</summary>
        /// <param name="desired">The animation's desired weight.</param>
        /// <param name="dt">The elapsed frame time.</param>
        internal void Apply(float desired, float dt)
        {
            if (
                !this._target
                || !this._target.gameObject.activeInHierarchy
                || (
                    this._clip == null
                    && (!this._surface || !this._surface.enabled)
                )
            )
            {
                this.Clear();
                return;
            }

            if (desired > 0f && this._active == null && this._surface)
            {
                this.Acquire();
            }

            if (this._active == null || !this._active.IsBound)
            {
                return;
            }

            Vector3 point = this.TargetPoint();
            Vector3 normal = this._target.TransformDirection(this._localNormal);
            float wanted =
                this._strike
                || this._active.CanReach(point, normal, this._surface != null)
                    ? desired
                    : 0f;
            float speed = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_BlendSpeed
            );
            this._weight = Mathf.MoveTowards(this._weight, wanted, speed * dt);
            if (this._weight > 0f)
            {
                this._active.Apply(
                    point,
                    normal,
                    this._weight,
                    this._target.right,
                    this._radius,
                    this._strike,
                    this._clip
                );
            }
        }

        /// <summary>Samples the grip or headset in its current pose.</summary>
        /// <returns>World-space contact in metres.</returns>
        private Vector3 TargetPoint()
        {
            if (!this._strike)
            {
                return this._target.TransformPoint(this._localAnchor);
            }

            Vector3 headset = this._target.position;
            if (this._clip != MonsterAnimationConstants.Final)
            {
                return headset;
            }

            // Looking up or tilting the headset must not shift the neck
            // sideways. Both the spine and the striking arm use this point.
            float drop = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_NeckOffset
            );
            return headset - (Vector3.up * drop);
        }

        /// <summary>Plant the right hand and keep the left free.</summary>
        private void Acquire()
        {
            MonsterArmContact arm = this._right;
            if (!arm.IsBound)
            {
                return;
            }

            Vector3 anchor = this.SurfaceAnchor(arm.Palm, arm.PalmDepth);
            Vector3 point = this._surface.transform.TransformPoint(anchor);
            Vector3 normal = this._surface.transform.up;
            if (!arm.CanReach(point, normal, true))
            {
                // A different table size may require moving the support
                // point to the reachable edge nearest the shoulder.
                anchor = this.SurfaceAnchor(arm.Shoulder, arm.PalmDepth);
                point = this._surface.transform.TransformPoint(anchor);
            }

            if (arm.CanReach(point, normal, true))
            {
                this._active = arm;
                this._localAnchor = anchor;
            }
        }

        /// <summary>Returns a point on the collider top.</summary>
        /// <param name="position">The sampled world-space position.</param>
        /// <param name="depth">Thickness under the knuckle plane.</param>
        /// <returns>The contact in collider-local coordinates.</returns>
        private Vector3 SurfaceAnchor(Vector3 position, float depth)
        {
            Transform surface = this._surface.transform;
            Vector3 half = this._surface.size * UnitConstants.Half;
            Vector3 center = this._surface.center;
            Vector3 local = surface.InverseTransformPoint(position) - center;
            float margin = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_EdgeMargin
            );
            Vector3 scale = surface.lossyScale;
            float epsilon = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_Epsilon
            );
            float xScale = Mathf.Max(Mathf.Abs(scale.x), epsilon);
            float yScale = Mathf.Max(Mathf.Abs(scale.y), epsilon);
            float zScale = Mathf.Max(Mathf.Abs(scale.z), epsilon);
            float x = Mathf.Max(0f, half.x - (margin / xScale));
            float z = Mathf.Max(0f, half.z - (margin / zScale));
            float clearance = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_TableClearance
            );
            return center
                + new Vector3(
                    Mathf.Clamp(local.x, -x, x),
                    half.y + ((depth + clearance) / yScale),
                    Mathf.Clamp(local.z, -z, z)
                );
        }
    }
}
