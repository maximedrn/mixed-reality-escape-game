namespace Project.Interface
{
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Interface.Constants.QuestWorkshopPlacementConstants;

    /// <summary>
    /// Exposes the workshop's calibrated floor and tracked hands.
    /// </summary>
    public sealed class QuestWorkshopRig : MonoBehaviour
    {
        [SerializeField]
        private OVRCameraRig _rig;

        [SerializeField]
        private Camera _desktop;

        [SerializeField]
        private GrimoireHandInput _left;

        [SerializeField]
        private GrimoireHandInput _right;

        private float? _lookAwaySince;

        /// <summary>Gets the single viewpoint active for this run.</summary>
        public Transform Eye =>
            this.Tracked ? this._rig.centerEyeAnchor : this._desktop.transform;

        /// <summary>
        /// Gets a value indicating whether immersive XR is in use.
        /// </summary>
        public bool Tracked { get; private set; }

        /// <summary>
        /// Gets a value indicating whether position tracking is available.
        /// </summary>
        internal bool HasPosition =>
            this.Tracked
            && OVRManager.isHmdPresent
            && OVRManager.tracker.isPositionTracked;

        /// <summary>Gets the left tracked hand.</summary>
        internal GrimoireHandInput Left => this._left;

        /// <summary>Gets the right tracked hand.</summary>
        internal GrimoireHandInput Right => this._right;

        /// <summary>
        /// Wires the rig independently of each scene's exercises.
        /// </summary>
        /// <param name="rig">Initially inactive floor-level Quest rig.</param>
        /// <param name="desktop">Fallback camera for desktop testing.</param>
        /// <param name="left">Left-hand gesture recognizer.</param>
        /// <param name="right">Right-hand gesture recognizer.</param>
        public void Configure(
            OVRCameraRig rig,
            Camera desktop,
            GrimoireHandInput left,
            GrimoireHandInput right
        )
        {
            this._rig = rig;
            this._desktop = desktop;
            this._left = left;
            this._right = right;
        }

        /// <summary>Samples the game's own gesture recognizers.</summary>
        /// <param name="finger">
        /// The finger used for this workshop gesture.
        /// </param>
        /// <param name="leftHeld">Whether the left hand holds a prop.</param>
        /// <param name="rightHeld">Whether the right hand holds a prop.</param>
        internal void Poll(
            HandFinger finger,
            bool leftHeld = false,
            bool rightHeld = false
        )
        {
            Transform eye = this.Eye;
            this._left.Poll(true, eye, finger, holding: leftHeld);
            this._right.Poll(false, eye, finger, holding: rightHeld);
        }

        /// <summary>
        /// Places the authored room once in the user's floor frame.
        /// </summary>
        /// <param name="room">Root of the fixtures and room visuals.</param>
        /// <returns>
        /// Whether a horizontal tracking orientation is available.
        /// </returns>
        internal bool Align(Transform room)
        {
            if (!this.Tracked)
            {
                return true;
            }

            if (!this.TryGetFloorPose(out Pose pose))
            {
                return false;
            }

            room.SetPositionAndRotation(pose.position, pose.rotation);
            return true;
        }

        /// <summary>Samples the floor frame under the headset.</summary>
        /// <param name="pose">The horizontal pose at floor level.</param>
        /// <returns>Whether the horizontal pose is available.</returns>
        internal bool TryGetFloorPose(out Pose pose)
        {
            pose = default;
            if (!this.HasPosition)
            {
                return false;
            }

            Transform eye = this.Eye;
            Vector3 position = eye.position;
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            if (
                position.y <= 0f
                || forward.sqrMagnitude < MinimumHorizontalGazeSquared
            )
            {
                return false;
            }

            pose = new Pose(
                Vector3.ProjectOnPlane(position, Vector3.up),
                Quaternion.LookRotation(forward)
            );
            return true;
        }

        /// <summary>Ignores short turns and vertical head tilt.</summary>
        /// <param name="eye">The current tracked viewpoint.</param>
        /// <param name="focus">Position of the anchored fixture.</param>
        /// <param name="now">The time independent of the pause state.</param>
        /// <returns>Whether to move the fixture to the new heading.</returns>
        internal bool HasLookedAway(Transform eye, Vector3 focus, float now)
        {
            Vector3 gaze = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            Vector3 towardFixture = Vector3.ProjectOnPlane(
                focus - eye.position,
                Vector3.up
            );
            if (
                gaze.sqrMagnitude < MinimumHorizontalGazeSquared
                || towardFixture.sqrMagnitude < Mathf.Epsilon
                || Vector3.Angle(gaze, towardFixture) < RecenterAngle
            )
            {
                this.ResetLookAway();
                return false;
            }

            this._lookAwaySince ??= now;
            return now - this._lookAwaySince.Value >= RecenterDelay;
        }

        /// <summary>Forgets an interrupted turn.</summary>
        internal void ResetLookAway() => this._lookAwaySince = null;

        /// <summary>Starts exactly one camera and its audio listener.</summary>
        private void Awake()
        {
            this.Tracked =
                !Application.isEditor
                || UnityEngine.XR.XRSettings.isDeviceActive;
            this._desktop.gameObject.SetActive(!this.Tracked);
            this._rig.gameObject.SetActive(this.Tracked);
        }

        /// <summary>Confirms which standalone workshop has opened.</summary>
        private void Start()
        {
            UnityEngine.SceneManagement.Scene scene = this.gameObject.scene;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Workspace_WorkshopSceneLoaded,
                    scene.name,
                    scene.buildIndex
                )
            );
        }
    }
}
