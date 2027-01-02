namespace Project.Editor.Constants
{
    /// <summary>
    /// Technical tokens in the Android device command protocol.
    /// </summary>
    internal static class QuestDeviceConstants
    {
        /// <summary>ADB token for PlatformTools.</summary>
        internal const string PlatformTools = "platform-tools";

        /// <summary>ADB token for AdbWindows.</summary>
        internal const string AdbWindows = "adb.exe";

        /// <summary>ADB token for Adb.</summary>
        internal const string Adb = "adb";

        /// <summary>ADB token for Devices.</summary>
        internal const string Devices = "devices";

        /// <summary>ADB token for Online.</summary>
        internal const string Online = "device";

        /// <summary>ADB token for Select.</summary>
        internal const string Select = "-s";

        /// <summary>ADB token for Shell.</summary>
        internal const string Shell = "shell";

        /// <summary>Android input service.</summary>
        internal const string Input = "input";

        /// <summary>Command sending an Android key event.</summary>
        internal const string KeyEvent = "keyevent";

        /// <summary>Non-toggle wake signal for a sleeping screen.</summary>
        internal const string WakeScreen = "KEYCODE_WAKEUP";

        /// <summary>ADB token for GetProp.</summary>
        internal const string GetProp = "getprop";

        /// <summary>ADB token for Model.</summary>
        internal const string Model = "ro.product.model";

        /// <summary>Android identity shared by USB and wireless ADB.</summary>
        internal const string HardwareSerial = "ro.serialno";

        /// <summary>ADB token for Quest.</summary>
        internal const string Quest = "Quest";

        /// <summary>ADB token for Install.</summary>
        internal const string Install = "install";

        /// <summary>ADB token for Reinstall.</summary>
        internal const string Reinstall = "-r";

        /// <summary>ADB token for ActivityManager.</summary>
        internal const string ActivityManager = "am";

        /// <summary>ADB token for Start.</summary>
        internal const string Start = "start";

        /// <summary>ADB token for StopExisting.</summary>
        internal const string StopExisting = "-S";

        /// <summary>ADB token for WaitForLaunch.</summary>
        internal const string WaitForLaunch = "-W";

        /// <summary>ADB token for ActionFlag.</summary>
        internal const string ActionFlag = "-a";

        /// <summary>ADB token for MainAction.</summary>
        internal const string MainAction = "android.intent.action.MAIN";

        /// <summary>ADB token for CategoryFlag.</summary>
        internal const string CategoryFlag = "-c";

        /// <summary>Category used by the headset launcher.</summary>
        internal const string VrCategory = "com.oculus.intent.category.VR";

        /// <summary>ADB token for selecting an explicit activity.</summary>
        internal const string ComponentFlag = "-n";

        /// <summary>
        /// Activity suffix exported by the Unity GameActivity build.
        /// </summary>
        internal const string GameActivity =
            "/com.unity3d.player.UnityPlayerGameActivity";

        /// <summary>ADB token for BoolExtraFlag.</summary>
        internal const string BoolExtraFlag = "--ez";

        /// <summary>ADB token for Enabled.</summary>
        internal const string Enabled = "true";

        /// <summary>ADB token for Disabled.</summary>
        internal const string Disabled = "false";

        /// <summary>ADB token for LaunchSucceeded.</summary>
        internal const string LaunchSucceeded = "Status: ok";

        /// <summary>
        /// Serial number and state in the compact device listing.
        /// </summary>
        internal const int DeviceColumns = 2;

        /// <summary>Line boundary in ADB output.</summary>
        internal const char ListingSeparator = '\n';

        /// <summary>Location of the Android SDK bundled with Unity.</summary>
        internal const string BundledSdk = "PlaybackEngines/AndroidPlayer/SDK";

        /// <summary>Time budget for sending one device command.</summary>
        internal const int TimeoutMs = 180000;
    }
}
