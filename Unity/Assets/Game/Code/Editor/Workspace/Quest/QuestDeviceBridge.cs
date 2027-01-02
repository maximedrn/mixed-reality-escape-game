namespace Project.Editor
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Project.Core.Configuration;
    using Project.Core.Constants;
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
            string identity = null;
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

                string hardware = (
                    await this.Run(
                        Select,
                        serial,
                        Shell,
                        GetProp,
                        HardwareSerial
                    )
                ).Trim();
                if (
                    selected != null
                    && (
                        string.IsNullOrEmpty(hardware)
                        || !string.Equals(
                            identity,
                            hardware,
                            StringComparison.Ordinal
                        )
                    )
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(TextId.Workspace_MultipleQuests)
                    );
                }

                // USB exposes the physical serial directly. Network ADB
                // can list the same headset a second time under an alias.
                if (
                    selected == null
                    || string.Equals(serial, hardware, StringComparison.Ordinal)
                )
                {
                    selected = serial;
                }

                identity = hardware;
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
                BoolExtraFlag,
                GameProduct.BenchmarkExtra,
                benchmark ? Enabled : Disabled
            );

        /// <summary>
        /// Starts the standalone workshop APK.
        /// </summary>
        /// <param name="serial">The authorized Quest.</param>
        /// <param name="apk">The generated workshop package.</param>
        /// <param name="package">The workshop's Android application ID.</param>
        /// <returns>The installation and scene launch.</returns>
        internal Task LaunchWorkshop(
            string serial,
            string apk,
            string package
        ) => this.Deliver(serial, apk, package);

        /// <summary>Starts the independent room capture activity.</summary>
        internal Task LaunchCapture(
            string serial,
            string apk,
            string package,
            string request,
            bool scan
        ) =>
            this.Deliver(
                serial,
                apk,
                package,
                "--es",
                Project
                    .Spatial
                    .Infrastructure
                    .QuestRoomCaptureProtocol
                    .RequestExtra,
                request,
                BoolExtraFlag,
                Project
                    .Spatial
                    .Infrastructure
                    .QuestRoomCaptureProtocol
                    .ScanExtra,
                scan ? Enabled : Disabled
            );

        /// <summary>Reads a published catalog from the headset.</summary>
        internal Task<string> ReadFile(string serial, string path) =>
            this.Run(Select, serial, Shell, "cat", path);

        /// <summary>Copies an exported room file to the workstation.</summary>
        internal Task<string> PullFile(
            string serial,
            string path,
            string local
        ) => this.Run(Select, serial, "pull", path, Path.GetFullPath(local));

        /// <summary>Checks whether the capture sidecar is installed.</summary>
        internal async Task<bool> IsInstalled(string serial, string package)
        {
            string commands = $"pm list packages {package}";
            string result = await this.Run(Select, serial, Shell, commands);
            return result
                .Split(ListingSeparator)
                .Any(line => line.Trim() == $"package:{package}");
        }

        /// <summary>Installs the APK and opens its Android activity.</summary>
        /// <param name="serial">The authorized Quest.</param>
        /// <param name="apk">The generated APK.</param>
        /// <param name="package">Package whose VR activity is started.</param>
        /// <param name="extras">
        /// Optional Android launch arguments after the component.
        /// </param>
        /// <returns>The validated launch.</returns>
        private async Task Deliver(
            string serial,
            string apk,
            string package,
            params string[] extras
        )
        {
            if (!string.IsNullOrEmpty(apk))
            {
                await this.Run(
                    Select,
                    serial,
                    Install,
                    Reinstall,
                    Path.GetFullPath(apk)
                );
            }
            await this.Run(Select, serial, Shell, Input, KeyEvent, WakeScreen);
            string[] arguments =
            {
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
            };
            string response = await this.Run(
                arguments.Concat(extras).ToArray()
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
