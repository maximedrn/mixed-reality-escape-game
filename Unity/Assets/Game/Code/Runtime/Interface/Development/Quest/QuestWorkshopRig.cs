namespace Project.Interface
{
    using Oculus.Interaction.Input;
    using UnityEngine;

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

        /// <summary>Gets the single viewpoint active for this run.</summary>
        public Transform Eye =>
            this.Tracked ? this._rig.centerEyeAnchor : this._desktop.transform;

        /// <summary>
        /// Gets a value indicating whether immersive XR is in use.
        /// </summary>
        public bool Tracked { get; private set; }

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

            Transform eye = this.Eye;
            Vector3 position = eye.position;
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            if (
                !OVRManager.isHmdPresent
                || !OVRManager.tracker.isPositionTracked
                || position.y <= 0f
                || forward.sqrMagnitude < Mathf.Epsilon
            )
            {
                return false;
            }

            room.SetPositionAndRotation(
                Vector3.ProjectOnPlane(position, Vector3.up),
                Quaternion.LookRotation(forward)
            );
            return true;
        }

        /// <summary>Starts exactly one camera and its audio listener.</summary>
        private void Awake()
        {
            this.Tracked =
                !Application.isEditor
                || UnityEngine.XR.XRSettings.isDeviceActive;
            this._desktop.gameObject.SetActive(!this.Tracked);
            this._rig.gameObject.SetActive(this.Tracked);
        }
    }
}
