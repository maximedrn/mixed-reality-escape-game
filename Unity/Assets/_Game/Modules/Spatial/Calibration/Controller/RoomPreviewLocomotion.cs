namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>
    /// Controller exploration through a localized room using MRUK's supported
    /// tracking offset.
    /// </summary>
    internal sealed class RoomPreviewLocomotion
    {
        private readonly MRUK _mruk;
        private readonly OVRCameraRig _rig;
        private readonly Matrix4x4 _calibratedOffset;
        private readonly List<Vector2[]> _floorOutlines = new();
        private bool _turned;
        private bool _displaced;
        private MRUKRoom _floorRoom;

        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="RoomPreviewLocomotion"/> class.
        /// </summary>
        /// <param name="mruk">The MRUK.</param>
        /// <param name="rig">The rig.</param>
        internal RoomPreviewLocomotion(MRUK mruk, OVRCameraRig rig)
        {
            this._mruk = mruk;
            this._rig = rig;
            this._calibratedOffset = mruk.TrackingSpaceOffset;
        }

        /// <summary>Gets a value indicating whether displaced.</summary>
        internal bool IsDisplaced => this._displaced;

        /// <summary>
        /// Updates the room preview locomotion for the current frame.
        /// </summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="visible">Whether the object is visible.</param>
        internal void Update(MRUKRoom room, bool visible)
        {
            if (
                OVRInput.GetDown(
                    OVRInput.Button.Two,
                    OVRInput.Controller.RTouch
                )
            )
            {
                this.Reset();
            }

            if (
                !visible
                || !room
                || !this._rig
                || !this._mruk.IsWorldLockActive
            )
            {
                this.Reset();
                return;
            }

            Transform head = this._rig.centerEyeAnchor;
            this.UpdateFloor(room);
            Vector2 stick = OVRInput.Get(
                OVRInput.Axis2D.PrimaryThumbstick,
                OVRInput.Controller.LTouch
            );
            Vector2 rightStick = OVRInput.Get(
                OVRInput.Axis2D.PrimaryThumbstick,
                OVRInput.Controller.RTouch
            );
            if (
                stick.magnitude
                <= GameConfiguration.Float(
                    SettingId.Room_Locomotion_Update_Value
                )
            )
            {
                stick = new Vector2(0f, rightStick.y);
            }

            if (
                stick.magnitude
                > GameConfiguration.Float(
                    SettingId.Room_Locomotion_Update_Value2
                )
            )
            {
                Vector3 forward = Vector3
                    .ProjectOnPlane(head.forward, Vector3.up)
                    .normalized;
                if (
                    forward.sqrMagnitude
                    < GameConfiguration.Float(
                        SettingId.Room_Locomotion_Update_Value3
                    )
                )
                {
                    forward = Vector3
                        .ProjectOnPlane(this._rig.transform.forward, Vector3.up)
                        .normalized;
                }

                Vector3 right = Vector3.Cross(Vector3.up, forward);
                Vector3 delta =
                    Vector3.ClampMagnitude(
                        (forward * stick.y) + (right * stick.x),
                        1f
                    )
                    * (
                        GameConfiguration.Float(
                            SettingId.Room_Locomotion_Update_Delta
                        )
                        * Mathf.Min(
                            Time.unscaledDeltaTime,
                            GameConfiguration.Float(
                                SettingId.Room_Locomotion_Update_Delta2
                            )
                        )
                    );

                // Clamp against the same floor polygons used for visible walls,
                // rather than the
                // native real-world localization test. Never reset a virtual
                // step at a wall.
                Vector3 destination = this.ClampToFloor(
                    head.position + delta,
                    room.GetRoomBounds()
                );
                this.Translate(
                    Vector3.ClampMagnitude(
                        destination - head.position,
                        delta.magnitude
                    )
                );
            }

            float turn = rightStick.x;
            if (
                Mathf.Abs(turn)
                < GameConfiguration.Float(
                    SettingId.Room_Locomotion_Update_Value4
                )
            )
            {
                this._turned = false;
            }

            if (
                !this._turned
                && Mathf.Abs(turn)
                    > GameConfiguration.Float(
                        SettingId.Room_Locomotion_Update_Value5
                    )
            )
            {
                this._turned = true;
                Vector3 pivot = head.position;
                float rotationInput =
                    Mathf.Sign(turn)
                    * GameConfiguration.Float(
                        SettingId.Room_Locomotion_Update_Rotation
                    );
                Matrix4x4 rotation = Matrix4x4.Rotate(
                    Quaternion.Euler(0f, rotationInput, 0f)
                );
                this._mruk.TrackingSpaceOffset =
                    Matrix4x4.Translate(pivot)
                    * rotation
                    * Matrix4x4.Translate(-pivot)
                    * this._mruk.TrackingSpaceOffset;
                this._displaced = true;
            }
        }

        /// <summary>
        /// Restores the room preview locomotion to its initial state.
        /// </summary>
        internal void Reset()
        {
            this._floorRoom = null;
            if (!this._displaced)
            {
                return;
            }

            this._mruk.TrackingSpaceOffset = this._calibratedOffset;
            this._displaced = false;
            this._turned = false;
            Debug.Log(GameConfiguration.Text(TextId.Room_Locomotion_Restored));
        }

        /// <summary>Computes translate.</summary>
        /// <param name="delta">The delta.</param>
        private void Translate(Vector3 delta)
        {
            if (
                delta.sqrMagnitude
                < GameConfiguration.Float(
                    SettingId.Room_Locomotion_Translate_Value
                )
            )
            {
                return;
            }

            if (!this._displaced)
            {
                Debug.Log(
                    GameConfiguration.Text(TextId.Room_Locomotion_Enabled)
                );
            }

            this._mruk.TrackingSpaceOffset =
                Matrix4x4.Translate(delta) * this._mruk.TrackingSpaceOffset;
            this._displaced = true;
        }

        /// <summary>Updates floor.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        private void UpdateFloor(MRUKRoom room)
        {
            if (this._floorRoom == room)
            {
                return;
            }

            this._floorRoom = room;
            this._floorOutlines.Clear();
            foreach (MRUKAnchor floor in room.FloorAnchors)
            {
                if (
                    floor.PlaneBoundary2D.Count
                    < GameConfiguration.Integer(
                        SettingId.Room_Locomotion_UpdateFloor_Value
                    )
                )
                {
                    continue;
                }

                Vector2[] polygon = new Vector2[floor.PlaneBoundary2D.Count];
                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector3 world = floor.transform.TransformPoint(
                        floor.PlaneBoundary2D[i]
                    );
                    polygon[i] = new Vector2(world.x, world.z);
                }

                this._floorOutlines.Add(polygon);
            }

            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Locomotion_FloorCount,
                    this._floorOutlines.Count
                )
            );
        }

        /// <summary>Clamps to floor.</summary>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="bounds">The spatial bounds of the geometry.</param>
        /// <returns>The resulting vector 3.</returns>
        private Vector3 ClampToFloor(Vector3 target, Bounds bounds)
        {
            if (this._floorOutlines.Count == 0)
            {
                return new Vector3(
                    Mathf.Clamp(target.x, bounds.min.x, bounds.max.x),
                    target.y,
                    Mathf.Clamp(target.z, bounds.min.z, bounds.max.z)
                );
            }

            Vector2 point = new(target.x, target.z);
            Vector2 nearest = point;
            float bestDistance = float.PositiveInfinity;
            foreach (Vector2[] polygon in this._floorOutlines)
            {
                bool inside = false;
                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector2 a = polygon[i],
                        b = polygon[(i + 1) % polygon.Length];
                    Vector2 edge = b - a;
                    UpdateNearestEdge(a, edge);

                    if (
                        (a.y > point.y) != (b.y > point.y)
                        && point.x
                            < ((b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                                + a.x
                    )
                    {
                        inside = !inside;
                    }
                }

                if (inside)
                {
                    return target;
                }
            }

            return new Vector3(nearest.x, target.y, nearest.y);

            void UpdateNearestEdge(Vector2 a, Vector2 edge)
            {
                if (
                    edge.sqrMagnitude
                    > GameConfiguration.Float(
                        SettingId.Room_Locomotion_ClampToFloor_Value
                    )
                )
                {
                    Vector2 closest =
                        a
                        + (
                            edge
                            * Mathf.Clamp01(
                                Vector2.Dot(point - a, edge) / edge.sqrMagnitude
                            )
                        );
                    float distance = (point - closest).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        nearest = closest;
                    }
                }
            }
        }
    }
}
