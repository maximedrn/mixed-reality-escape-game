namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    public sealed partial class MonsterSounds
    {
        [SerializeField]
        private AudioSource _furniture;

        [SerializeField]
        private AudioClip[] _pivotClips;

        [SerializeField]
        private AudioClip _tableContact;

        [SerializeField]
        private AudioClip _lockerLatch;

        [SerializeField]
        private AudioClip _breathCutoff;

        [SerializeField]
        private AudioClip _recoveryBreath;

        [SerializeField]
        private AudioClip _listeningBreath;

        private int _pivotIndex;
        private bool _breathInterrupted;

        /// <summary>Assigns floor and furniture interaction sounds.</summary>
        /// <param name="source">Reusable source placed at the contact.</param>
        /// <param name="pivots">Scuffs played by the dragging foot.</param>
        /// <param name="table">Palm landing on the wooden top.</param>
        /// <param name="locker">Latch and first motion of the locker.</param>
        public void BindContactSounds(
            AudioSource source,
            AudioClip[] pivots,
            AudioClip table,
            AudioClip locker
        )
        {
            this._furniture = source;
            this._pivotClips = pivots;
            this._tableContact = table;
            this._lockerLatch = locker;
        }

        /// <summary>Assigns breaths for reactions and search.</summary>
        /// <param name="cutoff">Short exhale when struck.</param>
        /// <param name="recovery">Strained inhale as balance returns.</param>
        /// <param name="listening">Hesitant inhale after listening.</param>
        public void BindBreathResponses(
            AudioClip cutoff,
            AudioClip recovery,
            AudioClip listening
        )
        {
            this._breathCutoff = cutoff;
            this._recoveryBreath = recovery;
            this._listeningBreath = listening;
        }

        /// <summary>Plays the right-foot scuff when a pivot begins.</summary>
        internal void Pivot()
        {
            if (
                this._paused
                || !this._footsteps
                || this._pivotClips is not { Length: > 0 }
            )
            {
                return;
            }

            this._footsteps.pitch = 1f;
            this._footsteps.PlayOneShot(
                NextClip(this._pivotClips, ref this._pivotIndex)
            );
        }

        /// <summary>Plays the tabletop sound at the planted palm.</summary>
        /// <param name="position">World position of the support.</param>
        internal void TouchTable(Vector3 position) =>
            this.PlayFurniture(this._tableContact, position);

        /// <summary>Plays the latch when the monster opens a locker.</summary>
        /// <param name="position">World position of the handle.</param>
        internal void OpenLocker(Vector3 position) =>
            this.PlayFurniture(this._lockerLatch, position);

        /// <summary>Resumes breathing after a stun.</summary>
        internal void BreatheAfterStun() =>
            this.ResumeBreathing(this._recoveryBreath);

        /// <summary>Resumes breathing after listening.</summary>
        internal void BreatheAfterListening() =>
            this.ResumeBreathing(this._listeningBreath);

        /// <summary>Restores the default cadence on interruption.</summary>
        internal void EndBreathAction() => this._breathInterrupted = false;

        /// <summary>Silences breathing during authored quiet phases.</summary>
        /// <param name="clip">The animation entering playback.</param>
        private void BeginBreathAction(string clip)
        {
            this._breathInterrupted =
                MonsterAnimationConstants.IsStrike(clip)
                || clip
                    is MonsterBrainConstants.HitReaction
                        or MonsterBrainConstants.HitToStunned
                        or MonsterBrainConstants.Stunned
                        or MonsterBrainConstants.StunRecovery
                        or MonsterBrainConstants.TargetLost;
            if (!this._breathInterrupted || !this._breath || this._paused)
            {
                return;
            }

            this._breath.Stop();
            if (clip == MonsterBrainConstants.HitReaction && this._breathCutoff)
            {
                this._breath.PlayOneShot(this._breathCutoff);
                this._breathDelay = this._breathCutoff.length;
            }
        }

        /// <summary>Spaces regular breathing after a reaction breath.</summary>
        /// <param name="clip">The reaction's authored breath.</param>
        private void ResumeBreathing(AudioClip clip)
        {
            this.EndBreathAction();
            if (this._paused || !this._breath || !clip)
            {
                return;
            }

            this._breath.PlayOneShot(clip);
            this._breathDelay =
                clip.length
                + GameConfiguration.Float(SettingId.Monster_Sound_BreathGapMin);
        }

        /// <summary>Plays a contact on the shared furniture channel.</summary>
        /// <param name="clip">The contact Foley to play.</param>
        /// <param name="position">World position of the contact.</param>
        private void PlayFurniture(AudioClip clip, Vector3 position)
        {
            if (!this._paused && this._furniture && clip)
            {
                this._furniture.transform.position = position;
                this._furniture.PlayOneShot(clip);
            }
        }
    }
}
