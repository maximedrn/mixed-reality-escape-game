namespace Project.Interface.Constants
{
    /// <summary>Stable capture timings and report formats.</summary>
    public static class FrameBenchmarkConstants
    {
        /// <summary>Value used by the room performance capture.</summary>
        internal const uint TimingCapacity = 1;

        /// <summary>Reads the launch intent on the Android activity.</summary>
        internal const string GetIntent = "getIntent";

        /// <summary>
        /// Reads the opted-in benchmark flag from its Android intent.
        /// </summary>
        internal const string GetBooleanExtra = "getBooleanExtra";

        /// <summary>Value used by the room performance capture.</summary>
        internal const double MillisecondsPerSecond = 1000;

        /// <summary>Value used by the room performance capture.</summary>
        internal const string AllocationCounter = "GC Allocated In Frame";

        /// <summary>Value used by the room performance capture.</summary>
        internal const int PuzzleSeed = 3777;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float WarmupSeconds = 4f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float CaptureSeconds = 20f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const int Capacity = 12000;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float TurnSeconds = 5f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float ApproachSeconds = 10f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float ReturnSeconds = 15f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float TurnDegrees = 75f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float PitchDegrees = 16f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const float WalkingIntent = 0.28f;

        /// <summary>Value used by the room performance capture.</summary>
        internal const string DirectoryName = "profiling";

        /// <summary>Value used by the room performance capture.</summary>
        internal const string TimestampFormat = "yyyyMMdd-HHmmssfff";

        /// <summary>Value used by the room performance capture.</summary>
        internal const string CsvSuffix = ".csv";

        /// <summary>Value used by the room performance capture.</summary>
        internal const string ContextSuffix = ".txt";

        /// <summary>Value used by the room performance capture.</summary>
        internal const char Delimiter = ',';

        /// <summary>Value used by the room performance capture.</summary>
        internal const string Header =
            "frame_ms,cpu_ms,render_ms,gpu_ms,gc_bytes";

        /// <summary>Metadata field for complete.</summary>
        internal const string CompleteField = "complete=";

        /// <summary>Metadata field for headset.</summary>
        internal const string HeadsetField = "headset=";

        /// <summary>Metadata field for refresh_hz.</summary>
        internal const string RefreshField = "refresh_hz=";

        /// <summary>Metadata field for scene.</summary>
        internal const string SceneField = "scene=";

        /// <summary>Metadata field for difficulty.</summary>
        internal const string DifficultyField = "difficulty=";

        /// <summary>Metadata field for build.</summary>
        internal const string BuildField = "build=";

        /// <summary>Metadata field for version.</summary>
        internal const string VersionField = "version=";

        /// <summary>Metadata field for unity.</summary>
        internal const string UnityField = "unity=";

        /// <summary>Metadata field for device.</summary>
        internal const string DeviceField = "device=";

        /// <summary>Metadata field for graphics_api.</summary>
        internal const string GraphicsField = "graphics_api=";

        /// <summary>Metadata field for quality.</summary>
        internal const string QualityField = "quality=";

        /// <summary>Metadata field for stereo.</summary>
        internal const string StereoField = "stereo=";

        /// <summary>Metadata field for render_scale.</summary>
        internal const string RenderScaleField = "render_scale=";

        /// <summary>Effective XR viewport scale below the eye target.</summary>
        internal const string EyeViewportField = "eye_viewport_scale=";

        /// <summary>Width in pixels of the allocated eye target.</summary>
        internal const string EyeWidthField = "eye_target_width=";

        /// <summary>Height in pixels of the allocated eye target.</summary>
        internal const string EyeHeightField = "eye_target_height=";

        /// <summary>Value used by the room performance capture.</summary>
        internal const string BenchmarkTicket = "Tohannic.Desktop.Benchmark";
    }
}
