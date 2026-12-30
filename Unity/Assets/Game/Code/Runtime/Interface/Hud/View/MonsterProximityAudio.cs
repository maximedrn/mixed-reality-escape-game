namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Plays a cue on entering the danger range.</summary>
    public sealed class MonsterProximityAudio : MonoBehaviour
    {
        [SerializeField]
        private AudioClip _clip;

        private AudioSource _source;
        private bool _inside;
        private float _nextSample;
        private float _nextCue;

        /// <summary>Uses the bundled offline danger cue.</summary>
        /// <param name="clip">The creature's proximity cue.</param>
        public void Configure(AudioClip clip) => this._clip = clip;

        /// <summary>Samples planar distance for player feedback.</summary>
        /// <param name="player">Position of the player in the room.</param>
        /// <param name="monster">Position of the creature in the room.</param>
        internal void Sample(Vector3 player, Vector3 monster)
        {
            float now = Time.unscaledTime;
            if (!this._clip || now < this._nextSample)
            {
                return;
            }

            this._nextSample =
                now
                + GameConfiguration.Float(
                    SettingId.Monster_ProximityCue_SampleInterval
                );
            Vector3 offset = player - monster;
            offset.y = 0f;
            float radius = GameConfiguration.Float(
                this._inside
                    ? SettingId.Monster_ProximityCue_Exit
                    : SettingId.Monster_ProximityCue_Enter
            );
            if (offset.sqrMagnitude > radius * radius)
            {
                this._inside = false;
            }
            else if (!this._inside && now >= this._nextCue)
            {
                this.Play();
                this._inside = true;
                this._nextCue =
                    now
                    + GameConfiguration.Float(
                        SettingId.Monster_ProximityCue_Cooldown
                    );
            }
        }

        /// <summary>Silences the cue when play is suspended.</summary>
        internal void Silence()
        {
            if (this._source)
            {
                this._source.Stop();
            }
        }

        /// <summary>Clears the previous run's proximity and cooldown.</summary>
        internal void ResetCue()
        {
            this.Silence();
            this._nextSample = 0f;
            this._nextCue = 0f;
            this._inside = false;
        }

        /// <summary>Plays without emitting an in-world noise event.</summary>
        private void Play()
        {
            if (!this._source)
            {
                this._source = this.gameObject.AddComponent<AudioSource>();
                this._source.playOnAwake = false;
                this._source.spatialBlend = 0f;
            }

            this._source.volume = GameConfiguration.Float(
                SettingId.Monster_ProximityCue_Volume
            );
            this._source.clip = this._clip;
            this._source.Play();
        }
    }
}
