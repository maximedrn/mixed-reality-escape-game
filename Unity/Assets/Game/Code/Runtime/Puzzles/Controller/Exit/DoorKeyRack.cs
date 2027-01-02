namespace Project.Puzzles
{
    using System;
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Owns lock reservations and their physical insertions.</summary>
    internal sealed class DoorKeyRack
    {
        private readonly Transform[] _slots;
        private readonly bool[] _occupied;
        private readonly bool[] _reservedKeys;
        private readonly DoorKeyInsertion[] _insertions;

        /// <summary>
        /// Initializes a new instance of the <see cref="DoorKeyRack"/>
        /// class.
        /// </summary>
        /// <param name="slots">The final seats across the door.</param>
        internal DoorKeyRack(Transform[] slots)
        {
            this._slots = slots;
            this._occupied = new bool[slots.Length];
            this._reservedKeys = new bool[slots.Length];
            this._insertions = new DoorKeyInsertion[slots.Length];
        }

        /// <summary>Gets the number of lock slots.</summary>
        internal int Count => this._slots.Length;

        /// <summary>Releases all previous run reservations.</summary>
        internal void Reset()
        {
            Array.Clear(this._occupied, 0, this.Count);
            Array.Clear(this._reservedKeys, 0, this.Count);
            Array.Clear(this._insertions, 0, this.Count);
        }

        /// <summary>Checks whether the lock and key are available.</summary>
        /// <param name="index">The puzzle that awarded the key.</param>
        /// <param name="slot">The lock selected by the hand.</param>
        /// <returns>Whether the insertion can be reserved.</returns>
        internal bool CanInsert(int index, int slot) =>
            !this._reservedKeys[index] && !this._occupied[slot];

        /// <summary>Reserves the key and lock for insertion.</summary>
        /// <param name="key">The key handed off by a player or physics.</param>
        /// <param name="index">The puzzle that awarded the key.</param>
        /// <param name="slot">The destination lock.</param>
        /// <param name="assisted">Whether the key starts in the hand.</param>
        internal void Reserve(
            PuzzlePiece key,
            int index,
            int slot,
            bool assisted
        )
        {
            if (!this.CanInsert(index, slot))
            {
                return;
            }

            this._occupied[slot] = true;
            this._reservedKeys[index] = true;
            this._insertions[slot] = new DoorKeyInsertion(
                key,
                this._slots[slot],
                index,
                assisted
            );
        }

        /// <summary>Draws a released key into the closest free lock.</summary>
        /// <param name="key">The station's physical key.</param>
        /// <param name="index">Its owner in this run.</param>
        internal void TryInsert(PuzzlePiece key, int index)
        {
            if (this._reservedKeys[index] || !key.IsSettled)
            {
                return;
            }

            Vector3 position = key.Body.position;
            float reach = GameConfiguration.Float(
                SettingId.Puzzle_SnapDistance
            );
            float reachSquared = reach * reach;
            int best = -1;
            float closest = float.PositiveInfinity;
            for (int slot = 0; slot < this._slots.Length; slot++)
            {
                if (this._occupied[slot])
                {
                    continue;
                }

                float gap = (
                    position - this._slots[slot].position
                ).sqrMagnitude;
                if (gap <= reachSquared && gap < closest)
                {
                    best = slot;
                    closest = gap;
                }
            }

            if (best >= 0)
            {
                this.Reserve(key, index, best, assisted: false);
            }
        }

        /// <summary>
        /// Advances the slot and reports a completed insertion.
        /// </summary>
        /// <param name="slot">The current lock slot.</param>
        /// <param name="delta">Time elapsed during active gameplay.</param>
        /// <param name="station">The puzzle credited for the key.</param>
        /// <returns>Whether the insertion reached its final pose.</returns>
        internal bool TryFinish(int slot, float delta, out int station)
        {
            DoorKeyInsertion insertion = this._insertions[slot];
            station = default;
            if (insertion == null || !insertion.Advance(delta))
            {
                return false;
            }

            station = insertion.Station;
            this._insertions[slot] = null;
            return true;
        }
    }
}
