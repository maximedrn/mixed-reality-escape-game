namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Controls the stoop and final hand clearance.</summary>
    internal sealed class MonsterBodyGuard
    {
        private readonly Transform _model;
        private readonly Transform _spine;
        private readonly Transform _neck;
        private readonly Transform _chest;
        private readonly Transform _head;
        private readonly MonsterHandGuard _left;
        private readonly MonsterHandGuard _right;
        private float _lean;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterBodyGuard"/>
        /// class using the avatar's existing joints.
        /// </summary>
        /// <param name="bones">The cached rig.</param>
        /// <param name="model">The scaled animator root.</param>
        internal MonsterBodyGuard(Transform[] bones, Transform model)
        {
            this._model = model;
            this._spine = MonsterLimbSolver.Find(
                bones,
                MonsterGuardConstants.Spine
            );
            this._chest = MonsterLimbSolver.Find(
                bones,
                MonsterContactConstants.Chest
            );
            this._head = MonsterLimbSolver.Find(
                bones,
                MonsterContactConstants.Head
            );
            this._neck = MonsterLimbSolver.Find(
                bones,
                MonsterGuardConstants.Neck
            );
            this._left = new MonsterHandGuard(
                bones,
                MonsterContactConstants.Left,
                MonsterContactConstants.Right
            );
            this._right = new MonsterHandGuard(
                bones,
                MonsterContactConstants.Right,
                MonsterContactConstants.Left
            );
        }

        /// <summary>Bends upright poses towards the floor.</summary>
        /// <param name="root">Navigation frame, unaffected by the IK.</param>
        internal void Bend(Transform root)
        {
            if (!this._spine || !this._neck)
            {
                return;
            }

            Vector3 axis = this._neck.position - this._spine.position;
            float tilt =
                Mathf.Atan2(
                    Vector3.Dot(axis, root.forward),
                    Vector3.Dot(axis, root.up)
                ) * Mathf.Rad2Deg;
            float stoop = GameConfiguration.Float(
                SettingId.Monster_Animation_Stoop
            );
            float delta = Mathf.Clamp(stoop - tilt, 0f, stoop);
            this._spine.rotation =
                Quaternion.AngleAxis(delta, root.right) * this._spine.rotation;
        }

        /// <summary>Share the reach along the spine and keep gaze.</summary>
        /// <param name="root">Navigation frame.</param>
        /// <param name="reach">Current target and contact weight.</param>
        /// <param name="dt">Elapsed seconds.</param>
        /// <returns>Requested pelvis drop before both leg solves.</returns>
        internal float Prepare(Transform root, MonsterReach reach, float dt)
        {
            if (!this._head || !this._spine || !this._neck || !this._chest)
            {
                return 0f;
            }

            float drop = reach.Solve(
                this._head.position,
                root,
                out float angle
            );
            float speed = GameConfiguration.Float(
                SettingId.Monster_Animation_Reach_SpineSpeed
            );
            this._lean = Mathf.MoveTowards(this._lean, angle, dt * speed);
            if (this._lean != 0f)
            {
                Quaternion gaze = this._neck.rotation;
                Quaternion lean = Quaternion.AngleAxis(
                    this._lean * Project.Core.Constants.UnitConstants.Half,
                    root.right
                );
                this._spine.rotation = lean * this._spine.rotation;
                this._chest.rotation = lean * this._chest.rotation;
                this._neck.rotation = gaze;
            }

            return drop;
        }

        /// <summary>Keep the head and chest outside the furniture.</summary>
        /// <param name="edge">Nearest edge of the active table.</param>
        /// <returns>Pelvis setback before solving the feet.</returns>
        internal Vector3 ClearTable(MonsterTableEdge edge)
        {
            if (!edge.Active || !this._head || !this._chest || !this._neck)
            {
                return Vector3.zero;
            }

            float scale = Mathf.Abs(this._model.lossyScale.x);
            float radius = scale * MonsterGuardConstants.HeadRadius;
            float margin =
                scale
                * GameConfiguration.Float(
                    SettingId.Monster_Animation_Clearance
                );
            float gap = Mathf.Min(
                edge.Distance(this._head.position),
                edge.Distance(this._neck.position)
            );
            float chest = edge.Distance(this._chest.position);
            float retreat = Mathf.Max(
                radius - gap,
                (scale * MonsterGuardConstants.ChestRadius) - chest
            );
            return edge.Normal * Mathf.Max(0f, retreat + margin);
        }

        /// <summary>Enforces clearance after prop IK.</summary>
        /// <param name="dt">Elapsed seconds for releasing a correction.</param>
        /// <param name="frame">Optional frame constraining the arms.</param>
        /// <param name="floor">Measured floor elevation in metres.</param>
        /// <param name="edge">Boundary for the free arm.</param>
        internal void Protect(
            float dt,
            Transform frame,
            float floor,
            MonsterTableEdge edge
        )
        {
            float scale = Mathf.Abs(this._model.lossyScale.x);
            float padding = GameConfiguration.Float(
                SettingId.Monster_Animation_Clearance
            );
            float release =
                dt
                * GameConfiguration.Float(
                    SettingId.Monster_Animation_ArmRelease
                );
            this._left.Protect(
                this._model.forward,
                scale,
                padding,
                release,
                frame,
                floor,
                edge
            );
            this._right.Protect(
                this._model.forward,
                scale,
                padding,
                release,
                frame,
                floor
            );
        }
    }
}
