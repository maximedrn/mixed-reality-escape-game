namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>
    /// Positional recorded movement and vocal sounds, independent of the
    /// animation clips.
    /// </summary>
    public sealed class MonsterSounds : MonoBehaviour
    {
        [SerializeField]
        private AudioSource _footsteps;

        [SerializeField]
        private AudioSource _voice;

        [SerializeField]
        private AudioClip[] _footstepClips;

        [SerializeField]
        private AudioClip _breathingClip;

        [SerializeField]
        private AudioClip _alertClip;

        [SerializeField]
        private AudioClip[] _attackClips;
        private float _walked = MonsterSoundsConstants.WalkedWalked;
        private int _stepIndex;
        private int _attackIndex;

        private bool _heavy = true;
        private bool _paused;

        /// <summary>
        /// Assigns the dependencies and settings used by the monster sounds.
        /// </summary>
        /// <param name="stepSource">The step source.</param>
        /// <param name="voiceSource">The voice source.</param>
        /// <param name="steps">The steps.</param>
        /// <param name="breathing">The breathing.</param>
        /// <param name="alert">The alert.</param>
        /// <param name="attacks">The attacks.</param>
        public void Configure(
            AudioSource stepSource,
            AudioSource voiceSource,
            AudioClip[] steps,
            AudioClip breathing,
            AudioClip alert,
            AudioClip[] attacks
        )
        {
            this._footsteps = stepSource;
            this._voice = voiceSource;
            this._footstepClips = steps;
            this._breathingClip = breathing;
            this._alertClip = alert;
            this._attackClips = attacks;
        }

        /// <summary>Advances the monster sounds by one update.</summary>
        /// <param name="speed">The speed.</param>
        /// <param name="dt">The elapsed time in seconds.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool Tick(float speed, float dt)
        {
            if (
                speed
                < GameConfiguration.Float(SettingId.Monster_Sound_MinWalkSpeed)
            )
            {
                return false;
            }

            this._walked += speed * dt;
            if (
                this._walked
                < GameConfiguration.Float(SettingId.Monster_Sound_StepDistance)
            )
            {
                return false;
            }

            this._walked -= GameConfiguration.Float(
                SettingId.Monster_Sound_StepAdvance
            );
            this._heavy = !this._heavy;
            if (this._footsteps && this._footstepClips is { Length: > 0 })
            {
                this._footsteps.pitch = this._heavy switch
                {
                    true => GameConfiguration.Float(
                        SettingId.Monster_Sound_HeavyPitch
                    ),
                    false => GameConfiguration.Float(
                        SettingId.Monster_Sound_LightPitch
                    ),
                };
                this._footsteps.PlayOneShot(
                    this._footstepClips[this._stepIndex],
                    this._heavy switch
                    {
                        true => 1f,
                        false => GameConfiguration.Float(
                            SettingId.Monster_Sound_LightVolume
                        ),
                    }
                );
                this._stepIndex =
                    (this._stepIndex + 1) % this._footstepClips.Length;
            }

            return true;
        }

        /// <summary>Computes action.</summary>
        /// <param name="clip">The clip.</param>
        public void Action(string clip)
        {
            if (!this._voice)
            {
                return;
            }

            if (clip == MonsterSoundsConstants.Alert && this._alertClip)
            {
                this._voice.PlayOneShot(
                    this._alertClip,
                    GameConfiguration.Float(SettingId.Monster_Sound_AlertVolume)
                );
            }

            if (
                MonsterAnimationConstants.IsStrike(clip)
                && this._attackClips is { Length: > 0 }
            )
            {
                this._voice.PlayOneShot(
                    this._attackClips[this._attackIndex],
                    1f
                );
                this._attackIndex =
                    (this._attackIndex + 1) % this._attackClips.Length;
            }
        }

        /// <summary>Sets paused.</summary>
        /// <param name="paused">Whether the session is paused.</param>
        public void SetPaused(bool paused)
        {
            this._paused = paused;
            if (this._footsteps)
            {
                if (paused)
                {
                    this._footsteps.Pause();
                }
                else
                {
                    this._footsteps.UnPause();
                }
            }

            if (this._voice)
            {
                if (paused)
                {
                    this._voice.Pause();
                }
                else
                {
                    this._voice.UnPause();
                    if (
                        this.isActiveAndEnabled
                        && !this._voice.isPlaying
                        && this._breathingClip
                    )
                    {
                        this.StartBreathing();
                    }
                }
            }
        }

        /// <summary>
        /// Registers the component with its runtime dependencies.
        /// </summary>
        private void OnEnable() => this.StartBreathing();

        /// <summary>Starts breathing.</summary>
        private void StartBreathing()
        {
            if (!this._voice || !this._breathingClip || this._paused)
            {
                return;
            }

            this._voice.clip = this._breathingClip;
            this._voice.loop = true;
            this._voice.Play();
        }
    }
}
