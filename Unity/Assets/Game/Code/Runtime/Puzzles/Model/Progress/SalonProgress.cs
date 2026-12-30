namespace Project.Puzzles
{
    using System;

    /// <summary>
    /// Tracks earned and deposited keys for one selected layout.
    /// </summary>
    public sealed class SalonProgress
    {
        private readonly bool[] _earned;
        private readonly bool[] _inserted;

        /// <summary>
        /// Initializes a new instance of the <see cref="SalonProgress"/> class.
        /// </summary>
        /// <param name="count">Number of installed mechanisms.</param>
        public SalonProgress(int count)
        {
            this._earned = new bool[count];
            this._inserted = new bool[count];
        }

        /// <summary>Gets the number of earned keys.</summary>
        public int Solved { get; private set; }

        /// <summary>Gets the number of keys on the door.</summary>
        public int Inserted { get; private set; }

        /// <summary>Gets the number of required keys for this layout.</summary>
        public int Total => this._earned.Length;

        /// <summary>
        /// Gets a value indicating whether the exit is unlocked.
        /// </summary>
        public bool ExitUnlocked =>
            this.Total > 0 && this.Inserted == this.Total;

        /// <summary>
        /// Gets a value indicating whether the player escaped.
        /// </summary>
        public bool Exited { get; private set; }

        /// <summary>Awards a key once when its condition was met.</summary>
        /// <param name="index">Index of its installed puzzle.</param>
        /// <returns>Whether completion changed the run.</returns>
        public bool Earn(int index)
        {
            if (this._earned[index])
            {
                return false;
            }

            this._earned[index] = true;
            this.Solved++;
            return true;
        }

        /// <summary>Deposits a previously earned key only once.</summary>
        /// <param name="index">Index of the key's matching puzzle.</param>
        /// <returns>Whether the insertion counted.</returns>
        public bool Insert(int index)
        {
            if (!this._earned[index] || this._inserted[index])
            {
                return false;
            }

            this._inserted[index] = true;
            this.Inserted++;
            return true;
        }

        /// <summary>
        /// Consumes the separate action on the unlocked door.
        /// </summary>
        /// <returns>Whether the action completes the escape.</returns>
        public bool OpenExit()
        {
            if (!this.ExitUnlocked || this.Exited)
            {
                return false;
            }

            this.Exited = true;
            return true;
        }

        /// <summary>
        /// Restores the selected layout to its initial state.
        /// </summary>
        public void Reset()
        {
            Array.Clear(this._earned, 0, this.Total);
            Array.Clear(this._inserted, 0, this.Total);
            this.Solved = 0;
            this.Inserted = 0;
            this.Exited = false;
        }
    }
}
