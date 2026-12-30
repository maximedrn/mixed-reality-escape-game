namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Plays music and sparse room sounds.</summary>
    public sealed class RoomAmbience : MonoBehaviour
    {
        private readonly float[] _output = new float[
            RoomAmbienceConstants.MeterSamples
        ];

        [SerializeField]
        private AudioClip _music;

        [SerializeField]
        private AudioClip[] _noises;

        [SerializeField]
        private Collider _floor;

        private AudioSource _score;
        private AudioSource _distant;
        private float _nextNoise;
        private bool _noiseScheduled;
        private bool _scorePaused;
        private int _lastSound = -1;
        private Transform _ears;
        private AudioListener _listener;
        private bool _lastPlaying;
        private float _meterAt;
        private float _mixPeak;
        private float _sourcePeak;

        /// <summary>
        /// Uses the bundled offline clips and the aligned floor.
        /// </summary>
        /// <param name="music">The original looping room score.</param>
        /// <param name="noises">
        /// Quiet one-shots located around the room.
        /// </param>
        /// <param name="floor">
        /// Geometry that bounds available positions.
        /// </param>
        public void Bind(AudioClip music, AudioClip[] noises, Collider floor)
        {
            this._music = music;
            this._noises = noises;
            this._floor = floor;
        }

        /// <summary>
        /// Mixes the ambience for the current headset sample.
        /// </summary>
        /// <param name="head">The actual or simulated player head.</param>
        /// <param name="playing">Whether the room belongs to a run.</param>
        /// <param name="paused">
        /// Whether the player's pause menu is open.
        /// </param>
        public void Tick(Transform head, bool playing, bool paused)
        {
            float delta = Time.unscaledDeltaTime;
            float music = GameConfiguration.Float(
                SettingId.Items_Ambience_Music
            );
            float lobby = GameConfiguration.Float(
                SettingId.Items_Ambience_Lobby
            );
            float standby = paused ? music * UnitConstants.Half : lobby;
            float idle = head ? standby : 0f;
            float gain = playing ? music : idle;
            this.ListenAt(head);
            UpdateLoop(this._score, gain, delta, ref this._scorePaused);
            this.MeasureOutput(playing);
            if (!playing || !head)
            {
                this._noiseScheduled = false;
                if (this._distant.isPlaying)
                {
                    this._distant.Stop();
                }

                return;
            }

            this.UpdateNoise(head.position, delta);
        }

        /// <summary>
        /// Finds the maximum sample amplitude of an audio block.
        /// </summary>
        /// <param name="samples">The preallocated sample buffer.</param>
        /// <returns>Absolute peak amplitude.</returns>
        private static float Peak(float[] samples)
        {
            float peak = 0f;
            foreach (float sample in samples)
            {
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }

            return peak;
        }

        /// <summary>Fades a loop in or out without losing its place.</summary>
        /// <param name="voice">The single persistent audio source.</param>
        /// <param name="gain">Target level for the current mode.</param>
        /// <param name="delta">Unscaled frame duration.</param>
        /// <param name="paused">Whether this code paused the voice.</param>
        private static void UpdateLoop(
            AudioSource voice,
            float gain,
            float delta,
            ref bool paused
        )
        {
            voice.volume = Mathf.MoveTowards(
                voice.volume,
                gain,
                RoomAmbienceConstants.FadeRate * delta
            );
            if (voice.volume > 0f && !voice.isPlaying && voice.clip)
            {
                if (paused)
                {
                    voice.UnPause();
                    paused = false;
                }
                else
                {
                    voice.Play();
                }
            }
            else if (voice.volume <= 0f && voice.isPlaying)
            {
                voice.Pause();
                paused = true;
            }
        }

        /// <summary>
        /// Creates two bounded voices for the selected room.
        /// </summary>
        private void Awake()
        {
            this._score = this.Voice(RoomAmbienceConstants.Score, this._music);
            this._distant = this.Voice(RoomAmbienceConstants.Background, null);
            this._distant.spatialBlend = 1f;
            this._distant.rolloffMode = AudioRolloffMode.Linear;
            this._distant.maxDistance = GameConfiguration.Float(
                SettingId.Items_Ambience_Far
            );
        }

        /// <summary>
        /// Lets Android recreate its audio voices after sleep.
        /// </summary>
        /// <param name="paused">
        /// Whether the application is being suspended.
        /// </param>
        private void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                AudioListener.pause = false;
                this.ArmMeter();
                this._scorePaused &= this._score && this._score.isPlaying;
            }
        }

        /// <summary>
        /// Owns the single listener at the live headset pose.
        /// </summary>
        /// <param name="head">
        /// Position of the real or simulated player ears.
        /// </param>
        private void ListenAt(Transform head)
        {
            if (!head || (this._ears == head && this._listener))
            {
                return;
            }

            AudioListener[] listeners = FindObjectsByType<AudioListener>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
            if (!head.TryGetComponent(out this._listener))
            {
                this._listener = head.gameObject.AddComponent<AudioListener>();
            }

            foreach (AudioListener listener in listeners)
            {
                listener.enabled = listener == this._listener;
            }

            this._listener.enabled = true;
            AudioListener.pause = false;
            this._ears = head;
            this.ArmMeter();
        }

        /// <summary>
        /// Measures the actual output mix once per audio state.
        /// </summary>
        /// <param name="playing">Whether the run's full mix is active.</param>
        private void MeasureOutput(bool playing)
        {
            if (this._lastPlaying != playing)
            {
                this._lastPlaying = playing;
                this.ArmMeter();
            }

            if (!this._listener || this._meterAt < 0f)
            {
                return;
            }

            AudioListener.GetOutputData(this._output, 0);
            this._mixPeak = Mathf.Max(this._mixPeak, Peak(this._output));
            this._score.GetOutputData(this._output, 0);
            this._sourcePeak = Mathf.Max(this._sourcePeak, Peak(this._output));
            if (Time.unscaledTime < this._meterAt)
            {
                return;
            }

            this._meterAt = -1f;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Escape_AudioOutput,
                    AudioListener.volume,
                    this._mixPeak,
                    AudioSettings.outputSampleRate,
                    this._score.isPlaying,
                    this._sourcePeak
                )
            );
        }

        /// <summary>
        /// Starts a short sampling window after changing state.
        /// </summary>
        private void ArmMeter()
        {
            this._mixPeak = 0f;
            this._sourcePeak = 0f;
            this._meterAt =
                Time.unscaledTime + RoomAmbienceConstants.MeterDelay;
        }

        /// <summary>
        /// Builds a room-owned voice without a mixer duplicate.
        /// </summary>
        /// <param name="name">Name in the sound hierarchy.</param>
        /// <param name="loop">The looping clip, if any.</param>
        /// <returns>The audio source attached to the room.</returns>
        private AudioSource Voice(string name, AudioClip loop)
        {
            GameObject voice = new(name);
            voice.transform.SetParent(this.transform, false);
            AudioSource source = voice.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.spatialize = false;
            source.volume = 0f;
            source.clip = loop;
            source.loop = loop;
            return source;
        }

        /// <summary>Places one brief sound well away from the head.</summary>
        /// <param name="origin">The player's world position.</param>
        /// <param name="delta">Unscaled time elapsed during play.</param>
        private void UpdateNoise(Vector3 origin, float delta)
        {
            if (
                !this._floor
                || this._noises == null
                || this._noises.Length < RoomAmbienceConstants.MinimumChoices
            )
            {
                return;
            }

            if (!this._noiseScheduled)
            {
                this._noiseScheduled = true;
                this._nextNoise = Random.Range(
                    GameConfiguration.Float(SettingId.Items_Ambience_NearDelay),
                    GameConfiguration.Float(SettingId.Items_Ambience_FarDelay)
                );
                return;
            }

            this._nextNoise -= delta;
            if (this._nextNoise > 0f || this._distant.isPlaying)
            {
                return;
            }

            int step = Random.Range(1, this._noises.Length);
            this._lastSound = (this._lastSound + step) % this._noises.Length;
            float angle = Random.Range(0f, RoomAmbienceConstants.FullTurn);
            Quaternion spin = Quaternion.AngleAxis(angle, Vector3.up);
            float radius = GameConfiguration.Float(
                SettingId.Items_Ambience_Radius
            );
            Vector3 point = origin + (spin * Vector3.forward * radius);
            point.y -= RoomAmbienceConstants.SoundDrop;
            Bounds room = this._floor.bounds;
            point.x = Mathf.Clamp(point.x, room.min.x, room.max.x);
            point.z = Mathf.Clamp(point.z, room.min.z, room.max.z);
            this._distant.transform.position = point;
            this._distant.volume = GameConfiguration.Float(
                SettingId.Items_Ambience_Noise
            );
            this._distant.clip = this._noises[this._lastSound];
            this._distant.Play();
            this._noiseScheduled = false;
        }
    }
}
