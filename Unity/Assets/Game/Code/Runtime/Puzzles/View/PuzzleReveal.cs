namespace Project.Puzzles
{
    using Project.Interactions;
    using UnityEngine;

    /// <summary>Opens a lid or door around its authored hinge.</summary>
    public sealed class PuzzleReveal : MonoBehaviour
    {
        [SerializeField]
        private Vector3 _axis;

        [SerializeField]
        private float _angle;

        [SerializeField]
        private float _degreesPerSecond;

        [SerializeField]
        private Vector3 _slide;

        [SerializeField]
        private float _metersPerSecond;

        private Quaternion _closed;
        private Quaternion _goal;
        private Vector3 _origin;
        private Vector3 _goalPosition;
        private bool _opening;

        /// <summary>
        /// Gets a value indicating whether the compartment is open.
        /// </summary>
        public bool IsOpen =>
            this._opening
            && this.transform.localPosition == this._goalPosition
            && Quaternion.Angle(this.transform.localRotation, this._goal) <= 0f;

        /// <summary>Sets the direction and travel of the hinge.</summary>
        /// <param name="axis">The hinge axis in the parent frame.</param>
        /// <param name="angle">The signed opening angle.</param>
        /// <param name="speed">
        /// The rotation speed in degrees per second.
        /// </param>
        public void Bind(Vector3 axis, float angle, float speed)
        {
            this._axis = axis;
            this._angle = angle;
            this._degreesPerSecond = speed;
        }

        /// <summary>Sets the travel of a compartment on desk slides.</summary>
        /// <param name="offset">
        /// The position change in the parent frame.
        /// </param>
        /// <param name="speed">The opening speed in meters per second.</param>
        public void BindSlide(Vector3 offset, float speed)
        {
            this._slide = offset;
            this._metersPerSecond = speed;
        }

        /// <summary>Starts opening at the next presentation update.</summary>
        public void Open()
        {
            if (!this._opening)
            {
                InteractionAudio.Play(WorldCue.Open, this.transform.position);
            }

            this._opening = true;
            this._goalPosition = this._origin + this._slide;
            this._goal =
                Quaternion.AngleAxis(this._angle, this._axis) * this._closed;
        }

        /// <summary>Restores the hinge to its authored closed pose.</summary>
        public void Close()
        {
            this._goal = this._closed;
            this._opening = false;
            this._goalPosition = this._origin;
            this.transform.localPosition = this._origin;
            this.transform.localRotation = this._closed;
        }

        /// <summary>Captures the closed pose of the part.</summary>
        private void Awake()
        {
            this._closed = this.transform.localRotation;
            this._goal = this._closed;
            this._origin = this.transform.localPosition;
            this._goalPosition = this._origin;
        }

        /// <summary>
        /// Uses the visual clock so the exit can open on victory.
        /// </summary>
        private void Update()
        {
            Vector3 position = this.transform.localPosition;
            if (position != this._goalPosition)
            {
                this.transform.localPosition = Vector3.MoveTowards(
                    position,
                    this._goalPosition,
                    this._metersPerSecond * Time.unscaledDeltaTime
                );
            }

            Quaternion pose = this.transform.localRotation;
            if (Quaternion.Angle(pose, this._goal) > 0f)
            {
                this.transform.localRotation = Quaternion.RotateTowards(
                    pose,
                    this._goal,
                    this._degreesPerSecond * Time.unscaledDeltaTime
                );
            }
        }
    }
}
