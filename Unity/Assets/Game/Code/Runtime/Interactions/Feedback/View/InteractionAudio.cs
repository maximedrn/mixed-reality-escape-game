namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>
    /// Plays nearby one-shots from a fixed pool of spatial voices.
    /// </summary>
    public sealed class InteractionAudio : MonoBehaviour
    {
        private static InteractionAudio _active;

        [SerializeField]
        private AudioClip[] _clips;

        private AudioSource[] _voices;

        [SerializeField]
        private Collider _floor;
        private Vector3? _previous;
        private Vector3 _plantedAt;
        private float _travel;
        private bool _right;
        private bool _playing;

        /// <summary>Plays one cue while the room is active.</summary>
        /// <param name="cue">Sound for the accepted action.</param>
        /// <param name="position">World position of the moving part.</param>
        /// <param name="gain">Normalized gain before the global mix.</param>
        public static void Play(WorldCue cue, Vector3 position, float gain = 1f)
        {
            if (_active && _active._playing)
            {
                _active.Emit(cue, position, gain);
            }
        }

        /// <summary>Scales an impact by the incoming surface speed.</summary>
        /// <param name="cue">Material or breakage cue.</param>
        /// <param name="position">World-space contact.</param>
        /// <param name="speed">Impact speed in metres per second.</param>
        public static void Impact(
            WorldCue cue,
            Vector3 position,
            float speed
        ) =>
            Play(
                cue,
                position,
                Mathf.Lerp(
                    InteractionAudioConstants.QuietImpact,
                    InteractionAudioConstants.LoudImpact,
                    speed / InteractionAudioConstants.LoudSpeed
                )
            );

        /// <summary>
        /// Binds the scene-owned clips and its physical floor.
        /// </summary>
        /// <param name="clips">
        /// Clip slots in <see cref="WorldCue"/> order.
        /// </param>
        /// <param name="floor">Collider of the aligned walking surface.</param>
        public void Bind(AudioClip[] clips, Collider floor)
        {
            this._clips = clips;
            this.SetFloor(floor);
        }

        /// <summary>Updates the floor below the room's existing foley mix.</summary>
        /// <param name="floor">Collider of the localized walking surface.</param>
        public void SetFloor(Collider floor)
        {
            this._floor = floor;
            this._previous = null;
            this._travel = 0f;
        }

        /// <summary>
        /// Samples real and simulated walking in the same frame.
        /// </summary>
        /// <param name="head">The tracked player viewpoint.</param>
        /// <param name="playing">
        /// Whether movement belongs to an active run.
        /// </param>
        public void Tick(Transform head, bool playing)
        {
            this._playing = playing;
            if (!playing || !head || !this._floor)
            {
                this._previous = null;
                this._travel = 0f;
                return;
            }

            Vector3 position = head.position;
            if (!this._previous.HasValue)
            {
                this._plantedAt = position;
            }

            Vector3 motion = position - (this._previous ?? position);
            this._previous = position;
            motion.y = 0f;

            // Relocalization is a discontinuity. Never turn it into steps.
            float distance = motion.magnitude;
            if (
                distance
                > GameConfiguration.Float(SettingId.Items_Feedback_MaxSample)
            )
            {
                this._travel = 0f;
                this._plantedAt = position;
                return;
            }

            float minimum = GameConfiguration.Float(
                SettingId.Items_Feedback_MinWalkSpeed
            );
            if (distance < Time.unscaledDeltaTime * minimum)
            {
                return;
            }

            float stride = GameConfiguration.Float(
                SettingId.Items_Feedback_Stride
            );
            this._travel = Mathf.Min(stride, this._travel + distance);
            Vector3 offset = position - this._plantedAt;
            offset.y = 0f;
            if (
                this._travel >= stride
                && offset.magnitude
                    >= stride * InteractionAudioConstants.SwayRatio
            )
            {
                this._travel = 0f;
                this._plantedAt = position;
                this.PlayStep(head, motion);
            }
        }

        /// <summary>Builds the voice pool once for this room.</summary>
        private void Awake()
        {
            int count = GameConfiguration.Integer(
                SettingId.Items_Feedback_Voices
            );
            this._voices = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                GameObject voice = new(InteractionAudioConstants.Voice);
                voice.transform.SetParent(this.transform, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.dopplerLevel = 0f;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = GameConfiguration.Float(
                    SettingId.Items_Feedback_Near
                );
                source.maxDistance = GameConfiguration.Float(
                    SettingId.Items_Feedback_Far
                );
                this._voices[i] = source;
            }
        }

        /// <summary>Registers the currently loaded room.</summary>
        private void OnEnable() => _active = this;

        /// <summary>Unregisters a room that is no longer active.</summary>
        private void OnDisable()
        {
            if (_active == this)
            {
                _active = null;
            }
        }

        /// <summary>
        /// Places alternating steps at the physical floor height.
        /// </summary>
        /// <param name="head">The player's world frame.</param>
        /// <param name="motion">Planar movement in the latest sample.</param>
        private void PlayStep(Transform head, Vector3 motion)
        {
            Vector3 side = Vector3.Cross(Vector3.up, motion.normalized);
            float width = GameConfiguration.Float(
                SettingId.Items_Feedback_StepSpread
            );
            Ray probe = new(
                head.position + (side * (this._right ? width : -width)),
                Vector3.down
            );
            float range = GameConfiguration.Float(
                SettingId.Items_Feedback_FloorProbe
            );
            if (this._floor.Raycast(probe, out RaycastHit hit, range))
            {
                this._right = !this._right;
                WorldCue cue = this._right
                    ? WorldCue.Step
                    : WorldCue.StepAlternate;
                this.Emit(cue, hit.point, 1f);
            }
        }

        /// <summary>Starts a sound without allocating another voice.</summary>
        /// <param name="cue">The clip slot.</param>
        /// <param name="position">World position of the contact.</param>
        /// <param name="gain">Gain belonging to the action.</param>
        private void Emit(WorldCue cue, Vector3 position, float gain)
        {
            int index = (int)cue;
            if (
                this._clips == null
                || index >= this._clips.Length
                || !this._clips[index]
            )
            {
                return;
            }

            foreach (AudioSource source in this._voices)
            {
                if (source.isPlaying)
                {
                    continue;
                }

                source.transform.position = position;
                float variation = GameConfiguration.Float(
                    SettingId.Items_Feedback_PitchSpread
                );
                source.pitch = 1f + Random.Range(-variation, variation);
                source.volume =
                    gain
                    * GameConfiguration.Float(SettingId.Items_Feedback_Gain);
                source.clip = this._clips[index];
                source.Play();
                return;
            }
        }
    }
}
