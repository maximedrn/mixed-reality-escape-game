namespace Project.Interface
{
    using System;
    using UnityEngine;
    using static Project.Interface.Constants.PlayerConditionConstants;

    /// <summary>Schedules a two-part heart sound on the player's audio clock.</summary>
    public sealed class PlayerHeartbeatAudio : MonoBehaviour
    {
        [SerializeField]
        private AudioSource _first;

        [SerializeField]
        private AudioSource _second;

        private double _period;
        private double _next;
        private double _scheduled;
        private double _last;
        private bool _firstNext;

        /// <summary>Starts the selected heart rate and cancels the old tempo.</summary>
        /// <param name="bpm">Beats per minute.</param>
        /// <param name="volume">Local listening level.</param>
        internal void Begin(float bpm, float volume)
        {
            this.Stop();
            this._first.volume = volume;
            this._second.volume = volume;
            this._period = SecondsPerMinute / (double)bpm;
            this._next = AudioSettings.dspTime + AudioLead;
            this._last = double.NegativeInfinity;
            this._scheduled = double.PositiveInfinity;
            this._firstNext = true;
        }

        /// <summary>Cancels playing and queued beats.</summary>
        internal void Stop()
        {
            this._period = 0d;
            this._first.Stop();
            this._second.Stop();
        }

        /// <summary>Queues the next onset and evaluates the visible pulse.</summary>
        /// <returns>Pulse strength between zero and one.</returns>
        internal float Tick()
        {
            if (this._period <= 0d)
            {
                return 0f;
            }

            double now = AudioSettings.dspTime;
            if (this._scheduled <= now)
            {
                this._last = this._scheduled;
            }

            if (this._next <= now + AudioLead)
            {
                // Skip missed beats when an update arrives late.
                double start = Math.Max(this._next, now);
                AudioSource voice = this._firstNext
                    ? this._first
                    : this._second;
                voice.PlayScheduled(start);
                this._scheduled = start;
                this._next = start + this._period;
                this._firstNext = !this._firstNext;
            }

            float elapsed = (float)(now - this._last);
            return Mathf.Max(
                Pulse(elapsed, FirstPulse),
                SecondPulseWeight * Pulse(elapsed, SecondPulse)
            );
        }

        /// <summary>Softens the envelope around one acoustic peak.</summary>
        /// <param name="elapsed">Seconds since the beat was triggered.</param>
        /// <param name="peak">Time of the peak in the sample.</param>
        /// <returns>The opacity modulation at that instant.</returns>
        private static float Pulse(float elapsed, float peak) =>
            1f
            - Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Abs(elapsed - peak) / PulseHalfWidth
            );
    }
}
