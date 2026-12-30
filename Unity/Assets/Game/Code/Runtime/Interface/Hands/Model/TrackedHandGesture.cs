namespace Project.Interface
{
    using System;
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Interactions.Constants;
    using Project.Interface.Constants;
    using UnityEngine;

    /// <summary>
    /// Converts a valid Quest hand skeleton into normalized classifier
    /// features.
    /// </summary>
    internal sealed class TrackedHandGesture
    {
        private readonly float[] _pose = new float[
            HandGestureConstants.PoseFeatureCount
        ];

        private readonly float[] _motion = new float[
            HandGestureConstants.MotionFeatureCount
        ];

        private readonly Vector3[] _tips = new Vector3[
            HandGestureConstants.FingerCount + 1
        ];

        private Vector3 _previousRelative;
        private float _previousTime;
        private bool _hasPrevious;
        private float _nextClassification;
        private HandGesture _classified;

        /// <summary>
        /// Gets the currently recognized finger configuration.
        /// </summary>
        internal HandGesture Gesture { get; private set; }

        /// <summary>Gets the head-relative wrist movement.</summary>
        internal HandMotion Motion { get; private set; }

        /// <summary>Gets the valid tracked wrist pose.</summary>
        internal Pose Wrist { get; private set; }

        /// <summary>Gets the index fingertip in world coordinates.</summary>
        internal Vector3 IndexTip { get; private set; }

        /// <summary>Gets the thumb fingertip in world coordinates.</summary>
        internal Vector3 ThumbTip { get; private set; }

        /// <summary>Gets the contact pads in world space.</summary>
        internal ReadOnlySpan<Vector3> Fingertips =>
            this.Tracked ? this._tips : default;

        /// <summary>
        /// Gets a value indicating whether the latest skeleton is valid.
        /// </summary>
        internal bool Tracked { get; private set; }

        /// <summary>
        /// Reads the tracked joints and classifies both pose and movement.
        /// </summary>
        /// <param name="hand">The valid Quest hand source.</param>
        /// <param name="wrist">The tracked wrist pose.</param>
        /// <param name="head">
        /// The headset transform defining player-relative directions.
        /// </param>
        /// <param name="now">The time of the sample in seconds.</param>
        /// <returns>
        /// Whether a complete and valid skeleton was sampled.
        /// </returns>
        internal bool TrySample(
            Hand hand,
            Pose wrist,
            Transform head,
            float now
        )
        {
            bool classify =
                !this._hasPrevious || now >= this._nextClassification;
            if (
                !this.TryReadPose(
                    hand,
                    wrist.position,
                    classify,
                    out bool features
                )
            )
            {
                this.Reset();
                return false;
            }

            if (classify)
            {
                if (features)
                {
                    this.ClassifyPose();
                }
                else
                {
                    this._classified = HandGesture.Unknown;
                }

                this._nextClassification =
                    now
                    + GameConfiguration.Float(
                        SettingId.Ui_Hands_Knn_SamplePeriod
                    );
            }

            bool held = this.Gesture == HandGesture.PinchIndex;
            float pinch = GameConfiguration.Float(
                held
                    ? SettingId.Ui_Hands_IndexTrackingRelease
                    : SettingId.Ui_Hands_IndexPinchGap
            );
            float margin = GameConfiguration.Float(
                SettingId.Ui_Hands_PinchFingerMargin
            );
            this.Gesture = this._classified;
            if (HandItemController.IsIndexContact(this._tips, pinch, margin))
            {
                this.Gesture = HandGesture.PinchIndex;
            }
            else if (this.Gesture == HandGesture.PinchIndex)
            {
                this.Gesture = HandGesture.Unknown;
            }

            this.Wrist = wrist;
            this.Tracked = true;
            this.UpdateMotion(wrist.position, head, now, classify);
            return true;
        }

        /// <summary>Clears pose and movement history.</summary>
        internal void Reset()
        {
            this.Gesture = this._classified = HandGesture.Unknown;
            this.Motion = HandMotion.Unknown;
            this._hasPrevious = false;
            this.Tracked = false;
        }

        /// <summary>Classifies the most recent normalized pose.</summary>
        private void ClassifyPose()
        {
            int neighbors = GameConfiguration.Integer(
                SettingId.Ui_Hands_Knn_Neighbors
            );
            float contact = GameConfiguration.Float(
                SettingId.Ui_Hands_Knn_ContactLimit
            );
            bool webcam =
                GameConfiguration.Integer(SettingId.Ui_Hands_Knn_WebcamProfile)
                == 1;
            float radius = GameConfiguration.Float(
                webcam
                    ? SettingId.Ui_Hands_Knn_WebcamDistance
                    : SettingId.Ui_Hands_Knn_PoseDistance
            );
            if (webcam)
            {
                this._classified = HandGestureClassifier.ClassifyWebcamPose(
                    this._pose,
                    neighbors,
                    radius,
                    contact
                );
            }
            else
            {
                this._classified = HandGestureClassifier.ClassifyPose(
                    this._pose,
                    neighbors,
                    radius,
                    contact
                );
            }
        }

        /// <summary>
        /// Reads the same distal joints used by the MicroGEXT training data.
        /// </summary>
        /// <param name="hand">The tracked Quest hand.</param>
        /// <param name="wrist">The wrist position in world space.</param>
        /// <param name="classify">Whether to sample the KNN features.</param>
        /// <param name="features">Whether KNN inputs are valid.</param>
        /// <returns>Whether the required joints are valid.</returns>
        private bool TryReadPose(
            Hand hand,
            Vector3 wrist,
            bool classify,
            out bool features
        )
        {
            features = classify;
            if (!hand.GetJointPose(HandJointId.HandThumbTip, out Pose thumb))
            {
                return false;
            }

            this.ThumbTip = thumb.position;
            this._tips[0] = thumb.position;
            float size = 0f;
            int pad = 1;
            foreach (
                (
                    HandJointId End,
                    HandJointId Tip,
                    int Extension,
                    int Distance
                ) finger in HandTrackingConstants.Fingers
            )
            {
                bool index =
                    finger.Extension == HandGestureConstants.IndexExtension;
                if (!hand.GetJointPose(finger.Tip, out Pose tip))
                {
                    if (index)
                    {
                        return false;
                    }

                    // A hidden little finger must not kill UI or a locked grip.
                    this._tips[pad++] = Vector3.positiveInfinity;
                    features = false;
                    continue;
                }

                this._tips[pad++] = tip.position;
                if (index)
                {
                    this.IndexTip = tip.position;
                }

                if (!classify)
                {
                    continue;
                }

                if (!hand.GetJointPose(finger.End, out Pose distal))
                {
                    features = false;
                    continue;
                }

                size += Vector3.Distance(distal.position, tip.position);
                this._pose[finger.Extension] = Vector3.Distance(
                    wrist,
                    tip.position
                );
                this._pose[finger.Distance] = Vector3.Distance(
                    thumb.position,
                    tip.position
                );
            }

            features = features && this.NormalizePose(size);
            return true;
        }

        /// <summary>Scales pose features by mean digit length.</summary>
        /// <param name="sum">Sum of the observed distal digit lengths.</param>
        /// <returns>Whether the observed hand scale is valid.</returns>
        private bool NormalizePose(float sum)
        {
            float size = sum / HandGestureConstants.FingerCount;
            if (
                size
                < GameConfiguration.Float(
                    SettingId.Ui_Hands_Knn_MinFingerLength
                )
            )
            {
                return false;
            }

            foreach (
                (
                    HandJointId End,
                    HandJointId Tip,
                    int Extension,
                    int Distance
                ) finger in HandTrackingConstants.Fingers
            )
            {
                this._pose[finger.Extension] = Mathf.Clamp01(
                    this._pose[finger.Extension]
                        / (size * HandGestureConstants.ReachScale)
                );
                this._pose[finger.Distance] = Mathf.Clamp01(
                    this._pose[finger.Distance]
                        / (size * HandGestureConstants.ContactScale)
                );
            }

            return true;
        }

        /// <summary>
        /// Classifies head-relative wrist velocity using the motion training
        /// examples.
        /// </summary>
        /// <param name="position">
        /// The measured wrist position in world space.
        /// </param>
        /// <param name="head">
        /// The headset transform defining the local axes.
        /// </param>
        /// <param name="now">The current sample time.</param>
        /// <param name="classify">Whether to classify motion.</param>
        private void UpdateMotion(
            Vector3 position,
            Transform head,
            float now,
            bool classify
        )
        {
            float elapsed = now - this._previousTime;
            bool continuous =
                this._hasPrevious
                && elapsed > 0f
                && elapsed
                    <= GameConfiguration.Float(
                        SettingId.Ui_Hands_Knn_MaxSampleGap
                    );
            Vector3 relative = head.InverseTransformPoint(position);
            Vector3 local = continuous
                ? (relative - this._previousRelative) / elapsed
                : Vector3.zero;
            this._previousRelative = relative;
            this._previousTime = now;
            this._hasPrevious = true;

            // Do not turn a tracking gap into a phantom rapid movement.
            if (!continuous)
            {
                this.Motion = HandMotion.Unknown;
                return;
            }

            if (!classify)
            {
                return;
            }

            // Head-relative displacement prevents ordinary walking from being
            // interpreted as a deliberate hand swipe.
            if (
                local.magnitude
                < GameConfiguration.Float(SettingId.Ui_Hands_Knn_MinMotionSpeed)
            )
            {
                this.Motion = HandMotion.Stationary;
                return;
            }

            Vector3 direction = local.normalized;
            this._motion[HandGestureConstants.MotionX] = direction.x;
            this._motion[HandGestureConstants.MotionY] = direction.y;
            this._motion[HandGestureConstants.MotionZ] = direction.z;
            this.Motion = HandGestureClassifier.ClassifyMotion(
                this._motion,
                GameConfiguration.Integer(SettingId.Ui_Hands_Knn_Neighbors),
                GameConfiguration.Float(SettingId.Ui_Hands_Knn_MotionDistance)
            );
        }
    }
}
