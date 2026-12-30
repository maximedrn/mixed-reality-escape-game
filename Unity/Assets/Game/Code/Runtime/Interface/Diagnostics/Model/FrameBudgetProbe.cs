#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Project.Interface
{
    using System;
    using System.Collections.Generic;
    using Unity.Profiling;
    using UnityEngine;
    using UnityEngine.XR;
    using static Project.Interface.Constants.FrameBenchmarkConstants;

    /// <summary>
    /// Samples the most recent frame timing and allocation counters.
    /// </summary>
    internal sealed class FrameBudgetProbe : IDisposable
    {
        private readonly FrameTiming[] _timings = new FrameTiming[
            TimingCapacity
        ];

        private readonly XRDisplaySubsystem _display = FindDisplay();

        private ProfilerRecorder _garbage = ProfilerRecorder.StartNew(
            ProfilerCategory.Memory,
            AllocationCounter
        );

        private ulong? _timestamp;

        /// <inheritdoc/>
        public void Dispose() => this._garbage.Dispose();

        /// <summary>
        /// Captures timing without allocating a row on the heap.
        /// </summary>
        /// <param name="delta">Unscaled frame interval in seconds.</param>
        /// <returns>
        /// One sample with blank fields for unavailable counters.
        /// </returns>
        internal FrameBudgetSample Read(float delta)
        {
            FrameTimingManager.CaptureFrameTimings();
            FrameTiming latest = default;
            if (
                FrameTimingManager.GetLatestTimings(
                    TimingCapacity,
                    this._timings
                ) > 0
            )
            {
                FrameTiming reading = this._timings[0];
                if (reading.frameStartTimestamp != this._timestamp)
                {
                    latest = reading;
                    this._timestamp = reading.frameStartTimestamp;
                }
            }

            long? allocated =
                this._garbage.Valid && this._garbage.Count > 0
                    ? this._garbage.LastValue
                    : null;
            return new FrameBudgetSample(
                delta * MillisecondsPerSecond,
                latest.cpuMainThreadFrameTime,
                latest.cpuRenderThreadFrameTime,
                this.ReadGpu(latest.gpuFrameTime),
                allocated
            );
        }

        /// <summary>Finds the running headset display.</summary>
        /// <returns>The active XR display, if available.</returns>
        private static XRDisplaySubsystem FindDisplay()
        {
            List<XRDisplaySubsystem> displays = new();
            SubsystemManager.GetSubsystems(displays);
            foreach (XRDisplaySubsystem display in displays)
            {
                if (display.running)
                {
                    return display;
                }
            }

            return null;
        }

        /// <summary>Reads GPU time, with an XR fallback.</summary>
        /// <param name="engineTime">The Unity timing in milliseconds.</param>
        /// <returns>GPU milliseconds, or zero if unavailable.</returns>
        private double ReadGpu(double engineTime)
        {
            if (engineTime > 0 || this._display == null)
            {
                return engineTime;
            }

            return this._display.TryGetAppGPUTimeLastFrame(out float seconds)
                ? seconds * MillisecondsPerSecond
                : 0;
        }
    }
}
#endif
