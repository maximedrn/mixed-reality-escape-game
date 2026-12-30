namespace Project.Monster
{
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>
    /// Repeats the production inspection without a session or combat AI.
    /// The table and its collider share a pivot at floor level.
    /// </summary>
    public sealed class MonsterTablePreview : MonoBehaviour
    {
        [SerializeField]
        private Transform _eye;

        [SerializeField]
        private Transform _stage;

        [SerializeField]
        private MonsterAnimation _motion;

        [SerializeField]
        private BoxCollider _top;

        [SerializeField]
        private float[] _heights;

        [SerializeField]
        private float _restSeconds;

        private int _index;
        private float _rest;
        private float _previousHeight;
        private bool _placed;

        /// <summary>Shares the viewer when opened from the gallery.</summary>
        /// <param name="eye">Tracked centre eye.</param>
        public void BindEye(Transform eye) => this._eye = eye;

        /// <summary>Place an inspection at the viewer's floor origin.</summary>
        /// <param name="eye">Tracked centre eye.</param>
        /// <param name="pivot">Parent of the stage.</param>
        /// <returns>Whether the pose is ready.</returns>
        internal static bool TryPlace(Transform eye, Transform pivot)
        {
            Vector3 head = eye.position;
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            if (forward.sqrMagnitude < Mathf.Epsilon)
            {
                return false;
            }

            if (head.y > 0f)
            {
                pivot.SetPositionAndRotation(
                    Vector3.ProjectOnPlane(head, Vector3.up),
                    Quaternion.LookRotation(forward)
                );
            }
            else if (!Application.isEditor)
            {
                return false;
            }

            return true;
        }

        /// <summary>Wait for the floor-relative pose.</summary>
        private void Awake()
        {
            this._stage.gameObject.SetActive(false);
            this._previousHeight = this._heights[0];
        }

        /// <summary>Place once so the viewer can move freely.</summary>
        /// <returns>Whether a horizontal viewing direction is known.</returns>
        private bool Place()
        {
            if (!TryPlace(this._eye, this.transform))
            {
                return false;
            }

            this._stage.gameObject.SetActive(true);
            return true;
        }

        /// <summary>Move the tabletop only after the hand is free.</summary>
        private void Update()
        {
            if (!this._placed)
            {
                this._placed = this.Place();
                return;
            }

            float dt = Time.deltaTime;
            this._motion.Tick(dt, 0f, 0f);
            if (this._motion.Busy || dt <= 0f)
            {
                return;
            }

            this._rest += dt;
            float next = this._heights[this._index];
            Transform table = this._top.transform;
            Vector3 scale = table.localScale;
            scale.y = Mathf.SmoothStep(
                this._previousHeight,
                next,
                this._rest / this._restSeconds
            );
            table.localScale = scale;
            if (this._rest < this._restSeconds)
            {
                return;
            }

            this._motion.Request(MonsterBrainConstants.LookUnderTable);
            this._motion.SetTableSupport(this._top);
            this._previousHeight = next;
            this._index = (this._index + 1) % this._heights.Length;
            this._rest = 0f;
        }
    }
}
