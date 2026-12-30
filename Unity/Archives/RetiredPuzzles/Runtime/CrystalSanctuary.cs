namespace Project.Puzzles
{
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Puzzles.EscapeMechanicConstants;
    using Random = System.Random;

    /// <summary>
    /// Reflects a real geometric ray across the authored mirrors.
    /// </summary>
    public sealed class CrystalSanctuary : EscapeMechanism
    {
        [SerializeField]
        private Transform _emitter;

        [SerializeField]
        private Transform _receiver;

        [SerializeField]
        private Transform[] _mirrors;

        [SerializeField]
        private PuzzleControl[] _dials;

        [SerializeField]
        private LineRenderer _beam;

        [SerializeField]
        private PuzzleReveal _coffer;

        [SerializeField]
        private float _mirrorHalfWidth;

        [SerializeField]
        private float _receiverRadius;

        private float _heldFor;

        /// <summary>Connects the two end points and visible beam.</summary>
        /// <param name="emitter">The light origin and direction.</param>
        /// <param name="receiver">The target crystal.</param>
        /// <param name="beam">A reusable line for the optical path.</param>
        /// <param name="coffer">The reward hinge.</param>
        public void BindLight(
            Transform emitter,
            Transform receiver,
            LineRenderer beam,
            PuzzleReveal coffer
        )
        {
            this._emitter = emitter;
            this._receiver = receiver;
            this._beam = beam;
            this._coffer = coffer;
        }

        /// <summary>
        /// Bind the actual reflecting surfaces and their handles.
        /// </summary>
        /// <param name="mirrors">The finite mirror planes.</param>
        /// <param name="dials">The hand-operated pivots.</param>
        /// <param name="halfWidth">The useful radius of a mirror.</param>
        /// <param name="receiverRadius">
        /// The useful diameter of the receiver.
        /// </param>
        public void BindMirrors(
            Transform[] mirrors,
            PuzzleControl[] dials,
            float halfWidth,
            float receiverRadius
        )
        {
            this._mirrors = mirrors;
            this._dials = dials;
            this._mirrorHalfWidth = halfWidth;
            this._receiverRadius = receiverRadius;
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this._heldFor = 0f;
            this._coffer.Close();
            foreach (PuzzleControl dial in this._dials)
            {
                dial.ResetControl();
                dial.enabled = true;
            }

            this.Trace();
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            if (this.Solved)
            {
                return;
            }

            this._heldFor = this.Trace() ? this._heldFor + delta : 0f;
            if (this._heldFor >= BeamHold)
            {
                foreach (PuzzleControl dial in this._dials)
                {
                    dial.enabled = false;
                }

                this._coffer.Open();
                this.EarnKey();
            }
        }

        /// <summary>
        /// Traces at most one segment per mirror plus the exit ray.
        /// </summary>
        /// <returns>
        /// Whether the complete reflected path reached the target.
        /// </returns>
        private bool Trace()
        {
            Vector3 origin = this._emitter.position;
            Vector3 direction = this._emitter.forward;
            int visited = 0;
            this._beam.positionCount =
                this._mirrors.Length + UnitConstants.DiameterFactor;
            this._beam.SetPosition(0, origin);
            for (int step = 0; step <= this._mirrors.Length; step++)
            {
                Ray ray = new(origin, direction);
                int mirror = this.FirstMirror(ray, visited, out float distance);
                if (
                    step == this._mirrors.Length
                    && this.HitsReceiver(ray, distance)
                )
                {
                    this.EndBeam(step + 1, this._receiver.position);
                    return true;
                }

                Vector3 point = ray.GetPoint(distance);
                if (mirror < 0)
                {
                    this.EndBeam(step + 1, point);
                    return false;
                }

                this._beam.SetPosition(step + 1, point);
                visited |= 1 << mirror;
                direction = Vector3.Reflect(
                    direction,
                    this._mirrors[mirror].forward
                );
                origin = point + (direction * MirrorEpsilon);
            }

            return false;
        }

        /// <summary>
        /// Finds the first valid hit on an unvisited finite mirror.
        /// </summary>
        /// <param name="ray">The current segment.</param>
        /// <param name="visited">A bit per visited mirror.</param>
        /// <param name="distance">The length to the hit or beam limit.</param>
        /// <returns>The hit mirror, or a negative index.</returns>
        private int FirstMirror(Ray ray, int visited, out float distance)
        {
            int best = -1;
            distance = BeamReach;
            for (int i = 0; i < this._mirrors.Length; i++)
            {
                if ((visited & (1 << i)) != 0)
                {
                    continue;
                }

                Transform mirror = this._mirrors[i];
                Plane plane = new(mirror.forward, mirror.position);
                if (
                    plane.Raycast(ray, out float hit)
                    && hit < distance
                    && Vector3.Distance(mirror.position, ray.GetPoint(hit))
                        < this._mirrorHalfWidth
                )
                {
                    distance = hit;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Checks whether the crystal lies on the final ray.</summary>
        /// <param name="ray">The reflected segment.</param>
        /// <param name="maximum">Where the segment must stop.</param>
        /// <returns>Whether the beam intersects the receiver.</returns>
        private bool HitsReceiver(Ray ray, float maximum)
        {
            float along = Vector3.Dot(
                this._receiver.position - ray.origin,
                ray.direction
            );
            return along > 0f
                && along < maximum
                && Vector3.Distance(
                    ray.GetPoint(along),
                    this._receiver.position
                ) <= this._receiverRadius;
        }

        /// <summary>Trims the visual to the last useful segment.</summary>
        /// <param name="index">The final line position.</param>
        /// <param name="point">The endpoint in world space.</param>
        private void EndBeam(int index, Vector3 point)
        {
            this._beam.positionCount = index + 1;
            this._beam.SetPosition(index, point);
        }
    }
}
