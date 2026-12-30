namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Fits both legs to the room after generic animation.</summary>
    internal sealed class MonsterGroundContact
    {
        private readonly Transform _pelvis;
        private readonly MonsterFootContact _left;
        private readonly MonsterFootContact _right;
        private readonly Renderer[] _skins;
        private float _offset;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterGroundContact"/>
        /// class for one avatar.
        /// </summary>
        /// <param name="animator">The current skinned model.</param>
        internal MonsterGroundContact(Animator animator)
        {
            Transform[] bones = animator.GetComponentsInChildren<Transform>(
                true
            );
            this._pelvis = MonsterLimbSolver.Find(
                bones,
                MonsterContactConstants.Hips
            );
            this._left = new MonsterFootContact(
                bones,
                MonsterContactConstants.Left
            );
            this._right = new MonsterFootContact(
                bones,
                MonsterContactConstants.Right
            );
            this._skins = animator.GetComponentsInChildren<SkinnedMeshRenderer>(
                true
            );
            this.Body = new MonsterBodyGuard(bones, animator.transform);
        }

        /// <summary>Gets the guard bound to this same skeleton.</summary>
        internal MonsterBodyGuard Body { get; }

        /// <summary>Gets the highest floor supporting either foot.</summary>
        internal float GroundY { get; private set; }

        /// <summary>Checks whether the animator writes a fresh pose.</summary>
        /// <param name="animator">The current monster animator.</param>
        /// <returns>Whether contact can use the current frame.</returns>
        internal bool CanEvaluate(Animator animator)
        {
            if (animator.cullingMode == AnimatorCullingMode.AlwaysAnimate)
            {
                return true;
            }

            foreach (Renderer skin in this._skins)
            {
                if (skin && skin.isVisible)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Adapts the visual skeleton to uneven terrain.</summary>
        /// <param name="root">The untouched navigation root.</param>
        /// <param name="dt">Elapsed animation time in seconds.</param>
        /// <param name="dragRight">Allow the right sole to slide.</param>
        /// <param name="dip">Extra descent for a lower tabletop.</param>
        /// <param name="edge">Boundary of the inspected table.</param>
        internal void Apply(
            Transform root,
            float dt,
            bool dragRight,
            float dip,
            MonsterTableEdge edge
        )
        {
            this.GroundY = root.position.y;
            if (!this._pelvis)
            {
                return;
            }

            float desired = Mathf.Min(
                this._left.Sample(root),
                this._right.Sample(root, dragRight)
            );
            if (this._left.Supported)
            {
                this.GroundY = this._left.GroundY;
            }

            if (this._right.Supported)
            {
                this.GroundY = this._left.Supported
                    ? Mathf.Max(this.GroundY, this._right.GroundY)
                    : this._right.GroundY;
            }

            if (this._left.Supported && this._right.Supported)
            {
                desired = Mathf.Min(desired, dip);
            }

            float speed = GameConfiguration.Float(
                SettingId.Monster_Animation_Ground_PelvisSpeed
            );
            this._offset = Mathf.MoveTowards(this._offset, desired, speed * dt);

            // Deep crouches send the knees forward into a low handle.
            // Sit back only after exhausting the shallow table adjustment.
            float shallow = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_MaxTableDip
            );
            float setback = Mathf.Min(0f, this._offset + shallow);
            float retreat =
                setback
                * GameConfiguration.Float(
                    SettingId.Monster_Animation_Reach_Setback
                );
            this._pelvis.position +=
                (Vector3.up * this._offset) + (root.forward * retreat);
            this._pelvis.position += this.Body.ClearTable(edge);

            // The FBX already bends the legs. Include that descent even
            // when the IK correction for this table height is zero.
            float depth = edge.Active
                ? Mathf.Max(this._left.Compression, this._right.Compression)
                : -this._offset;
            float turnout =
                Mathf.InverseLerp(
                    shallow,
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Reach_Crouch
                    ),
                    depth
                )
                * GameConfiguration.Float(
                    edge.Active
                        ? SettingId.Monster_Animation_Contact_TableTurn
                        : SettingId.Monster_Animation_Reach_KneeTurn
                );
            this._left.Solve(root.forward, -turnout);
            this._right.Solve(root.forward, turnout);
        }
    }
}
