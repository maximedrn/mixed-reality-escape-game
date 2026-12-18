namespace Project.Spatial
{
    using System;
    using System.Collections.Generic;
    using Meta.XR.MRUtilityKit;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Registers a room to one marker mounted on a vertical wall.</summary>
    public sealed class QrRoomCalibration : MonoBehaviour
    {
        private const float SampleIntervalSeconds = 0.16f;
        private const int MinimumStableSamples = 6;
        private const float PositionToleranceMeters = 0.02f;
        private const float HeadingToleranceDegrees = 2f;
        private const float MinimumHorizontalNormal = 0.5f;
        private const float MillimetersPerMeter = 1000f;
        private const float ValidationTargetMeters = 0.01f;

        [SerializeField]
        private MRUK _tracker;

        [SerializeField]
        private Transform _viewpoint;

        [SerializeField]
        private Transform _roomRoot;

        [SerializeField]
        private Text _readout;

        [SerializeField]
        private AudioSource _confirmation;

        [SerializeField]
        private Marker _reference;

        [SerializeField]
        private Marker _check;

        private readonly List<MRUKTrackable> _trackables =
            new List<MRUKTrackable>();
        private float _nextSampleTime;
        private int _stableSamples;
        private Pose _firstSample;
        private Pose _averageSample;
        private bool _captureRequested;
        private bool _hasCalibration;

        /// <summary>Begins a calibration when the scene starts.</summary>
        private void Awake()
        {
            this.ResetCalibration();
        }

        /// <summary>Reads controls and samples the localized QR poses.</summary>
        private void LateUpdate()
        {
            if (OVRInput.GetDown(OVRInput.RawButton.B | OVRInput.RawButton.Y))
            {
                this.ResetCalibration();
            }
            else if (
                OVRInput.GetDown(OVRInput.RawButton.A | OVRInput.RawButton.X)
            )
            {
                this._captureRequested = true;
                this._stableSamples = 0;
            }

            float now = Time.unscaledTime;
            if (now < this._nextSampleTime)
            {
                return;
            }

            this._nextSampleTime = now + SampleIntervalSeconds;
            this._tracker.GetTrackables(this._trackables);
            bool seesReference = this.TryObserve(
                this._reference,
                out Pose referencePose,
                out float width
            );
            if (this._captureRequested)
            {
                if (seesReference)
                {
                    this.SampleReference(referencePose);
                }
                else
                {
                    this._stableSamples = 0;
                }
            }

            this.UpdateReadout(seesReference, width);
        }

        /// <summary>Clears the current calibration and hides the room.</summary>
        private void ResetCalibration()
        {
            this._stableSamples = 0;
            this._captureRequested = true;
            this._hasCalibration = false;
            this._roomRoot.gameObject.SetActive(false);
        }

        /// <summary>Reads a tracked QR center and its horizontal wall normal.</summary>
        /// <param name="marker">The configured QR to find.</param>
        /// <param name="pose">The center and heading in tracking space.</param>
        /// <param name="width">The observed width in meters.</param>
        /// <returns>Whether a usable pose was observed.</returns>
        private bool TryObserve(Marker marker, out Pose pose, out float width)
        {
            pose = Pose.identity;
            width = 0f;
            foreach (MRUKTrackable trackable in this._trackables)
            {
                if (
                    trackable.TrackableType != OVRAnchor.TrackableType.QRCode
                    || !trackable.IsTracked
                    || trackable.PlaneRect is not Rect rect
                    || rect.width <= 0f
                    || !string.Equals(
                        trackable.MarkerPayloadString,
                        marker.Payload,
                        StringComparison.Ordinal
                    )
                )
                {
                    continue;
                }

                width = rect.width;
                return this.TryWallPose(
                    trackable.transform.TransformPoint(rect.center),
                    trackable.transform.forward,
                    out pose
                );
            }

            return false;
        }

        /// <summary>Orients a marker using gravity and the normal facing the room.</summary>
        /// <param name="center">The marker center in tracking space.</param>
        /// <param name="normal">The observed normal of the marker plane.</param>
        /// <param name="pose">The position and gravity-aligned heading.</param>
        /// <returns>Whether the marker is suitably vertical.</returns>
        private bool TryWallPose(Vector3 center, Vector3 normal, out Pose pose)
        {
            pose = Pose.identity;
            Vector3 facing = Vector3.ProjectOnPlane(normal, Vector3.up);
            if (facing.magnitude < MinimumHorizontalNormal)
            {
                return false;
            }

            if (Vector3.Dot(facing, this._viewpoint.position - center) < 0f)
            {
                facing = -facing;
            }

            pose = new Pose(
                center,
                Quaternion.LookRotation(facing, Vector3.up)
            );
            return true;
        }

        /// <summary>Accepts a single marker pose after consecutive stable samples.</summary>
        /// <param name="pose">The most recent observed marker pose.</param>
        private void SampleReference(Pose pose)
        {
            if (
                this._stableSamples == 0
                || Vector3.Distance(pose.position, this._firstSample.position)
                    > PositionToleranceMeters
                || Quaternion.Angle(pose.rotation, this._firstSample.rotation)
                    > HeadingToleranceDegrees
            )
            {
                this._stableSamples = 1;
                this._firstSample = pose;
                this._averageSample = pose;
                return;
            }

            this._stableSamples++;
            float weight = 1f / this._stableSamples;
            this._averageSample = new Pose(
                Vector3.Lerp(
                    this._averageSample.position,
                    pose.position,
                    weight
                ),
                Quaternion.Slerp(
                    this._averageSample.rotation,
                    pose.rotation,
                    weight
                )
            );
            if (this._stableSamples < MinimumStableSamples)
            {
                return;
            }

            Transform reference = this._reference.Center;
            Pose localMarker = new Pose(
                this._roomRoot.InverseTransformPoint(reference.position),
                Quaternion.Inverse(this._roomRoot.rotation) * reference.rotation
            );
            Pose roomPose = AlignRoom(localMarker, this._averageSample);
            this._roomRoot.SetPositionAndRotation(
                roomPose.position,
                roomPose.rotation
            );
            this._roomRoot.gameObject.SetActive(true);
            this._captureRequested = false;
            this._hasCalibration = true;
            this._confirmation.Play();
            Debug.Log("[QR Calibration] Alignment accepted.", this);
        }

        /// <summary>Maps the configured marker pose onto its tracked pose.</summary>
        /// <param name="localMarker">The known marker pose in the room.</param>
        /// <param name="trackedMarker">The observed world-space marker pose.</param>
        /// <returns>The rigid pose of the room in tracking space.</returns>
        internal static Pose AlignRoom(Pose localMarker, Pose trackedMarker)
        {
            Quaternion rotation =
                trackedMarker.rotation
                * Quaternion.Inverse(localMarker.rotation);
            return new Pose(
                trackedMarker.position - (rotation * localMarker.position),
                rotation
            );
        }

        /// <summary>Displays calibration and optional control marker feedback.</summary>
        /// <param name="seesReference">Whether the reference was observed.</param>
        /// <param name="width">The measured reference width in meters.</param>
        private void UpdateReadout(bool seesReference, float width)
        {
            string status;
            if (!this._tracker.TrackerConfiguration.QRCodeTrackingEnabled)
            {
                status = "Autorisez les données spatiales pour activer le QR";
            }
            else if (!this._captureRequested)
            {
                status = "✓ CALIBRATION EFFECTUÉE";
            }
            else if (seesReference)
            {
                status =
                    $"Gardez le marqueur A en vue  {this._stableSamples}/{MinimumStableSamples}";
            }
            else
            {
                status = "Visez le marqueur A fixé au mur";
            }

            string referenceWidth = string.Empty;
            if (seesReference)
            {
                referenceWidth =
                    $"QR A · largeur {ToMillimeters(width)} / {ToMillimeters(this._reference.EdgeMeters)}\n";
            }
            string control = string.Empty;
            if (
                this._hasCalibration
                && this._check?.Center != null
                && this.TryObserve(this._check, out Pose checkPose, out _)
            )
            {
                float error = Vector3.Distance(
                    this._check.Center.position,
                    checkPose.position
                );
                string result =
                    error <= ValidationTargetMeters ? "≤ 10 mm" : "> 10 mm";
                control =
                    $"Marqueur B · écart {ToMillimeters(error)}  ({result})\n";
            }

            this._readout.color = this._captureRequested
                ? Color.white
                : new Color(0.35f, 1f, 0.63f);
            this._readout.text =
                $"{status}\n{referenceWidth}{control}A/X  Recaler     B/Y  Réinitialiser";
        }

        /// <summary>Formats a distance in millimeters for the readout.</summary>
        /// <param name="meters">The distance in meters.</param>
        /// <returns>The formatted distance.</returns>
        private static string ToMillimeters(float meters)
        {
            return $"{meters * MillimetersPerMeter:F0} mm";
        }

        /// <summary>A vertical QR marker with a known pose in the room.</summary>
        [Serializable]
        private sealed class Marker
        {
            [Tooltip(
                "Exact QR payload, including the game and room identifiers."
            )]
            public string Payload;

            [Tooltip("The symbol center, with local Z facing into the room.")]
            public Transform Center;

            [Tooltip(
                "Printed symbol width in meters, excluding the white margin."
            )]
            [Min(0.001f)]
            public float EdgeMeters;
        }
    }
}
