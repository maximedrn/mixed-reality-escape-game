namespace Project.Spatial.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Aligns authored room geometry to the saved structural anchors without
    /// generating objects.
    /// </summary>
    public sealed class FixedRoomAlignment : MonoBehaviour
    {
        private readonly Dictionary<Guid, Vector3> _referencePositions = new();

        private readonly List<Vector3> _captured = new();
        private readonly List<Vector3> _localized = new();

        [SerializeField]
        private MRUK _mruk;

        [SerializeField]
        private OVRCameraRig _rig;

        [SerializeField]
        private GameObject _content;

        [SerializeField]
        private GameObject _previewCamera;

        [SerializeField]
        private string _roomUuid;

        [SerializeField]
        private AnchorReference[] _referenceAnchors;

        private MRUKRoom _room;
        private RoomPreviewLocomotion _locomotion;
        private Guid _expectedRoom;
        private Guid _expectedNativeRoom;
        private float _nextCheck;
        private bool _reveal;
        private OVRPassthroughLayer _passthrough;

        private Camera[] _eyeCameras;
        private bool? _immersiveVisible;
        private float _frameSampleStart;
        private int _frameCount;
        private int _performanceSamples;

        [SerializeField]
        private bool _allowControllerPreview = true;

        /// <summary>
        /// Gets the root of the fixed scene aligned to the physical room.
        /// </summary>
        public Transform ContentTransform =>
            this._content ? this._content.transform : null;

        /// <summary>Gets the identity of this locally authored room.</summary>
        public string RoomIdentity => this._roomUuid;

        /// <summary>
        /// Gets a value indicating whether the scene has a valid physical-room
        /// localization.
        /// </summary>
        public bool IsLocalized =>
            Application.isEditor
            || (this._room && this._mruk && this._mruk.IsWorldLockActive);

        /// <summary>Gets the maximum alignment RMS meters.</summary>
        private static float MaximumAlignmentRmsMeters =>
            GameConfiguration.Float(SettingId.Room_Alignment_MaxRms);

        /// <summary>Gets the minimum horizontal correlation squared.</summary>
        private static float MinimumHorizontalCorrelationSquared =>
            GameConfiguration.Float(SettingId.Room_Alignment_MinCorrelation);

        /// <summary>
        /// Publishes the grimoire light to the room fog renderer.
        /// </summary>
        /// <param name="light">The light.</param>
        public static void SetInterfaceLight(Light light) =>
            RoomLightFog.InterfaceLight = light;

        /// <summary>Sets controller preview enabled.</summary>
        /// <param name="enabled">Whether the feature is enabled.</param>
        public void SetControllerPreviewEnabled(bool enabled)
        {
            this._allowControllerPreview = enabled;
            if (!enabled)
            {
                this._locomotion?.Reset();
            }
        }

        /// <summary>
        /// Assigns the dependencies and settings used by the fixed room
        /// alignment.
        /// </summary>
        /// <param name="mruk">The MRUK.</param>
        /// <param name="rig">The rig.</param>
        /// <param name="content">The content.</param>
        /// <param name="previewCamera">The preview camera.</param>
        /// <param name="roomUuid">The room UUID.</param>
        /// <param name="anchors">The anchors.</param>
        public void Configure(
            MRUK mruk,
            OVRCameraRig rig,
            GameObject content,
            GameObject previewCamera,
            string roomUuid,
            AnchorReference[] anchors
        )
        {
            this._mruk = mruk;
            this._rig = rig;
            this._content = content;
            this._previewCamera = previewCamera;
            this._roomUuid = roomUuid;
            this._referenceAnchors = anchors;
        }

        /// <summary>Attempts to solve.</summary>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="alignment">Receives the alignment.</param>
        /// <param name="error">Receives the error.</param>
        /// <returns>Whether the operation succeeded.</returns>
        internal static bool TrySolve(
            IReadOnlyList<Vector3> source,
            IReadOnlyList<Vector3> target,
            out Pose alignment,
            out float error
        )
        {
            alignment = Pose.identity;
            error = float.PositiveInfinity;
            if (
                source == null
                || target == null
                || source.Count
                    < GameConfiguration.Integer(
                        SettingId.Room_Alignment_TrySolve_Value
                    )
                || source.Count != target.Count
            )
            {
                return false;
            }

            Vector3 sourceMean = Vector3.zero,
                targetMean = Vector3.zero;
            for (int i = 0; i < source.Count; i++)
            {
                if (!IsFinite(source[i]) || !IsFinite(target[i]))
                {
                    return false;
                }

                sourceMean += source[i];
                targetMean += target[i];
            }

            sourceMean /= source.Count;
            targetMean /= source.Count;

            float cosine = 0f,
                sine = 0f;
            for (int i = 0; i < source.Count; i++)
            {
                Vector3 a = source[i] - sourceMean;
                Vector3 b = target[i] - targetMean;
                cosine += (a.x * b.x) + (a.z * b.z);
                sine += (a.z * b.x) - (a.x * b.z);
            }

            if (
                (cosine * cosine) + (sine * sine)
                < MinimumHorizontalCorrelationSquared
            )
            {
                return false;
            }

            Quaternion rotation = Quaternion.Euler(
                0f,
                Mathf.Atan2(sine, cosine) * Mathf.Rad2Deg,
                0f
            );
            Vector3 translation = targetMean - (rotation * sourceMean);
            float squaredError = 0f;
            for (int i = 0; i < source.Count; i++)
            {
                squaredError += (
                    (rotation * source[i]) + translation - target[i]
                ).sqrMagnitude;
            }

            error = Mathf.Sqrt(squaredError / source.Count);
            alignment = new Pose(translation, rotation);
            return error <= MaximumAlignmentRmsMeters;
        }

        // Meta serializes spatial-entity UUIDs in network byte order. OVRAnchor
        // exposes
        // a System.Guid constructed from native bytes, which stores the first
        // three
        // UUID fields in little-endian order.

        /// <summary>Computes to native guid.</summary>
        /// <param name="uuid">The UUID.</param>
        /// <returns>The resulting guid.</returns>
        private static Guid ToNativeGuid(Guid uuid)
        {
            byte[] bytes = uuid.ToByteArray();
            Array.Reverse(
                bytes,
                0,
                GameConfiguration.Integer(
                    SettingId.Room_Alignment_ToNativeGuid_ReverseArg3
                )
            );
            Array.Reverse(
                bytes,
                GameConfiguration.Integer(
                    SettingId.Room_Alignment_ToNativeGuid_ReverseArg2
                ),
                GameConfiguration.Integer(
                    SettingId.Room_Alignment_ToNativeGuid_ReverseArg32
                )
            );
            Array.Reverse(
                bytes,
                GameConfiguration.Integer(
                    SettingId.Room_Alignment_ToNativeGuid_ReverseArg22
                ),
                GameConfiguration.Integer(
                    SettingId.Room_Alignment_ToNativeGuid_ReverseArg33
                )
            );
            return new Guid(bytes);
        }

        /// <summary>Determines whether the value is finite.</summary>
        /// <param name="point">The point being evaluated.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool IsFinite(Vector3 point) =>
            float.IsFinite(point.x)
            && float.IsFinite(point.y)
            && float.IsFinite(point.z);

        /// <summary>
        /// Initializes the component and resolves its required references.
        /// </summary>
        private void Awake()
        {
            if (Application.isEditor)
            {
                this._rig.gameObject.SetActive(false);
                this._mruk.gameObject.SetActive(false);
                this._previewCamera.SetActive(true);
                this._content.SetActive(true);
                this.enabled = false;
                return;
            }

            this._previewCamera.SetActive(false);
            this._content.SetActive(false);
            this._passthrough = this._rig.GetComponent<OVRPassthroughLayer>();
            this._eyeCameras = this._rig.GetComponentsInChildren<Camera>(true);
            Guid.TryParse(this._roomUuid, out this._expectedRoom);
            this._expectedNativeRoom = ToNativeGuid(this._expectedRoom);
            foreach (AnchorReference anchor in this._referenceAnchors)
            {
                if (Guid.TryParse(anchor.Uuid, out Guid uuid))
                {
                    this._referencePositions[uuid] = anchor.Position;
                    this._referencePositions[ToNativeGuid(uuid)] =
                        anchor.Position;
                }
            }

            this._locomotion = new RoomPreviewLocomotion(this._mruk, this._rig);
        }

        /// <summary>
        /// Updates the fixed room alignment for the current frame.
        /// </summary>
        private void Update()
        {
            if (!this._mruk.IsWorldLockActive)
            {
                this._room = null;
            }

            if (
                this._allowControllerPreview
                && OVRInput.GetDown(
                    OVRInput.Button.One,
                    OVRInput.Controller.RTouch
                )
            )
            {
                this._reveal = !this._reveal;
                this._locomotion.Reset();
            }

            this.RefreshRoomAlignment();

            bool visible =
                this._room && this._mruk.IsWorldLockActive && !this._reveal;
            if (this._content.activeSelf != visible)
            {
                this._content.SetActive(visible);
            }

            this.UpdateImmersiveVisibility(visible);

            this.RecordPerformanceSample(visible);

            if (this._allowControllerPreview)
            {
                this._locomotion.Update(this._room, visible);
            }
        }

        /// <summary>Attempts to align.</summary>
        /// <param name="current">The current.</param>
        /// <returns>Whether the operation succeeded.</returns>
        private bool TryAlign(MRUKRoom current)
        {
            if (
                this._expectedRoom != Guid.Empty
                && current.Anchor.Uuid != this._expectedRoom
                && current.Anchor.Uuid != this._expectedNativeRoom
            )
            {
                return false;
            }

            this._captured.Clear();
            this._localized.Clear();
            foreach (MRUKAnchor anchor in current.Anchors)
            {
                if (
                    !this._referencePositions.TryGetValue(
                        anchor.Anchor.Uuid,
                        out Vector3 reference
                    )
                )
                {
                    continue;
                }

                this._captured.Add(reference);
                this._localized.Add(anchor.transform.position);
            }

            if (
                !TrySolve(
                    this._captured,
                    this._localized,
                    out Pose alignment,
                    out float error
                )
            )
            {
                return false;
            }

            this._content.transform.SetPositionAndRotation(
                alignment.position,
                alignment.rotation
            );
            this._content.GetComponent<RoomSnapshotPreview>()
                ?.SetLocalizedRoom(current);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Alignment_Aligned,
                    this._captured.Count,
                    error * UnitConstants.MillimetresPerMetre
                )
            );
            return true;
        }

        /// <summary>
        /// Refreshes the current MRUK room and attempts its alignment.
        /// </summary>
        private void RefreshRoomAlignment()
        {
            if (Time.unscaledTime >= this._nextCheck)
            {
                this._nextCheck =
                    Time.unscaledTime
                    + GameConfiguration.Float(
                        SettingId.Room_Alignment_Update_NextCheck
                    );
                MRUKRoom current = (
                    this._allowControllerPreview
                    && this._locomotion.IsDisplaced
                    && this._room
                    && this._mruk.IsWorldLockActive
                ) switch
                {
                    true => this._room,
                    false when this._mruk.IsInitialized =>
                        this._mruk.GetCurrentRoom(),
                    false => null,
                };
                if (current != this._room)
                {
                    this._room = null;
                    if (
                        current
                        && this._mruk.IsWorldLockActive
                        && this.TryAlign(current)
                    )
                    {
                        this._room = current;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the immersive view when localization visibility changes.
        /// </summary>
        /// <param name="visible">The visible.</param>
        private void UpdateImmersiveVisibility(bool visible)
        {
            if (this._immersiveVisible != visible)
            {
                this._immersiveVisible = visible;
                if (visible && OVRManager.fixedFoveatedRenderingSupported)
                {
                    OVRManager.foveatedRenderingLevel = OVRManager
                        .FoveatedRenderingLevel
                        .High;
                    OVRManager.useDynamicFoveatedRendering = true;
                    Debug.Log(
                        GameConfiguration.Format(
                            TextId.Room_Alignment_Foveation,
                            OVRManager.foveatedRenderingLevel,
                            OVRManager.useDynamicFoveatedRendering
                        )
                    );
                }

                if (this._passthrough)
                {
                    this._passthrough.hidden = visible;
                }

                foreach (Camera camera in this._eyeCameras)
                {
                    camera.backgroundColor = visible
                        ? Color.black
                        : Color.clear;
                }

                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Room_Alignment_Visibility,
                        !visible,
                        visible
                    )
                );
            }
        }

        /// <summary>
        /// Records the frame timing while the room is visible.
        /// </summary>
        /// <param name="visible">The visible.</param>
        private void RecordPerformanceSample(bool visible)
        {
            if (
                visible
                && this._performanceSamples
                    < GameConfiguration.Integer(
                        SettingId.Room_Alignment_Update_Value
                    )
            )
            {
                if (this._frameCount == 0)
                {
                    this._frameSampleStart = Time.unscaledTime;
                }

                this._frameCount++;
                float duration = Time.unscaledTime - this._frameSampleStart;
                if (
                    duration
                    >= GameConfiguration.Float(
                        SettingId.Room_Alignment_Update_Value2
                    )
                )
                {
                    Debug.Log(
                        GameConfiguration.Format(
                            TextId.Room_Alignment_Fps,
                            this._frameCount / duration,
                            duration
                        )
                    );
                    this._performanceSamples++;
                    this._frameCount = 0;
                }
            }
            else
            {
                this._frameCount = 0;
            }
        }

        /// <summary>Represents anchor reference data.</summary>
        [Serializable]
        public struct AnchorReference
        {
            [SerializeField]
            private string _uuid;

            [SerializeField]
            private Vector3 _position;

            /// <summary>
            /// Initializes a new instance of the <see cref="AnchorReference"/>
            /// struct.
            /// </summary>
            /// <param name="uuid">The UUID.</param>
            /// <param name="position">
            /// The position used by the operation.
            /// </param>
            public AnchorReference(string uuid, Vector3 position)
            {
                this._uuid = uuid;
                this._position = position;
            }

            /// <summary>Gets the UUID.</summary>
            public string Uuid => this._uuid;

            /// <summary>Gets the position.</summary>
            public Vector3 Position => this._position;
        }
    }
}
