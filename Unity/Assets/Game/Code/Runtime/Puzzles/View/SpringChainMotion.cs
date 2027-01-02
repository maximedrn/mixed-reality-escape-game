namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Puzzles.SpringChainConstants;

    /// <summary>
    /// Simulates a damped mass-spring chain at a bounded fixed step.
    /// </summary>
    public sealed class SpringChainMotion : MonoBehaviour
    {
        private readonly Vector3[] _points = new Vector3[MassCount];
        private readonly Vector3[] _velocity = new Vector3[MassCount];
        private readonly Vector3[] _force = new Vector3[MassCount];

        [SerializeField]
        private Transform[] _links;

        [SerializeField]
        private Transform _hook;

        [SerializeField]
        private CapsuleCollider[] _segments;

        [SerializeField]
        private float _rest;

        [SerializeField]
        private float _pitch;

        private float _accumulator;
        private float _slack;
        private float _tug;
        private float _lastLength;
        private bool _resting;

        /// <summary>Gets the physical attachment at the chain's end.</summary>
        public Transform Hook => this._hook;

        /// <summary>Stores the authored path and link spacing.</summary>
        /// <param name="links">Shared-mesh rendered links in order.</param>
        /// <param name="hook">Physical end of the chain.</param>
        /// <param name="rest">Length of the chain at rest.</param>
        /// <param name="pitch">Center-to-center spacing of the links.</param>
        public void Bind(
            Transform[] links,
            Transform hook,
            float rest,
            float pitch
        )
        {
            this._links = links;
            this._hook = hook;
            this._rest = rest;
            this._pitch = pitch;
            this.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            this._segments = new CapsuleCollider[MassCount - 1];
            for (int i = 0; i < this._segments.Length; ++i)
            {
                GameObject segment = new(nameof(CapsuleCollider));
                segment.transform.SetParent(this.transform, false);
                CapsuleCollider shape = segment.AddComponent<CapsuleCollider>();
                shape.radius = ChainRadius;
                this._segments[i] = shape;
            }

            this.ResetShape();
        }

        /// <summary>
        /// Restores the neutral chain shape for a new session.
        /// </summary>
        public void ResetShape()
        {
            this._accumulator = 0f;
            this._tug = 0f;
            this._resting = false;
            this._lastLength = this._rest;
            this._slack = GameConfiguration.Float(SettingId.Escape_ChainTug);
            for (int i = 0; i < MassCount; ++i)
            {
                this._points[i] =
                    Vector3.down * (this._rest * i / (MassCount - 1));
                this._velocity[i] = Vector3.zero;
            }

            this.PoseLinks(this._rest);
        }

        /// <summary>
        /// Advances the fixed solver and poses the visible links.
        /// </summary>
        /// <param name="delta">Time in the current playing frame.</param>
        /// <param name="paidOut">Length released by the loaded pulley.</param>
        /// <param name="hand">
        /// Optional world-space position of a held grip.
        /// </param>
        public void Step(float delta, float paidOut, Vector3? hand)
        {
            Vector3? local = hand.HasValue
                ? this.transform.InverseTransformPoint(hand.Value)
                : null;
            float limit = this._rest + paidOut;
            float desired = Mathf.Clamp(
                (local?.magnitude ?? limit) - limit,
                0f,
                this._slack
            );
            this._tug = Mathf.MoveTowards(this._tug, desired, delta * TugSpeed);
            float length = limit + this._tug;
            if (
                this._resting
                && !local.HasValue
                && Mathf.Approximately(length, this._lastLength)
            )
            {
                return;
            }

            this._lastLength = length;
            Vector3? target = local.HasValue
                ? Vector3.ClampMagnitude(local.Value, length + this._slack)
                : null;
            this._accumulator = Mathf.Min(
                this._accumulator + delta,
                StepTime * MaxSteps
            );
            while (this._accumulator >= StepTime)
            {
                this.Integrate(length / (MassCount - 1), target);
                this._accumulator -= StepTime;
            }

            this.PoseLinks(length);
            this._resting = !target.HasValue && this.CameToRest();
        }

        /// <summary>Stops shape updates while the chain hangs still.</summary>
        /// <returns>Whether the chain has come to rest.</returns>
        private bool CameToRest()
        {
            for (int i = 1; i < MassCount; ++i)
            {
                if (this._velocity[i].sqrMagnitude > RestSpeedSquared)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Applies spring, damping and gravity forces to the chain.
        /// </summary>
        /// <param name="rest">Natural length of a spring.</param>
        /// <param name="target">The hand's local constrained target.</param>
        private void Integrate(float rest, Vector3? target)
        {
            this._force[0] = Vector3.zero;
            Vector3 gravity = this.transform.InverseTransformVector(
                Physics.gravity
            );
            for (int i = 1; i < MassCount; ++i)
            {
                this._force[i] = gravity - (this._velocity[i] * Drag);
            }

            for (int i = 1; i < MassCount; ++i)
            {
                Vector3 link = this._points[i] - this._points[i - 1];
                float length = Mathf.Max(Mathf.Epsilon, link.magnitude);
                Vector3 direction = link / length;
                float relative = Vector3.Dot(
                    this._velocity[i] - this._velocity[i - 1],
                    direction
                );
                Vector3 spring =
                    direction
                    * (((length - rest) * Stiffness) + (relative * Damping));
                this._force[i] -= spring;
                this._force[i - 1] += spring;
            }

            if (target.HasValue)
            {
                this._force[^1] +=
                    (target.Value - this._points[^1]) * HandSpring;
            }

            for (int i = 1; i < MassCount; ++i)
            {
                this._velocity[i] += this._force[i] * StepTime;
                Vector3 step = this._points[i] + (this._velocity[i] * StepTime);
                Vector3 previous = this._points[i - 1];
                this._points[i] =
                    previous
                    + Vector3.ClampMagnitude(step - previous, rest * MaxStrain);
            }
        }

        /// <summary>
        /// Interpolates visible links between the simulated masses.
        /// </summary>
        /// <param name="length">Chain length including paid out links.</param>
        private void PoseLinks(float length)
        {
            int visible = Mathf.Min(
                this._links.Length,
                Mathf.CeilToInt(length / this._pitch)
            );
            for (int i = 0; i < this._links.Length; ++i)
            {
                Transform link = this._links[i];
                bool show = i < visible;
                if (link.gameObject.activeSelf != show)
                {
                    link.gameObject.SetActive(show);
                }

                if (!show)
                {
                    continue;
                }

                float t = (float)i / visible * (MassCount - 1);
                int start = Mathf.FloorToInt(t);
                Vector3 a = this._points[start];
                Vector3 b = this._points[start + 1];
                Quaternion tilt = Quaternion.FromToRotation(
                    Vector3.down,
                    b - a
                );
                Quaternion spin = Quaternion.AngleAxis(
                    i * LinkTwist,
                    Vector3.up
                );
                link.SetLocalPositionAndRotation(
                    Vector3.Lerp(a, b, t - start),
                    tilt * spin
                );
            }

            this._hook.localPosition = this._points[^1];
            this.PoseContacts();
        }

        /// <summary>
        /// Updates just one solid capsule per simulated spring.
        /// </summary>
        private void PoseContacts()
        {
            for (int i = 0; i < this._segments.Length; ++i)
            {
                Vector3 a = this._points[i];
                Vector3 b = this._points[i + 1];
                CapsuleCollider shape = this._segments[i];
                Vector3 direction = b - a;
                float height = direction.magnitude;
                if (i == this._segments.Length - 1)
                {
                    float gap = Mathf.Min(height, ChainRadius);
                    b -= direction.normalized * gap;
                    height -= gap;
                }

                shape.height = height;
                shape.transform.SetLocalPositionAndRotation(
                    Vector3.Lerp(
                        a,
                        b,
                        Project.Core.Constants.UnitConstants.Half
                    ),
                    Quaternion.FromToRotation(Vector3.up, direction)
                );
            }
        }
    }
}
