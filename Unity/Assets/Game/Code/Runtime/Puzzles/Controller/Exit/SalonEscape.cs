namespace Project.Puzzles
{
    using System;
    using Project.Core.Configuration;
    using Project.Interactions;
    using TMPro;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>
    /// Owns the installed mechanisms and keyed exit.
    /// </summary>
    public sealed class SalonEscape : MonoBehaviour
    {
        [SerializeField]
        private EscapeMechanism[] _stations;

        [SerializeField]
        private PuzzleControl _handle;

        [SerializeField]
        private PuzzleReveal _door;

        [SerializeField]
        private TMP_Text _lockLabel;

        [SerializeField]
        private Transform[] _slots;

        private SalonProgress _progress;
        private DoorKeyRack _keyRack;
        private Transform _player;
        private bool _playing;

        /// <summary>
        /// Raised after a key is earned or mounted in the door.
        /// </summary>
        public event Action WhenProgressChanged;

        /// <summary>Raised when the player opens the unlocked exit.</summary>
        public event Action WhenEscaped;

        /// <summary>Gets the number of completed stations.</summary>
        public int Solved => this._progress?.Solved ?? 0;

        /// <summary>Gets the number of keys required by the exit.</summary>
        public int Total => this._stations.Length;

        /// <summary>Gets the HUD objective for the current escape.</summary>
        public string Objective =>
            (this._progress?.ExitUnlocked == true) switch
            {
                true => GameConfiguration.Text(TextId.Escape_OpenExit),
                false => GameConfiguration.Format(
                    TextId.Escape_Objective,
                    this._progress?.Inserted ?? 0,
                    this.Total
                ),
            };

        /// <summary>Returns the current run's entry for a puzzle.</summary>
        /// <param name="page">The index in the grimoire.</param>
        /// <returns>The published puzzle for the selected page.</returns>
        public EscapeMechanism JournalEntry(int page) => this._stations[page];

        /// <summary>Registers the final only-once exit action.</summary>
        /// <param name="stations">
        /// The selected, physically installed puzzles.
        /// </param>
        /// <param name="handle">The final physical action.</param>
        /// <param name="door">The exit's hinged panel.</param>
        /// <param name="label">The localized door inscription.</param>
        /// <param name="slots">
        /// Visible keyholes ordered across the door.
        /// </param>
        public void Bind(
            EscapeMechanism[] stations,
            PuzzleControl handle,
            PuzzleReveal door,
            TMP_Text label,
            Transform[] slots
        )
        {
            this._stations = stations;
            this._handle = handle;
            this._door = door;
            this._lockLabel = label;
            this._slots = slots;
        }

        /// <summary>
        /// Clears the previous run and closes the keyed exit.
        /// </summary>
        public void ResetEscape() => this.ResetEscape(new Random());

        /// <summary>Starts a reproducible run for the benchmark.</summary>
        /// <param name="seed">The puzzle random seed.</param>
        public void ResetEscape(int seed) => this.ResetEscape(new Random(seed));

        /// <summary>Updates the live headset or PC viewpoint.</summary>
        /// <param name="player">The current player eye transform.</param>
        public void SetPlayer(Transform player) => this._player = player;

        /// <summary>Checks whether this key can enter a free lock.</summary>
        /// <param name="body">The body currently held in one hand.</param>
        /// <param name="slot">The selected lock.</param>
        /// <returns>Whether the held key can be inserted.</returns>
        internal bool CanAimKey(Rigidbody body, int slot) =>
            this.TryFindKey(body, slot, out _);

        /// <summary>Claims the selected lock for the aimed key.</summary>
        /// <param name="body">The key released by the hand.</param>
        /// <param name="slot">The lock confirmed by the pinch.</param>
        internal void InsertAimedKey(Rigidbody body, int slot)
        {
            if (this.TryFindKey(body, slot, out int index))
            {
                this._keyRack.Reserve(
                    this._stations[index].Key,
                    index,
                    slot,
                    assisted: true
                );
            }
        }

        private bool TryFindKey(Rigidbody body, int slot, out int index)
        {
            index = default;
            if (!this._playing || !body)
            {
                return false;
            }

            for (int i = 0; i < this._stations.Length; i++)
            {
                EscapeMechanism station = this._stations[i];
                if (
                    station.Solved
                    && station.Key.Body == body
                    && this._keyRack.CanInsert(i, slot)
                )
                {
                    index = i;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Enables interactions only while the session is live.
        /// </summary>
        /// <param name="playing">Whether active gameplay is permitted.</param>
        public void SetPlaying(bool playing)
        {
            this._playing = playing;
            foreach (EscapeMechanism station in this._stations)
            {
                station.SetPlaying(playing);
            }

            this._handle.enabled = this._playing && this._progress.ExitUnlocked;
        }

        /// <summary>
        /// Hides keys baked into earlier versions of the room.
        /// </summary>
        private void Awake()
        {
            foreach (
                EscapeMechanism station in this._stations
                    ?? Array.Empty<EscapeMechanism>()
            )
            {
                station.HideReward();
            }

            if (this._lockLabel)
            {
                this._lockLabel.text = this.Objective;
            }
        }

        /// <summary>Starts another run with the chosen random source.</summary>
        /// <param name="random">The source shared by all stations.</param>
        private void ResetEscape(Random random)
        {
            this._progress ??= new SalonProgress(this.Total);
            this._keyRack ??= new DoorKeyRack(this._slots);
            this._keyRack.Reset();
            this._progress.Reset();
            this._handle.ResetControl();
            this._door.Close();
            foreach (EscapeMechanism station in this._stations)
            {
                station.ResetRun(random);
            }

            this.SetPlaying(false);
            this.PaintExit();
        }

        /// <summary>
        /// Applies physical actions after the hand observations.
        /// </summary>
        private void LateUpdate()
        {
            if (!this._playing)
            {
                return;
            }

            for (int i = 0; i < this._stations.Length; i++)
            {
                EscapeMechanism station = this._stations[i];
                station.Tick(this._player, Time.deltaTime);
                if (!station.Solved)
                {
                    continue;
                }

                if (this._progress.Earn(i))
                {
                    this.WhenProgressChanged?.Invoke();
                }

                this._keyRack.TryInsert(station.Key, i);
            }

            this.TickInsertions(Time.deltaTime);
            if (
                this._handle.enabled
                && this._handle.ReachedEnd()
                && this._progress.OpenExit()
            )
            {
                this._door.Open();
                this.SetPlaying(false);
                this.WhenEscaped?.Invoke();
            }
        }

        /// <summary>
        /// Counts keys only once they have fully entered a lock.
        /// </summary>
        /// <param name="delta">Time since the previous visual update.</param>
        private void TickInsertions(float delta)
        {
            for (int i = 0; i < this._keyRack.Count; ++i)
            {
                if (
                    this._keyRack.TryFinish(i, delta, out int station)
                    && this._progress.Insert(station)
                )
                {
                    InteractionAudio.Play(
                        WorldCue.Latch,
                        this._slots[i].position
                    );
                    this.PaintExit();
                    this.WhenProgressChanged?.Invoke();
                }
            }
        }

        /// <summary>
        /// Refreshes the active keyhole and the lock's inscription.
        /// </summary>
        private void PaintExit()
        {
            this._handle.enabled = this._playing && this._progress.ExitUnlocked;
            this._lockLabel.text = this.Objective;
        }
    }
}
