#if UNITY_EDITOR
namespace Project.Interface
{
    using UnityEngine;
    using static Project.Interface.Constants.FrameBenchmarkConstants;

    /// <summary>
    /// Plays a timed PC route through the ordinary room walker.
    /// </summary>
    internal sealed class DesktopBenchmarkRoute
    {
        private Quaternion _startRotation;
        private float _startTime = -1f;

        /// <summary>
        /// Moves the desktop camera along the room's colliders.
        /// </summary>
        /// <param name="camera">The desktop preview camera.</param>
        /// <param name="walker">The standard PC movement.</param>
        /// <param name="playing">Whether the run is active.</param>
        /// <param name="delta">The capped movement interval.</param>
        internal void Tick(
            Transform camera,
            DesktopRoomWalker walker,
            bool playing,
            float delta
        )
        {
            if (!playing)
            {
                this._startTime = -1f;
                return;
            }

            if (this._startTime < 0f)
            {
                this._startTime = Time.unscaledTime;
                this._startRotation = camera.rotation;
            }

            float age = Time.unscaledTime - this._startTime - WarmupSeconds;
            if (age < 0f || age > CaptureSeconds)
            {
                return;
            }

            float returnFraction =
                (age - ReturnSeconds) / (CaptureSeconds - ReturnSeconds);
            float yaw = Mathf.SmoothStep(0f, TurnDegrees, age / TurnSeconds);
            if (age > TurnSeconds)
            {
                yaw = Mathf.SmoothStep(TurnDegrees, 0f, returnFraction);
            }

            float pitch =
                age >= ReturnSeconds
                    ? Mathf.Sin(Mathf.PI * returnFraction) * PitchDegrees
                    : 0f;
            camera.rotation =
                Quaternion.AngleAxis(yaw, Vector3.up)
                * this._startRotation
                * Quaternion.AngleAxis(pitch, Vector3.right);
            float stride = age switch
            {
                > TurnSeconds and <= ApproachSeconds => WalkingIntent,
                > ApproachSeconds and <= ReturnSeconds => -WalkingIntent,
                _ => 0f,
            };
            walker.Move(Vector2.up * stride, false, delta);
        }
    }
}
#endif
