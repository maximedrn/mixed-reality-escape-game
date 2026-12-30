namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Monster.MonsterLimbSolver;

    /// <summary>Samples a walkable surface under one animated leg.</summary>
    internal sealed class MonsterFootContact
    {
        private readonly Transform _thigh;
        private readonly Transform _shin;
        private readonly Transform _foot;
        private readonly Transform _toe;
        private readonly RaycastHit[] _hits = new RaycastHit[
            MonsterContactConstants.GroundHits
        ];

        private Vector3 _goal;
        private Quaternion _rotation;
        private Transform _support;
        private Vector3 _anchor;
        private bool _valid;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterFootContact"/>
        /// class by caching the leg joints once.
        /// </summary>
        /// <param name="bones">The animator's hierarchy.</param>
        /// <param name="side">The left or right joint prefix.</param>
        internal MonsterFootContact(Transform[] bones, string side)
        {
            this._thigh = Find(bones, side + MonsterContactConstants.Thigh);
            this._shin = Find(bones, side + MonsterContactConstants.Shin);
            this._foot = Find(bones, side + MonsterContactConstants.Ankle);
            this._toe = Find(bones, side + MonsterContactConstants.Toe);
        }

        /// <summary>
        /// Gets a value indicating whether the foot has a valid support.
        /// </summary>
        internal bool Supported => this._valid;

        /// <summary>Gets the measured floor under this foot.</summary>
        internal float GroundY { get; private set; }

        /// <summary>Gets lost leg extension above the locked sole.</summary>
        internal float Compression =>
            this._valid
                ? Vector3.Distance(this._thigh.position, this._shin.position)
                    + Vector3.Distance(this._shin.position, this._foot.position)
                    - (this._thigh.position.y - this._goal.y)
                : 0f;

        /// <summary>Samples the ground before the pelvis moves.</summary>
        /// <param name="root">The navigation root at floor level.</param>
        /// <param name="drag">Keep height contact without locking XZ.</param>
        /// <returns>Required vertical pelvis compensation in metres.</returns>
        internal float Sample(Transform root, bool drag = false)
        {
            this._valid = false;
            if (!this._thigh || !this._shin || !this._foot || !this._toe)
            {
                return 0f;
            }

            Vector3 foot = this._foot.position;
            float height =
                Vector3.Distance(foot, this._toe.position)
                * GameConfiguration.Float(
                    SettingId.Monster_Animation_Ground_SoleRatio
                );
            float lift = foot.y - root.position.y - height;
            float release = GameConfiguration.Float(
                SettingId.Monster_Animation_Ground_ReleaseHeight
            );
            if (
                (!drag && lift >= release)
                || !this.Probe(root, out RaycastHit hit)
            )
            {
                this._support = null;
                return 0f;
            }

            if (drag)
            {
                this._support = null;
            }

            float weight = drag
                ? 1f
                : 1f - Mathf.InverseLerp(0f, release, lift);
            Vector3 goal = drag ? foot : this.Anchor(hit, foot);
            goal.y = hit.point.y + height;
            this._goal = Vector3.Lerp(foot, goal, weight);
            this.GroundY = hit.point.y;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, hit.normal);
            Quaternion pose = this._foot.rotation;
            this._rotation = Quaternion.Slerp(pose, tilt * pose, weight);
            this._valid = true;
            return Mathf.Min(0f, hit.point.y - root.position.y) * weight;
        }

        /// <summary>Corrects the leg after pelvis compensation.</summary>
        /// <param name="forward">The actor's world facing direction.</param>
        /// <param name="turnout">Outward knee angle in a deep crouch.</param>
        internal void Solve(Vector3 forward, float turnout)
        {
            if (!this._valid)
            {
                return;
            }

            Vector3 toe = this._toe.position - this._foot.position;
            Vector3 pole = Vector3.ProjectOnPlane(toe, Vector3.up).normalized;
            if (Vector3.Dot(pole, forward) <= 0f)
            {
                pole = forward;
            }

            pole = Quaternion.AngleAxis(turnout, Vector3.up) * pole;
            float epsilon = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_Epsilon
            );
            if (
                MonsterLimbSolver.TrySolveWithPole(
                    this._thigh.position,
                    this._shin.position,
                    this._foot.position,
                    (this._goal, pole),
                    epsilon,
                    out Vector3 knee,
                    out Vector3 ankle
                )
            )
            {
                MonsterLimbSolver.Apply(
                    this._thigh,
                    this._shin,
                    this._foot,
                    knee,
                    ankle,
                    this._rotation
                );
            }
        }

        /// <summary>Filters the actor, walls and non-solid triggers.</summary>
        /// <param name="root">The monster's navigation root.</param>
        /// <param name="ground">Receives the closest walkable hit.</param>
        /// <returns>Whether a floor is within step range.</returns>
        private bool Probe(Transform root, out RaycastHit ground)
        {
            float range = GameConfiguration.Float(
                SettingId.Monster_Animation_Ground_Range
            );
            float minimum = GameConfiguration.Float(
                SettingId.Monster_Animation_Ground_MinUp
            );
            Vector3 origin = this._foot.position;
            origin.y = root.position.y + range;
            int count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                this._hits,
                range + range,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            ground = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = this._hits[i];
                if (
                    hit.distance < nearest
                    && hit.normal.y >= minimum
                    && !hit.collider.transform.IsChildOf(root)
                )
                {
                    nearest = hit.distance;
                    ground = hit;
                }
            }

            return ground.collider;
        }

        /// <summary>Locks the stance to the support's local space.</summary>
        /// <param name="hit">The sampled floor contact.</param>
        /// <param name="foot">The animated ankle position.</param>
        /// <returns>The horizontal contact position.</returns>
        private Vector3 Anchor(RaycastHit hit, Vector3 foot)
        {
            Transform surface = hit.collider.transform;
            float radius = GameConfiguration.Float(
                SettingId.Monster_Animation_Ground_LockRadius
            );
            Vector3 point = surface.TransformPoint(this._anchor);
            point.y = foot.y;
            if (surface != this._support)
            {
                this._support = surface;
                this._anchor = surface.InverseTransformPoint(hit.point);
                return foot;
            }

            // Let the foot roll off the old contact before relocking it.
            float travel = (point - foot).magnitude;
            if (travel >= radius)
            {
                this._support = null;
                return foot;
            }

            return Vector3.Lerp(
                point,
                foot,
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        radius * UnitConstants.Half,
                        radius,
                        travel
                    )
                )
            );
        }
    }
}
