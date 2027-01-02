namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>
    /// Aligns a released key outside the plate, then slides it into the bore.
    /// </summary>
    internal sealed class DoorKeyInsertion
    {
        private readonly PuzzlePiece _key;
        private readonly Transform _seat;
        private readonly Vector3 _start;
        private readonly Quaternion _rotation;
        private readonly float _alignTime;
        private float _elapsed;

        /// <summary>
        /// Initializes a new instance of the <see cref="DoorKeyInsertion"/>
        /// class and reserves the released key.
        /// </summary>
        /// <param name="key">The released physical object.</param>
        /// <param name="seat">
        /// The final position and rotation of the key.
        /// </param>
        /// <param name="station">Original puzzle that awarded the key.</param>
        /// <param name="assisted">Whether the key starts in the hand.</param>
        internal DoorKeyInsertion(
            PuzzlePiece key,
            Transform seat,
            int station,
            bool assisted
        )
        {
            this._key = key;
            this._seat = seat;
            this.Station = station;
            this._start = seat.InverseTransformPoint(key.Body.position);
            this._rotation =
                Quaternion.Inverse(seat.rotation) * key.Body.rotation;
            this._alignTime = EscapeMechanicConstants.KeyAlignDuration;
            if (assisted)
            {
                Vector3 approach = seat.TransformPoint(
                    Vector3.back * EscapeMechanicConstants.KeyApproach
                );
                float speed = GameConfiguration.Float(
                    SettingId.Ui_Hands_LaserReelSpeed
                );
                this._alignTime = Mathf.Max(
                    this._alignTime,
                    Vector3.Distance(key.Body.position, approach) / speed
                );
            }

            key.transform.SetParent(seat.parent, true);
            key.Dock(key.Body.position, key.Body.rotation);
        }

        /// <summary>Gets the station credited for this insertion.</summary>
        internal int Station { get; }

        /// <summary>
        /// Moves the already claimed key along the keyhole axis.
        /// </summary>
        /// <param name="delta">Time elapsed during active gameplay.</param>
        /// <returns>Whether the key has reached its final pose.</returns>
        internal bool Advance(float delta)
        {
            this._elapsed += delta;
            float align = this._alignTime;
            float glide = EscapeMechanicConstants.KeyGlideDuration;
            float face = EscapeMechanicConstants.KeyApproach;
            float time = Mathf.SmoothStep(0f, 1f, this._elapsed / align);
            Vector3 from = Vector3.back * face;
            float slide = Mathf.SmoothStep(
                0f,
                1f,
                (this._elapsed - align) / glide
            );
            Vector3 local =
                this._elapsed <= align
                    ? Vector3.Lerp(this._start, from, time)
                    : Vector3.Lerp(from, Vector3.zero, slide);
            this._key.Body.position = this._seat.TransformPoint(local);
            this._key.Body.rotation =
                this._seat.rotation
                * Quaternion.Slerp(this._rotation, Quaternion.identity, time);
            return this._elapsed >= align + glide;
        }
    }
}
