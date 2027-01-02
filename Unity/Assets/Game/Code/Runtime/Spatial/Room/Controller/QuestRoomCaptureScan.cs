namespace Project.Spatial.Infrastructure
{
    using System.Threading.Tasks;
    using Meta.XR.MRUtilityKit;
    using UnityEngine;

    internal sealed partial class QuestRoomCapture
    {
        private void ReadIntent(MRUK mruk)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using AndroidJavaObject intent =
                UnityEngine.Android.AndroidApplication.currentActivity?.Call<AndroidJavaObject>(
                    "getIntent"
                );
            this._request = intent?.Call<string>(
                "getStringExtra",
                QuestRoomCaptureProtocol.RequestExtra
            );
            this._scanPending =
                intent?.Call<bool>(
                    "getBooleanExtra",
                    QuestRoomCaptureProtocol.ScanExtra,
                    false
                ) ?? false;
            if (this._scanPending)
            {
                mruk.SceneSettings.LoadSceneOnStartup = false;
            }
#endif
        }

        private void CheckScan(MRUK mruk)
        {
            if (
                this._scanPending
                && Application.isFocused
                && OVRManager.instance
                && OVRManager.hasInputFocus
            )
            {
                this._scanPending = false;
                this._scanning = true;
                _ = this.Scan(mruk);
            }
        }

        private async Task Scan(MRUK mruk)
        {
            try
            {
                if (await RequestPermission() && mruk)
                {
                    this._captureAgain = await OVRScene.RequestSpaceSetup();
                    if (mruk)
                    {
                        await mruk.LoadSceneFromDevice(false);
                    }
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                this._scanning = false;
                this._refresh = true;
            }
        }

        private static Task<bool> RequestPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string permission = OVRPermissionsRequester.ScenePermission;
            if (
                !UnityEngine.Android.Permission.HasUserAuthorizedPermission(
                    permission
                )
            )
            {
                TaskCompletionSource<bool> result = new();
                UnityEngine.Android.PermissionCallbacks callbacks = new();
                callbacks.PermissionGranted += _ => result.TrySetResult(true);
                callbacks.PermissionDenied += _ => result.TrySetResult(false);
                UnityEngine.Android.Permission.RequestUserPermission(
                    permission,
                    callbacks
                );
                return result.Task;
            }
#endif
            return Task.FromResult(true);
        }
    }
}
