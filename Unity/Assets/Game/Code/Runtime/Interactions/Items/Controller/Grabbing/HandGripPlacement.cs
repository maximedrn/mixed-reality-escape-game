namespace Project.Interactions
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Calculates a stable wrist-relative pose at pickup.</summary>
    internal static class HandGripPlacement
    {
        /// <summary>Fits the grasp to the object's authored contact.</summary>
        /// <param name="grip">The selected object's contact geometry.</param>
        /// <param name="wrist">The tracked frame at pickup.</param>
        /// <param name="worldPalm">Center of the player's palm.</param>
        /// <param name="web">Gap between the thumb and index bases.</param>
        /// <param name="pinch">Midpoint of the tracked thumb and index.</param>
        /// <param name="left">
        /// Whether the grab is made with the left hand.
        /// </param>
        /// <returns>
        /// The held position and rotation relative to the wrist.
        /// </returns>
        internal static Pose InWrist(
            ObjectGrip grip,
            Pose wrist,
            Vector3 worldPalm,
            Vector3? web,
            Vector3? pinch,
            bool left
        )
        {
            Vector3 normal = left ? Vector3.up : Vector3.down;
            Quaternion rotation = Quaternion.LookRotation(
                Vector3.forward,
                -normal
            );
            Quaternion inverse = Quaternion.Inverse(wrist.rotation);
            Vector3 palm = inverse * (worldPalm - wrist.position);
            if (grip.TryFingerAnchor(out Pose ring))
            {
                Vector3 target =
                    inverse * ((pinch ?? web ?? worldPalm) - wrist.position);
                if (grip.SeatsSpine)
                {
                    rotation = SpineRotation(target - palm, normal);
                }
                else
                {
                    Vector3 axis = ring.rotation * Vector3.forward;
                    rotation = Orient(rotation, axis, target - palm, normal);
                }

                return new Pose(target - (rotation * ring.position), rotation);
            }

            Vector3 center = grip.GripCenter();
            if (grip.TryCapAxis(center, out Vector3 cap))
            {
                Vector3 direction = web is Vector3 gap
                    ? inverse * (gap - worldPalm)
                    : palm;
                rotation = Orient(rotation, cap, direction, normal);
            }

            float depth = GameConfiguration.Float(
                SettingId.Ui_Hands_PalmGripDepth
            );
            Vector3 offset = palm + (normal * depth) - (rotation * center);
            return new Pose(offset, rotation);
        }

        /// <summary>Places the covers on opposite sides of the pinch.</summary>
        /// <param name="direction">Direction from the palm to the grip.</param>
        /// <param name="normal">Wrist-space normal for this hand.</param>
        /// <returns>Rotation with the binding inward and the pages outward.</returns>
        private static Quaternion SpineRotation(
            Vector3 direction,
            Vector3 normal
        )
        {
            Vector3 outward = Vector3
                .ProjectOnPlane(direction, normal)
                .normalized;
            if (outward == Vector3.zero)
            {
                outward = Vector3.forward;
            }

            return Quaternion.LookRotation(
                outward,
                Vector3.Cross(outward, normal)
            );
        }

        /// <summary>
        /// Aligns the object's long axis within the palm plane.
        /// </summary>
        /// <param name="rotation">The default held rotation.</param>
        /// <param name="axis">The object-local axis to orient.</param>
        /// <param name="direction">
        /// The desired direction in wrist space.
        /// </param>
        /// <param name="normal">The normal to the palm plane.</param>
        /// <returns>The corresponding held rotation.</returns>
        private static Quaternion Orient(
            Quaternion rotation,
            Vector3 axis,
            Vector3 direction,
            Vector3 normal
        )
        {
            Vector3 alongPalm = Vector3.ProjectOnPlane(direction, normal);
            return alongPalm.sqrMagnitude > 0f
                ? Quaternion.FromToRotation(rotation * axis, alongPalm)
                    * rotation
                : rotation;
        }
    }
}
