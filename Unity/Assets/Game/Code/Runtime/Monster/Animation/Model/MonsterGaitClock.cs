namespace Project.Monster
{
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Core.Configuration.GameConfiguration;
    using static Project.Core.Configuration.SettingId;

    /// <summary>Tracks measured foot contacts in the gait clips.</summary>
    internal struct MonsterGaitClock
    {
        private float _plant;
        private float _drag;
        private float _period;
        private float _previous;

        /// <summary>Loads the contact marks for an animation.</summary>
        /// <param name="clip">The animation entering playback.</param>
        internal void Begin(string clip)
        {
            this._previous = 0f;
            (this._plant, this._drag, this._period) = clip switch
            {
                MonsterAnimationConstants.LimpWalk => (
                    Float(Monster_Sound_Gait_LoopPlant),
                    Float(Monster_Sound_Gait_LoopDrag),
                    .5f
                ),
                MonsterAnimationConstants.WalkStart
                or MonsterAnimationConstants.WalkStop => (
                    Float(Monster_Sound_Gait_TransitionPlant),
                    Float(Monster_Sound_Gait_TransitionDrag),
                    0f
                ),
                MonsterContactConstants.Pass => (
                    Float(Monster_Sound_Gait_DoorPlant),
                    Float(Monster_Sound_Gait_DoorDrag),
                    1f
                ),
                _ => default,
            };
        }

        /// <summary>Reports contacts crossed in the latest sample.</summary>
        /// <param name="phase">Unwrapped normalized playback time.</param>
        /// <returns>The left plant and right scuff flags.</returns>
        internal (bool Plant, bool Drag) Advance(float phase)
        {
            if (this._plant <= 0f || phase < 0f)
            {
                return default;
            }

            float previous = phase < this._previous ? phase : this._previous;
            this._previous = phase;
            return (
                this.Crossed(previous, phase, this._plant),
                this.Crossed(previous, phase, this._drag)
            );
        }

        /// <summary>Detects a contact, including across loop wraps.</summary>
        /// <param name="previous">Previous valid phase.</param>
        /// <param name="phase">Current valid phase.</param>
        /// <param name="mark">Authored contact in the clip.</param>
        /// <returns>Whether the contact occurred during the interval.</returns>
        private readonly bool Crossed(
            float previous,
            float phase,
            float mark
        ) =>
            this._period > 0f
                ? Mathf.Floor((phase - mark) / this._period)
                    > Mathf.Floor((previous - mark) / this._period)
                : previous < mark && phase >= mark;
    }
}
