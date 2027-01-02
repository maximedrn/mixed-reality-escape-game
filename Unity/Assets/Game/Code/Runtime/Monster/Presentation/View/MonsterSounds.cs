namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Plays positional footsteps, breaths and attack cues.</summary>
    public sealed partial class MonsterSounds : MonoBehaviour
    {
        [SerializeField]
        private AudioSource _footsteps;

        [SerializeField]
        private AudioSource _voice;

        [SerializeField]
        private AudioSource _breath;

        [SerializeField]
        private AudioClip[] _footstepClips;

        [SerializeField]
        private AudioClip[] _heavyFootstepClips;

        [SerializeField]
        private AudioClip[] _breathingClips;

        [SerializeField]
        private AudioClip _alertClip;

        [SerializeField]
        private AudioClip[] _attackClips;

        [SerializeField]
        private AudioClip[] _impactClips;

        [SerializeField]
        private AudioClip _chargeClip;

        private float _breathDelay;
        private int _stepIndex;
        private int _heavyStepIndex;
        private int _breathIndex;
        private int _attackIndex;
        private int _impactIndex;
        private bool _paused;

        /// <summary>Assigns the two feet to one positional source.</summary>
        /// <param name="source">The positional source at floor level.</param>
        /// <param name="light">Clips for the regular left foot.</param>
        /// <param name="heavy">Clips for the dragging right foot.</param>
        public void BindFootsteps(
            AudioSource source,
            AudioClip[] light,
            AudioClip[] heavy
        )
        {
            this._footsteps = source;
            this._footstepClips = light;
            this._heavyFootstepClips = heavy;
        }

        /// <summary>Assigns the head source and breathing takes.</summary>
        /// <param name="source">The dedicated breath source.</param>
        /// <param name="clips">Short, isolated breaths.</param>
        public void BindBreathing(AudioSource source, AudioClip[] clips)
        {
            this._breath = source;
            this._breathingClips = clips;
        }

        /// <summary>Assigns the source for alert, swing and contact.</summary>
        /// <param name="source">The positional source at chest height.</param>
        /// <param name="alert">The vocal on spotting the player.</param>
        /// <param name="swings">Clips for the strike before contact.</param>
        /// <param name="impacts">Variations of a solid contact.</param>
        /// <param name="charge">The effort at the start of the windup.</param>
        public void BindActions(
            AudioSource source,
            AudioClip alert,
            AudioClip[] swings,
            AudioClip[] impacts,
            AudioClip charge
        )
        {
            this._voice = source;
            this._alertClip = alert;
            this._attackClips = swings;
            this._impactClips = impacts;
            this._chargeClip = charge;
        }

        /// <summary>Advances the breathing cadence.</summary>
        /// <param name="dt">Game time since the preceding sample.</param>
        internal void Tick(float dt)
        {
            if (!this._paused)
            {
                this.TickBreathing(dt);
            }
        }

        /// <summary>Plays the alert vocal when the alert animation starts.</summary>
        /// <param name="clip">The animation the monster begins.</param>
        public void Action(string clip)
        {
            this.BeginBreathAction(clip);
            if (
                !this._paused
                && this._voice
                && this._alertClip
                && clip == MonsterSoundsConstants.Alert
            )
            {
                this._voice.PlayOneShot(
                    this._alertClip,
                    GameConfiguration.Float(SettingId.Monster_Sound_AlertVolume)
                );
            }
        }

        /// <summary>Plays the swing for a committed attack, hit or miss.</summary>
        internal void Swing()
        {
            if (
                !this._paused
                && this._voice
                && this._attackClips is { Length: > 0 }
            )
            {
                this._voice.PlayOneShot(
                    NextClip(this._attackClips, ref this._attackIndex)
                );
            }
        }

        /// <summary>Plays the impact after gameplay validates contact.</summary>
        internal void Impact()
        {
            if (
                !this._paused
                && this._voice
                && this._impactClips is { Length: > 0 }
            )
            {
                this._voice.PlayOneShot(
                    NextClip(this._impactClips, ref this._impactIndex)
                );
            }
        }

        /// <summary>Plays the effort sound before the arm accelerates.</summary>
        internal void Charge()
        {
            if (!this._paused && this._voice && this._chargeClip)
            {
                this._voice.PlayOneShot(this._chargeClip);
            }
        }

        /// <summary>Suspends the audio and preserves the breathing cadence.</summary>
        /// <param name="paused">Whether the game is paused.</param>
        public void SetPaused(bool paused)
        {
            this._paused = paused;
            SetSourcePaused(this._footsteps, paused);
            SetSourcePaused(this._voice, paused);
            SetSourcePaused(this._breath, paused);
            SetSourcePaused(this._furniture, paused);
        }

        /// <summary>Plays a planted step or the right-foot scuff.</summary>
        /// <param name="right">Whether the right foot is moving.</param>
        internal void Step(bool right)
        {
            if (
                this._paused
                || !this._footsteps
                || this._footstepClips is not { Length: > 0 }
            )
            {
                return;
            }

            AudioClip clip =
                right && this._heavyFootstepClips is { Length: > 0 }
                    ? NextClip(
                        this._heavyFootstepClips,
                        ref this._heavyStepIndex
                    )
                    : NextClip(this._footstepClips, ref this._stepIndex);
            this._footsteps.pitch = GameConfiguration.Float(
                right
                    ? SettingId.Monster_Sound_HeavyPitch
                    : SettingId.Monster_Sound_LightPitch
            );
            this._footsteps.PlayOneShot(
                clip,
                right
                    ? 1f
                    : GameConfiguration.Float(
                        SettingId.Monster_Sound_LightVolume
                    )
            );
        }

        /// <summary>Plays one breath, then leaves a variable quiet interval.</summary>
        /// <param name="dt">Game time since the preceding sample.</param>
        private void TickBreathing(float dt)
        {
            if (this._breathInterrupted)
            {
                return;
            }

            this._breathDelay -= dt;
            if (
                this._breathDelay > 0f
                || !this._breath
                || this._breathingClips is not { Length: > 0 }
            )
            {
                return;
            }

            AudioClip clip = NextClip(
                this._breathingClips,
                ref this._breathIndex
            );
            this._breath.PlayOneShot(clip);
            float first = GameConfiguration.Float(
                SettingId.Monster_Sound_BreathGapMin
            );
            float second = GameConfiguration.Float(
                SettingId.Monster_Sound_BreathGapMax
            );
            this._breathDelay =
                clip.length + Random.Range(first, Mathf.Max(first, second));
        }

        /// <summary>Stops one-shots when the monster leaves the session.</summary>
        private void OnDisable()
        {
            if (this._footsteps)
                this._footsteps.Stop();
            if (this._voice)
                this._voice.Stop();
            if (this._breath)
                this._breath.Stop();
            if (this._furniture)
                this._furniture.Stop();
            this.EndBreathAction();
            this._breathDelay = 0f;
        }

        /// <summary>Rotates variations without repeating a sample immediately.</summary>
        /// <param name="clips">The authored sample variations.</param>
        /// <param name="index">The next sample to play.</param>
        /// <returns>The selected clip.</returns>
        private static AudioClip NextClip(AudioClip[] clips, ref int index)
        {
            AudioClip clip = clips[index];
            index = (index + 1) % clips.Length;
            return clip;
        }

        /// <summary>Pauses or resumes one configured source.</summary>
        /// <param name="source">The optional positional source.</param>
        /// <param name="paused">Whether to pause the source.</param>
        private static void SetSourcePaused(AudioSource source, bool paused)
        {
            if (!source)
            {
                return;
            }

            if (paused)
            {
                source.Pause();
            }
            else
            {
                source.UnPause();
            }
        }
    }
}
