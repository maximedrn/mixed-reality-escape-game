namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Tracks the frame spanned by two grips on the same item.
    /// </summary>
    internal sealed class HandPairPose
    {
        private Pose _first;
        private Pose _second;
        private Pose _item;
        private Quaternion _frame;
        private float _minimum;

        /// <summary>
        /// Gets a value indicating whether both anchors are captured.
        /// </summary>
        internal bool Active { get; private set; }

        /// <summary>
        /// Captures the existing pose before the second hand joins.
        /// </summary>
        /// <param name="first">Primary contact and wrist orientation.</param>
        /// <param name="second">
        /// Supporting contact and wrist orientation.
        /// </param>
        /// <param name="item">The current physical item pose.</param>
        /// <returns>Whether the hands can define a stable axis.</returns>
        internal bool Bind(Pose first, Pose second, Pose item)
        {
            this._minimum = GameConfiguration.Float(
                SettingId.Ui_Hands_TwoHandSpan
            );
            Vector3 axis = second.position - first.position;
            if (axis.sqrMagnitude < this._minimum * this._minimum)
            {
                return false;
            }

            Vector3 up = Vector3.ProjectOnPlane(
                first.rotation * Vector3.up,
                axis
            );
            if (up.sqrMagnitude < UnitConstants.Half * UnitConstants.Half)
            {
                up = Vector3.ProjectOnPlane(
                    first.rotation * Vector3.right,
                    axis
                );
            }

            this._first = first;
            this._second = second;
            this._item = item;
            this._frame = Quaternion.LookRotation(axis, up);
            this.Active = true;
            return true;
        }

        /// <summary>
        /// Clears the combined grip without changing the item.
        /// </summary>
        internal void Clear() => this.Active = false;

        /// <summary>
        /// Moves and twists the item around the current contact pair.
        /// </summary>
        /// <param name="first">Primary contact and wrist orientation.</param>
        /// <param name="second">
        /// Supporting contact and wrist orientation.
        /// </param>
        /// <param name="result">The resolved world pose, when stable.</param>
        /// <returns>Whether the current pair has enough separation.</returns>
        internal bool TryPose(Pose first, Pose second, out Pose result)
        {
            Vector3 axis = second.position - first.position;
            result = default;
            if (
                !this.Active
                || axis.sqrMagnitude < this._minimum * this._minimum
            )
            {
                return false;
            }

            Vector3 reference = this._frame * Vector3.up;
            Quaternion a =
                first.rotation * Quaternion.Inverse(this._first.rotation);
            Quaternion b =
                second.rotation * Quaternion.Inverse(this._second.rotation);
            Vector3 up = Vector3.ProjectOnPlane(
                (a * reference) + (b * reference),
                axis
            );
            if (up.sqrMagnitude < UnitConstants.Half * UnitConstants.Half)
            {
                Quaternion swing = Quaternion.FromToRotation(
                    this._second.position - this._first.position,
                    axis
                );
                up = swing * reference;
            }

            Quaternion turn =
                Quaternion.LookRotation(axis, up)
                * Quaternion.Inverse(this._frame);
            Vector3 home =
                (this._first.position + this._second.position)
                * UnitConstants.Half;
            Vector3 center =
                (first.position + second.position) * UnitConstants.Half;
            result = new Pose(
                center + (turn * (this._item.position - home)),
                turn * this._item.rotation
            );
            return true;
        }
    }
}
