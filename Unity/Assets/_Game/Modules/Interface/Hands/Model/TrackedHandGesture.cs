namespace Project.Interface
{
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

        private Vector3 _previousWrist;
        private Vector3 _previousRelative;
        private float _previousTime;
        private bool _hasPrevious;

        /// <summary>
        /// Gets the currently recognized finger configuration.
        /// </summary>
        internal HandGesture Gesture { get; private set; }

        /// <summary>Gets the head-relative wrist movement.</summary>
        internal HandMotion Motion { get; private set; }

        /// <summary>
        /// Gets the wrist velocity in world coordinates, in meters per second.
        /// </summary>
        internal Vector3 Velocity { get; private set; }

        /// <summary>
        /// Gets the pointing direction of the tracked index finger.
        /// </summary>
        internal Vector3 IndexDirection { get; private set; }

        /// <summary>Gets the valid tracked wrist pose.</summary>
        internal Pose Wrist { get; private set; }

        /// <summary>Gets the index fingertip in world coordinates.</summary>
        internal Vector3 IndexTip { get; private set; }

        /// <summary>Gets the thumb fingertip in world coordinates.</summary>
        internal Vector3 ThumbTip { get; private set; }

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
            if (!this.TryReadPose(hand, wrist.position))
            {
                this.Reset();
                return false;
            }

            int neighbors = GameConfiguration.Integer(
                SettingId.Ui_Hands_Knn_Neighbors
            );
            this.Gesture = HandGestureClassifier.ClassifyPose(
                this._pose,
                neighbors,
                GameConfiguration.Float(SettingId.Ui_Hands_Knn_PoseDistance),
                GameConfiguration.Float(SettingId.Ui_Hands_Knn_ContactLimit)
            );
            this.Wrist = wrist;
            this.Tracked = true;
            this.UpdateMotion(wrist.position, head, now, neighbors);
            return true;
        }

        /// <summary>
        /// Clears pose and movement history after loss of tracking or a hand
        /// change.
        /// </summary>
        internal void Reset()
        {
            this.Gesture = HandGesture.Unknown;
            this.Motion = HandMotion.Unknown;
            this.Velocity = Vector3.zero;
            this.IndexDirection = Vector3.zero;
            this._hasPrevious = false;
            this.Tracked = false;
        }

        /// <summary>
        /// Reads the same distal joints used by the MicroGEXT training data.
        /// </summary>
        /// <param name="hand">The tracked Quest hand.</param>
        /// <param name="wrist">The wrist position in world space.</param>
        /// <returns>Whether all required joints are valid.</returns>
        private bool TryReadPose(Hand hand, Vector3 wrist)
        {
            if (!hand.GetJointPose(HandJointId.HandThumbTip, out Pose thumb))
            {
                return false;
            }

            float size = 0f;
            foreach (
                (
                    HandJointId End,
                    HandJointId Tip,
                    int Extension,
                    int Distance
                ) finger in HandTrackingConstants.Fingers
            )
            {
                if (
                    !hand.GetJointPose(finger.End, out Pose distal)
                    || !hand.GetJointPose(finger.Tip, out Pose tip)
                )
                {
                    return false;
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
                if (finger.Extension == HandGestureConstants.IndexExtension)
                {
                    this.IndexTip = tip.position;
                    this.IndexDirection = (
                        tip.position - distal.position
                    ).normalized;
                }
            }

            size /= HandGestureConstants.FingerCount;
            if (
                size
                < GameConfiguration.Float(
                    SettingId.Ui_Hands_Knn_MinFingerLength
                )
            )
            {
                return false;
            }

            this.ThumbTip = thumb.position;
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
        /// <param name="neighbors">The configured neighbor count.</param>
        private void UpdateMotion(
            Vector3 position,
            Transform head,
            float now,
            int neighbors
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
            this.Velocity = continuous
                ? (position - this._previousWrist) / elapsed
                : Vector3.zero;
            Vector3 relative = head.InverseTransformPoint(position);
            Vector3 local = continuous
                ? (relative - this._previousRelative) / elapsed
                : Vector3.zero;
            this._previousRelative = relative;
            this._previousWrist = position;
            this._previousTime = now;
            this._hasPrevious = true;

            // Do not turn a tracking gap into a phantom rapid movement.
            if (!continuous)
            {
                this.Motion = HandMotion.Unknown;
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
                neighbors,
                GameConfiguration.Float(SettingId.Ui_Hands_Knn_MotionDistance)
            );
        }
    }
}
