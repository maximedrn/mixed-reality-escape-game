namespace Project.Editor
{
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using UnityEditor;
    using UnityEditor.Android;
    using static Project.Editor.Constants.QuestDeviceConstants;

    /// <summary>Installs onto one explicitly recognized Quest device.</summary>
    internal sealed class QuestDeviceBridge
    {
        private readonly string _adb;

        /// <summary>
        /// Initializes a new instance of the <see cref="QuestDeviceBridge"/>
        /// class using the configured Android SDK.
        /// </summary>
        internal QuestDeviceBridge()
        {
            string sdk = AndroidExternalToolsSettings.sdkRootPath;
            if (string.IsNullOrEmpty(sdk))
            {
                sdk = Path.Combine(
                    EditorApplication.applicationContentsPath,
                    BundledSdk
                );
            }

            string executable =
                Path.DirectorySeparatorChar
                == ConfigurationProtocol.WindowsPathSeparator
                    ? AdbWindows
                    : Adb;
            this._adb = Path.Combine(sdk, PlatformTools, executable);
            if (!File.Exists(this._adb))
            {
                throw new FileNotFoundException(
                    GameConfiguration.Text(TextId.Workspace_AdbMissing),
                    this._adb
                );
            }
        }

        /// <summary>
        /// Finds the connected headset while excluding emulators.
        /// </summary>
        /// <returns>The sole authorized Quest's serial number.</returns>
        internal async Task<string> FindQuest()
        {
            string listing = await this.Run(Devices);
            string selected = null;
            foreach (string row in listing.Split(ListingSeparator).Skip(1))
            {
                string[] fields = row.Split(
                    (char[])null,
                    StringSplitOptions.RemoveEmptyEntries
                );
                if (fields.Length != DeviceColumns || fields[1] != Online)
                {
                    continue;
                }

                string serial = fields[0];
                string model = await this.Run(
                    Select,
                    serial,
                    Shell,
                    GetProp,
                    Model
                );
                if (
                    model.IndexOf(Quest, StringComparison.OrdinalIgnoreCase) < 0
                )
                {
                    continue;
                }

                if (selected != null)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(TextId.Workspace_MultipleQuests)
                    );
                }

                selected = serial;
            }

            return selected
                ?? throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Workspace_QuestMissing)
                );
        }

        /// <summary>
        /// Installs the build and starts it with the requested mode.
        /// </summary>
        /// <param name="serial">The recognized headset.</param>
        /// <param name="apk">The just-built APK.</param>
        /// <param name="benchmark">
        /// Whether to turn on performance capture.
        /// </param>
        /// <returns>The delivery and launch operation.</returns>
        internal Task InstallAndStart(
            string serial,
            string apk,
            bool benchmark
        ) =>
            this.Deliver(
                serial,
                apk,
                GameProduct.AndroidPackage,
                (
                    BoolExtraFlag,
                    GameProduct.BenchmarkExtra,
                    benchmark ? Enabled : Disabled
                )
            );

        /// <summary>
        /// Starts the selected scene of the separate workshop APK.
        /// </summary>
        /// <param name="serial">The authorized Quest.</param>
        /// <param name="apk">The generated workshop package.</param>
        /// <param name="index">The entry's index in the workshop build.</param>
        /// <returns>The installation and scene launch.</returns>
        internal Task LaunchWorkshop(string serial, string apk, int index) =>
            this.Deliver(
                serial,
                apk,
                QuestWorkshopLayout.Package,
                (
                    IntExtraFlag,
                    QuestWorkshopProtocol.SceneExtra,
                    index.ToString(CultureInfo.InvariantCulture)
                )
            );

        /// <summary>Installs the APK and opens its Android activity.</summary>
        /// <param name="serial">The authorized Quest.</param>
        /// <param name="apk">The generated APK.</param>
        /// <param name="package">Package whose VR activity is started.</param>
        /// <param name="extra">
        /// Type, name and value of the launch extra.
        /// </param>
        /// <returns>The validated launch.</returns>
        private async Task Deliver(
            string serial,
            string apk,
            string package,
            (string Flag, string Key, string Value) extra
        )
        {
            await this.Run(
                Select,
                serial,
                Install,
                Reinstall,
                Path.GetFullPath(apk)
            );
            string response = await this.Run(
                Select,
                serial,
                Shell,
                ActivityManager,
                Start,
                StopExisting,
                WaitForLaunch,
                ActionFlag,
                MainAction,
                CategoryFlag,
                VrCategory,
                ComponentFlag,
                package + GameActivity,
                extra.Flag,
                extra.Key,
                extra.Value
            );
            if (response.IndexOf(LaunchSucceeded, StringComparison.Ordinal) < 0)
            {
                throw new InvalidOperationException(response);
            }
        }

        /// <summary>
        /// Uses argument boundaries and drains both output pipes.
        /// </summary>
        /// <param name="arguments">ADB arguments in command order.</param>
        /// <returns>Standard output after successful completion.</returns>
        private async Task<string> Run(params string[] arguments)
        {
            ProcessStartInfo info = new()
            {
                FileName = this._adb,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (string argument in arguments)
            {
                info.ArgumentList.Add(argument);
            }

            using Process process = Process.Start(info);
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            Task reading = Task.WhenAll(stdout, stderr);
            if (await Task.WhenAny(reading, Task.Delay(TimeoutMs)) != reading)
            {
                if (!process.HasExited)
                {
                    process.Kill();
                }

                throw new TimeoutException(
                    GameConfiguration.Text(TextId.Workspace_AdbTimeout)
                );
            }

            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                string failure = await stderr;
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(failure) ? await stdout : failure
                );
            }

            return await stdout;
        }
    }
}
