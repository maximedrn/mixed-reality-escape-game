#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Project.Interface
{
    using System;
    using System.Globalization;
    using System.IO;
    using UnityEngine;
    using UnityEngine.Rendering.Universal;
    using UnityEngine.SceneManagement;
    using UnityEngine.XR;
    using static Project.Interface.Constants.FrameBenchmarkConstants;

    /// <summary>Writes measured frames and their rendering context.</summary>
    internal static class FrameBudgetExport
    {
        /// <summary>
        /// Writes a capture after the timed portion has ended.
        /// </summary>
        /// <param name="samples">The preallocated sample buffer.</param>
        /// <param name="count">Number of valid rows.</param>
        /// <param name="difficulty">The active session's difficulty.</param>
        /// <param name="complete">Whether the full route was recorded.</param>
        internal static void Write(
            FrameBudgetSample[] samples,
            int count,
            Difficulty difficulty,
            bool complete
        )
        {
            string folder = Path.Combine(
                Application.persistentDataPath,
                DirectoryName
            );
            Directory.CreateDirectory(folder);
            string id = DateTime.UtcNow.ToString(
                TimestampFormat,
                CultureInfo.InvariantCulture
            );
            string stem = Path.Combine(folder, id);
            using (StreamWriter csv = File.CreateText(stem + CsvSuffix))
            {
                csv.WriteLine(Header);
                for (int i = 0; i < count; ++i)
                {
                    FrameBudgetSample sample = samples[i];
                    Column(csv, sample.FrameMilliseconds);
                    Column(csv, sample.CpuMilliseconds);
                    Column(csv, sample.RenderMilliseconds);
                    Column(csv, sample.GpuMilliseconds);
                    csv.WriteLine(
                        sample.GarbageBytes?.ToString(
                            CultureInfo.InvariantCulture
                        )
                    );
                }
            }

            UniversalRenderPipelineAsset pipeline =
                UniversalRenderPipeline.asset;
            bool headset = !Application.isEditor;
            float refresh = headset
                ? OVRManager.display?.displayFrequency ?? 0f
                : (float)Screen.currentResolution.refreshRateRatio.value;
            File.WriteAllLines(
                stem + ContextSuffix,
                new[]
                {
                    CompleteField + complete.ToString(),
                    HeadsetField + headset.ToString(),
                    RefreshField
                        + refresh.ToString(CultureInfo.InvariantCulture),
                    SceneField + SceneManager.GetActiveScene().name,
                    DifficultyField + difficulty.ToString(),
                    BuildField + Application.buildGUID,
                    VersionField + Application.version,
                    UnityField + Application.unityVersion,
                    DeviceField + SystemInfo.deviceModel,
                    GraphicsField + SystemInfo.graphicsDeviceType.ToString(),
                    QualityField
                        + QualitySettings.names[
                            QualitySettings.GetQualityLevel()
                        ],
                    StereoField + XRSettings.stereoRenderingMode.ToString(),
                    RenderScaleField
                        + pipeline?.renderScale.ToString(
                            CultureInfo.InvariantCulture
                        ),
                    EyeViewportField
                        + XRSettings.renderViewportScale.ToString(
                            CultureInfo.InvariantCulture
                        ),
                    EyeWidthField
                        + XRSettings.eyeTextureWidth.ToString(
                            CultureInfo.InvariantCulture
                        ),
                    EyeHeightField
                        + XRSettings.eyeTextureHeight.ToString(
                            CultureInfo.InvariantCulture
                        ),
                }
            );
        }

        /// <summary>Writes a timing or leaves its field blank.</summary>
        /// <param name="csv">The open capture.</param>
        /// <param name="value">The value reported by the backend.</param>
        private static void Column(StreamWriter csv, double value)
        {
            if (value > 0)
            {
                csv.Write(value.ToString(CultureInfo.InvariantCulture));
            }

            csv.Write(Delimiter);
        }
    }
}
#endif
