namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>A selected escape mechanism with one physical reward.</summary>
    public abstract class EscapeMechanism : MonoBehaviour
    {
        [SerializeField]
        private PuzzlePiece _key;

        [SerializeField]
        private TextId _title;

        [SerializeField]
        private TextId _instructions;

        /// <summary>Gets the reward that can be carried to the exit.</summary>
        public PuzzlePiece Key => this._key;

        /// <summary>
        /// Gets a value indicating whether the reward is earned.
        /// </summary>
        public bool Solved { get; private set; }

        /// <summary>Gets the heading in the portable grimoire.</summary>
        public string Title => GameConfiguration.Text(this._title);

        /// <summary>
        /// Gets the title key used by the illustration.
        /// </summary>
        public TextId Folio => this._title;

        /// <summary>
        /// Gets the clue and instructions for the current attempt.
        /// </summary>
        public string Instructions =>
            GameConfiguration.Text(this._instructions);

        /// <summary>Gets the clues generated for the current attempt.</summary>
        public virtual string JournalClues => string.Empty;

        /// <summary>Assigns the authored reward and grimoire labels.</summary>
        /// <param name="key">The physical key this station reveals.</param>
        /// <param name="title">The name as shown in the journal.</param>
        /// <param name="instructions">The starting instructions.</param>
        public void BindReward(
            PuzzlePiece key,
            TextId title,
            TextId instructions
        )
        {
            this._key = key;
            this._title = title;
            this._instructions = instructions;
            this.HideReward();
        }

        /// <summary>
        /// Starts a completely fresh version of the mechanism.
        /// </summary>
        /// <param name="random">
        /// The random state for the current session.
        /// </param>
        public void ResetRun(Random random)
        {
            this.Solved = false;
            this._key.LocateAtHome();
            this.HideReward();
            this.ResetMechanism(random);
        }

        /// <summary>
        /// Updates the mechanic and keeps its reward retrievable.
        /// </summary>
        /// <param name="player">The tracked headset or PC camera.</param>
        /// <param name="delta">Time in the active game.</param>
        public void Tick(Transform player, float delta)
        {
            this._key.Recover();
            this.Advance(player, delta);
        }

        /// <summary>
        /// Applies the session's pause or recalibration state.
        /// </summary>
        /// <param name="playing">
        /// Whether the mechanism may accept actions.
        /// </param>
        public virtual void SetPlaying(bool playing)
        {
            // Only mechanisms with suspended simulation need this signal.
        }

        /// <summary>
        /// Keeps the key unavailable before solving the puzzle.
        /// </summary>
        internal void HideReward()
        {
            if (this._key)
            {
                this._key.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Clears mechanism-specific state and picks a new variant.
        /// </summary>
        /// <param name="random">The run's seeded generator.</param>
        protected abstract void ResetMechanism(Random random);

        /// <summary>
        /// Processes the station's ongoing physical interaction.
        /// </summary>
        /// <param name="player">The current tracked viewpoint.</param>
        /// <param name="delta">Elapsed active time.</param>
        protected abstract void Advance(Transform player, float delta);

        /// <summary>
        /// Exposes the reward once and leaves it physically available.
        /// </summary>
        /// <param name="marker">
        /// An optional selected location in the room.
        /// </param>
        protected void EarnKey(Transform marker = null)
        {
            if (!this.Solved)
            {
                this.Solved = true;
                this._key.gameObject.SetActive(true);
                if (marker)
                {
                    this._key.LocateAtMarker(marker);
                }
                else
                {
                    this._key.LocateAtHome();
                }

                this._key.Body.useGravity = true;
                this._key.ReleaseFromSocket(Vector3.zero);
            }
        }
    }
}
