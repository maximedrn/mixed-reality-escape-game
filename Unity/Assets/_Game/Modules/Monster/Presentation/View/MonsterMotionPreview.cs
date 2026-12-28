namespace Project.Monster
{
    using UnityEngine;
    using static Project.Core.Configuration.GameConfiguration;
    using static Project.Core.Configuration.SettingId;
    using A = Project.Monster.Constants.MonsterAnimationConstants;
    using C = Project.Monster.Constants.MonsterContactConstants;

    /// <summary>
    /// Rehearses one state with the actual ground, grip and reach solvers.
    /// No brain or combat session can take control of the actor.
    /// </summary>
    public sealed class MonsterMotionPreview : MonoBehaviour
    {
        [SerializeField]
        private MonsterAnimation _motion;

        [SerializeField]
        private Transform _target;

        private Transform _eye;
        private Transform _stage;
        private Animator _animator;
        private MonsterOpening _opening;
        private Vector3 _origin;
        private Quaternion _heading;
        private string _clip;
        private float _rest;
        private bool _placed;

        /// <summary>Assign the actor and optional attack reference.</summary>
        /// <param name="motion">Production animation adapter.</param>
        /// <param name="target">Visible head surrogate.</param>
        public void Configure(MonsterAnimation motion, Transform target)
        {
            this._motion = motion;
            this._target = target;
        }

        /// <summary>Supply the tracked viewer before playback starts.</summary>
        /// <param name="eye">Centre eye in the tracking space.</param>
        public void BindEye(Transform eye) => this._eye = eye;

        /// <summary>Remember the authored pose before the first loop.</summary>
        private void Awake()
        {
            Transform actor = this._motion.transform;
            this._clip = this.gameObject.scene.name;
            this._stage = actor.parent;
            this._origin = actor.localPosition;
            this._heading = actor.localRotation;
            this._animator = actor.GetComponentInChildren<Animator>();
            this._opening =
                this._stage.GetComponentInChildren<MonsterOpening>();
            this._stage.gameObject.SetActive(false);
        }

        /// <summary>
        /// Keep the viewing position independent of the action.
        /// </summary>
        private void Update()
        {
            if (!this._placed)
            {
                if (!MonsterTablePreview.TryPlace(this._eye, this.transform))
                {
                    return;
                }

                this._placed = true;
                this._stage.gameObject.SetActive(true);
                this._motion.BindRoom(this._target, this._stage);
                this.Restart();
            }

            if (this._target)
            {
                // Place a proxy at arm's reach so the viewer can inspect
                // the hit from the side, including the offset to the neck.
                Vector3 point = this._target.position;
                point.y = this._eye.position.y;
                this._target.position = point;
            }

            float dt = Time.deltaTime;
            if (this._rest > 0f)
            {
                this._rest -= dt;
                if (this._rest <= 0f)
                {
                    this.Restart();
                }

                return;
            }

            float phase = this
                ._animator.GetCurrentAnimatorStateInfo(0)
                .normalizedTime;
            if (phase >= 1f)
            {
                this._animator.speed = 0f;
                this._rest = Mathf.Max(Mathf.Epsilon, Float(Gallery_Rest));
                return;
            }

            float speed = this.Travel(phase, dt);
            this._motion.Tick(dt, speed, 0f);
        }

        /// <summary>
        /// Reset the actor and prop, including a released lid.
        /// </summary>
        private void Restart()
        {
            Transform actor = this._motion.transform;
            actor.localPosition = this._origin;
            actor.localRotation = this._heading;

            // Hold the single state. In gameplay an open barrel normally
            // chains into a second clip, which belongs to a separate scene.
            this._motion.Request(this._clip, true);
            if (this._opening)
            {
                bool close = this._clip is C.LockerClose or C.BarrelClose;
                bool drop = this._clip == C.BarrelDrop;
                this._opening.PreparePreview(close || drop);
                if (drop)
                {
                    this._opening.BeginDrop(actor.right);
                }

                this._motion.BindGrip(this._opening, close);
            }

            // Do not blend through idle when inspecting a transition.
            int state = Animator.StringToHash(A.BaseLayer + this._clip);
            this._animator.Play(state, 0, 0f);
            this._animator.Update(0f);
            if (this._clip is C.Pass or C.Duck)
            {
                this._motion.AllowsStep(this._stage.position);
            }
        }

        /// <summary>
        /// Supply only the root movement normally owned by AI.
        /// </summary>
        /// <param name="phase">Progress in the selected clip.</param>
        /// <param name="dt">Elapsed seconds.</param>
        /// <returns>Realized speed for footsteps.</returns>
        private float Travel(float phase, float dt)
        {
            Transform actor = this._motion.transform;
            if (this._clip is A.TurnLeft or A.TurnRight)
            {
                float t = Mathf.InverseLerp(
                    Float(Monster_Animation_TurnBegin),
                    Float(Monster_Animation_TurnEnd),
                    phase
                );
                float angle =
                    Float(Monster_Animation_TurnDegrees)
                    * Mathf.SmoothStep(0f, 1f, t);
                actor.localRotation =
                    this._heading
                    * Quaternion.AngleAxis(
                        this._clip == A.TurnLeft ? -angle : angle,
                        Vector3.up
                    );
                return 0f;
            }

            float pace = Float(Gallery_Pace);
            float speed = this._clip switch
            {
                A.WalkStart => Mathf.SmoothStep(0f, pace, phase),
                A.WalkStop => Mathf.SmoothStep(pace, 0f, phase),
                A.LimpWalk or C.Pass => pace,
                _ => 0f,
            };
            Vector3 next = actor.position + (actor.forward * (speed * dt));
            if (speed <= 0f || !this._motion.AllowsStep(next))
            {
                return 0f;
            }

            actor.position = next;
            return speed;
        }
    }
}
