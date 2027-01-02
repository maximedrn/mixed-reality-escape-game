namespace Project.Monster
{
    using UnityEngine;
    using static Project.Core.Configuration.GameConfiguration;
    using static Project.Core.Configuration.SettingId;

    /// <summary>
    /// Uses the same clip phase for acceleration, the aim blend and impact.
    /// </summary>
    internal readonly struct MonsterStrikeTiming
    {
        private readonly float _playback;
        private readonly float _windup;
        private readonly float _peak;
        private readonly float _recovery;
        private readonly float _accelerateFrom;
        private readonly float _recoverAt;
        private readonly float _aimFrom;
        private readonly float _aimUntil;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterStrikeTiming"/>
        /// struct for the next attack.
        /// </summary>
        /// <param name="impact">The authored normalized contact frame.</param>
        internal MonsterStrikeTiming(float impact)
        {
            this.Impact = impact;
            this._playback = Float(Monster_Animation_Playback);
            this._windup = Float(Monster_Animation_Strike_WindupSpeed);
            this._peak = Float(Monster_Animation_Strike_ImpactSpeed);
            this._recovery = Float(Monster_Animation_Strike_RecoverySpeed);
            this._accelerateFrom = Mathf.Min(
                this.Impact,
                Float(Monster_Animation_Strike_AccelerationStart)
            );
            this._recoverAt = Mathf.Max(
                this.Impact,
                Float(Monster_Animation_Strike_RecoveryStart)
            );
            this._aimFrom = Mathf.Min(
                this.Impact,
                Float(Monster_Animation_Contact_StrikeStart)
            );
            this._aimUntil = Mathf.Max(
                this.Impact,
                Float(Monster_Animation_Contact_StrikeEnd)
            );
        }

        /// <summary>Gets the normalized contact frame.</summary>
        internal float Impact { get; }

        /// <summary>Gets the phase at which the arm begins to accelerate.</summary>
        internal float SwingStart => this._accelerateFrom;

        /// <summary>Gets the phase where a blow commits its aim.</summary>
        internal float AimStart => this._aimFrom;

        /// <summary>Scales Animator speed during the blow.</summary>
        /// <param name="phase">The Animator's normalized attack phase.</param>
        /// <returns>The playback speed for the next sample.</returns>
        internal float Speed(float phase)
        {
            if (phase < this.Impact)
            {
                return this._playback
                    * Mathf.SmoothStep(
                        this._windup,
                        this._peak,
                        Mathf.InverseLerp(
                            this._accelerateFrom,
                            this.Impact,
                            phase
                        )
                    );
            }

            return this._playback
                * Mathf.SmoothStep(
                    this._peak,
                    this._recovery,
                    Mathf.InverseLerp(this.Impact, this._recoverAt, phase)
                );
        }

        /// <summary>Blends toward the contact as the swing peaks.</summary>
        /// <param name="phase">The Animator's normalized attack phase.</param>
        /// <param name="grip">Whether to maintain the final hold.</param>
        /// <returns>The correction weight at this frame.</returns>
        internal float AimWeight(float phase, bool grip)
        {
            if (phase < this.Impact)
            {
                return Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(this._aimFrom, this.Impact, phase)
                );
            }

            if (grip)
            {
                return 1f;
            }

            return Mathf.SmoothStep(
                1f,
                0f,
                Mathf.InverseLerp(this.Impact, this._aimUntil, phase)
            );
        }
    }
}
