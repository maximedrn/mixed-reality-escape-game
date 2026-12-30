namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>
    /// A ceiling chain that opens one randomized distant hatch.
    /// </summary>
    public sealed class CounterweightChain : EscapeMechanism
    {
        [SerializeField]
        private SpringChainMotion _chain;

        [SerializeField]
        private Transform _hook;

        [SerializeField]
        private Transform[] _hideouts;

        [SerializeField]
        private PuzzleReveal[] _hatches;

        [SerializeField]
        private Transform[] _drops;

        [SerializeField]
        private PuzzlePiece _weight;

        [SerializeField]
        private PuzzleControl _pull;

        private float _travel;
        private int _hatch;
        private bool _attached;

        /// <summary>
        /// Assigns the moving chain and its grabbable counterweight.
        /// </summary>
        /// <param name="chain">The hanging links under the pulley.</param>
        /// <param name="hook">The position on the bottom link.</param>
        /// <param name="weight">The weight that pulls the pulley down.</param>
        /// <param name="pull">The hand-operated link at the hook.</param>
        /// <param name="hideouts">
        /// Accessible hiding places for the weight.
        /// </param>
        public void BindChain(
            SpringChainMotion chain,
            Transform hook,
            PuzzlePiece weight,
            PuzzleControl pull,
            Transform[] hideouts
        )
        {
            this._chain = chain;
            this._hook = hook;
            this._weight = weight;
            this._pull = pull;
            this._hideouts = hideouts;
        }

        /// <summary>
        /// Registers the random unlocked hatch and reward locations.
        /// </summary>
        /// <param name="hatches">The hinged hidden compartments.</param>
        /// <param name="drops">The matching key spawn points.</param>
        public void BindHatches(PuzzleReveal[] hatches, Transform[] drops)
        {
            this._hatches = hatches;
            this._drops = drops;
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this._pull.enabled = true;
            this._pull.ResetControl();
            this._chain.ResetShape();
            this._weight.LocateAtMarker(
                this._hideouts[random.Next(this._hideouts.Length)]
            );
            this._travel = 0f;
            this._attached = false;
            this._hatch = random.Next(this._hatches.Length);
            foreach (PuzzleReveal hatch in this._hatches)
            {
                hatch.Close();
            }
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            if (this.Solved)
            {
                this._chain.Step(delta, this._travel, null);
                return;
            }

            if (!this._attached)
            {
                this._weight.Recover();
                this._attached = this._weight.Fits(this._hook);
                if (this._attached)
                {
                    this._pull.enabled = false;
                    this._weight.transform.SetParent(this._hook, true);
                    this._weight.Dock(this._hook);
                    InteractionAudio.Play(WorldCue.Metal, this._hook.position);
                }
            }

            if (this._attached)
            {
                this.Descend(delta);
            }
            else
            {
                Vector3? hand = this._pull.Held ? this._pull.Grip : null;
                this._chain.Step(delta, 0f, hand);
            }
        }

        /// <summary>
        /// Lowers the chain and raises a semantic room noise.
        /// </summary>
        /// <param name="delta">Active time since the last frame.</param>
        private void Descend(float delta)
        {
            float end = GameConfiguration.Float(SettingId.Escape_ChainTravel);
            this._travel = Mathf.MoveTowards(
                this._travel,
                end,
                GameConfiguration.Float(SettingId.Escape_ChainSpeed) * delta
            );
            this._chain.Step(delta, this._travel, null);
            if (this._travel >= end)
            {
                this.OpenHatch();
            }
        }

        /// <summary>
        /// Opens the selected hatch and drops the key below it.
        /// </summary>
        private void OpenHatch()
        {
            this._hatches[this._hatch].Open();
            Transform drop = this._drops[this._hatch];

            PhysicalItemEvents.Publish(
                new NoiseEvent(
                    drop.position,
                    GameConfiguration.Float(SettingId.Escape_ChainNoise),
                    NoiseKind.ItemCollision,
                    this.gameObject
                )
            );
            this.EarnKey(drop);
        }
    }
}
