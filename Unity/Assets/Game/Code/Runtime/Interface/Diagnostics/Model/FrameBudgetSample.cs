#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Project.Interface
{
    /// <summary>
    /// One interval and the latest available engine counters.
    /// </summary>
    internal readonly struct FrameBudgetSample
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FrameBudgetSample"/>
        /// struct.
        /// </summary>
        /// <param name="frame">Unscaled frame interval in milliseconds.</param>
        /// <param name="cpu">Main thread time in milliseconds.</param>
        /// <param name="render">Render thread time in milliseconds.</param>
        /// <param name="gpu">GPU time in milliseconds.</param>
        /// <param name="garbage">Managed allocation, if available.</param>
        internal FrameBudgetSample(
            double frame,
            double cpu,
            double render,
            double gpu,
            long? garbage
        )
        {
            this.FrameMilliseconds = frame;
            this.CpuMilliseconds = cpu;
            this.RenderMilliseconds = render;
            this.GpuMilliseconds = gpu;
            this.GarbageBytes = garbage;
        }

        /// <summary>Gets the unscaled frame interval.</summary>
        internal double FrameMilliseconds { get; }

        /// <summary>Gets the time on the main Unity thread.</summary>
        internal double CpuMilliseconds { get; }

        /// <summary>Gets the time on the Unity render thread.</summary>
        internal double RenderMilliseconds { get; }

        /// <summary>Gets the reported time on the GPU.</summary>
        internal double GpuMilliseconds { get; }

        /// <summary>Gets the managed allocation, if available.</summary>
        internal long? GarbageBytes { get; }
    }
}
#endif
