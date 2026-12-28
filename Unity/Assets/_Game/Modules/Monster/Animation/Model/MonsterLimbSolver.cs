namespace Project.Monster
{
    using System;
    using UnityEngine;

    /// <summary>Solves a two-segment limb with fixed lengths.</summary>
    public static class MonsterLimbSolver
    {
        /// <summary>Finds the elbow and reachable hand position.</summary>
        /// <param name="root">The shoulder position.</param>
        /// <param name="middle">The animated elbow position.</param>
        /// <param name="end">The animated wrist position.</param>
        /// <param name="target">The desired wrist position.</param>
        /// <param name="epsilon">Reach tolerance in meters.</param>
        /// <param name="joint">The solved elbow.</param>
        /// <param name="tip">The reachable wrist position.</param>
        /// <returns>Whether a valid limb was solved.</returns>
        public static bool TrySolve(
            Vector3 root,
            Vector3 middle,
            Vector3 end,
            Vector3 target,
            float epsilon,
            out Vector3 joint,
            out Vector3 tip
        ) =>
            TrySolveWithPole(
                root,
                middle,
                end,
                (target, Vector3.zero),
                epsilon,
                out joint,
                out tip
            );

        /// <summary>Solves a limb using a preferred bend plane.</summary>
        /// <param name="root">The shoulder or hip position.</param>
        /// <param name="middle">The elbow or knee position.</param>
        /// <param name="end">The wrist or ankle position.</param>
        /// <param name="goal">Target point and bend direction.</param>
        /// <param name="epsilon">Minimum joint distance in metres.</param>
        /// <param name="joint">The solved elbow or knee.</param>
        /// <param name="tip">The reachable wrist or ankle.</param>
        /// <returns>Whether a valid limb was solved.</returns>
        public static bool TrySolveWithPole(
            Vector3 root,
            Vector3 middle,
            Vector3 end,
            (Vector3 Position, Vector3 Pole) goal,
            float epsilon,
            out Vector3 joint,
            out Vector3 tip
        )
        {
            joint = middle;
            tip = end;
            float upper = Vector3.Distance(root, middle);
            float lower = Vector3.Distance(middle, end);
            Vector3 path = goal.Position - root;
            float distance = path.magnitude;
            if (upper <= epsilon || lower <= epsilon || distance <= epsilon)
            {
                return false;
            }

            Vector3 axis = path / distance;
            float reach = Mathf.Clamp(
                distance,
                Mathf.Abs(upper - lower) + epsilon,
                upper + lower - epsilon
            );

            // Preserve the animated bend plane when the hand changes target.
            Vector3 oldAxis = end - root;
            Vector3 pole =
                goal.Pole.sqrMagnitude > epsilon * epsilon
                    ? goal.Pole
                    : Vector3.ProjectOnPlane(middle - root, oldAxis);
            pole = Vector3.ProjectOnPlane(pole, axis);
            if (pole.sqrMagnitude <= epsilon * epsilon)
            {
                pole = Vector3.ProjectOnPlane(Vector3.down, axis);
            }

            if (pole.sqrMagnitude <= epsilon * epsilon)
            {
                pole = Vector3.ProjectOnPlane(Vector3.right, axis);
            }

            float along =
                ((upper * upper) + (reach * reach) - (lower * lower))
                / (Constants.MonsterContactConstants.CosineDivisor * reach);
            float height = Mathf.Sqrt(
                Mathf.Max(0f, (upper * upper) - (along * along))
            );
            joint = root + (axis * along) + (pole.normalized * height);
            tip = root + (axis * reach);
            return true;
        }

        /// <summary>Matches a joint across FBX namespace variants.</summary>
        /// <param name="bones">The rig hierarchy.</param>
        /// <param name="name">The joint's anatomical suffix.</param>
        /// <returns>The matching transform, if available.</returns>
        internal static Transform Find(Transform[] bones, string name) =>
            Array.Find(
                bones,
                bone => bone.name.EndsWith(name, StringComparison.Ordinal)
            );

        /// <summary>Applies rotations around the actual pivots.</summary>
        /// <param name="upper">The thigh or upper arm.</param>
        /// <param name="lower">The shin or forearm.</param>
        /// <param name="end">The foot or hand.</param>
        /// <param name="joint">The solved middle joint position.</param>
        /// <param name="tip">The solved end position.</param>
        /// <param name="rotation">The desired end orientation.</param>
        internal static void Apply(
            Transform upper,
            Transform lower,
            Transform end,
            Vector3 joint,
            Vector3 tip,
            Quaternion rotation
        )
        {
            upper.rotation =
                Quaternion.FromToRotation(
                    lower.position - upper.position,
                    joint - upper.position
                ) * upper.rotation;
            lower.rotation =
                Quaternion.FromToRotation(
                    end.position - lower.position,
                    tip - lower.position
                ) * lower.rotation;
            end.rotation = rotation;
        }
    }
}
