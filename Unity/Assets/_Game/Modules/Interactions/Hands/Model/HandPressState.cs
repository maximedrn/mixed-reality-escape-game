namespace Project.Interactions
{
    /// <summary>
    /// Accepts one stable press per gesture and cancels on tracking loss.
    /// </summary>
    public sealed class HandPressState
    {
        private bool _armed;
        private int _target;
        private float _since;

        /// <summary>Updates the press state for a hand.</summary>
        /// <param name="tracked">Whether the skeleton is reliable.</param>
        /// <param name="pressed">Whether the gesture is held.</param>
        /// <param name="target">The current target, or zero.</param>
        /// <param name="now">Unscaled time in seconds.</param>
        /// <param name="hold">Minimum stable duration in seconds.</param>
        /// <returns>Whether a new press should be delivered.</returns>
        public bool Advance(
            bool tracked,
            bool pressed,
            int target,
            float now,
            float hold
        )
        {
            if (!tracked)
            {
                this._armed = false;
                this._target = 0;
                return false;
            }

            if (!pressed)
            {
                this._armed = true;
                this._target = 0;
                return false;
            }

            if (!this._armed || target == 0)
            {
                // A gesture begun outside a target must be released first.
                this._armed = false;
                return false;
            }

            if (this._target != target)
            {
                this._target = target;
                this._since = now;
            }

            if (now - this._since < hold)
            {
                return false;
            }

            this._armed = false;
            return true;
        }
    }
}
