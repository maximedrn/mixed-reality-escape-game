namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Plays combat feedback in the player's headphones.</summary>
    public sealed class PlayerCombatAudio : MonoBehaviour
    {
        [SerializeField]
        private AudioClip[] _reactions;

        [SerializeField]
        private AudioClip _finalCrack;

        private AudioSource _source;
        private int _next;

        /// <summary>Prepares the first-person source before combat.</summary>
        private void Awake()
        {
            this._source = this.gameObject.AddComponent<AudioSource>();
            this._source.playOnAwake = false;
            this._source.spatialBlend = 0f;
        }

        /// <summary>Assigns the first-person combat clips.</summary>
        /// <param name="reactions">Short nonverbal player reactions.</param>
        /// <param name="finalCrack">The sound at the final grip.</param>
        public void Configure(AudioClip[] reactions, AudioClip finalCrack)
        {
            this._reactions = reactions;
            this._finalCrack = finalCrack;
        }

        /// <summary>Plays the reaction to confirmed contact.</summary>
        /// <param name="final">Whether the final grip has connected.</param>
        internal void Hit(bool final)
        {
            if (!this._source || this._reactions is not { Length: > 0 })
            {
                return;
            }

            this._source.volume = GameConfiguration.Float(
                SettingId.Monster_Sound_PlayerImpactVolume
            );
            AudioClip reaction = this._reactions[this._next];
            this._next = (this._next + 1) % this._reactions.Length;
            this._source.PlayOneShot(reaction);
            if (final && this._finalCrack)
            {
                this._source.PlayOneShot(this._finalCrack);
            }
        }
    }
}
