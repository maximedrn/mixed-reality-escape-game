namespace Project.Interface
{
    using System;
    using Project.Core.Configuration;
    using Project.Interface.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>
    /// Room-relative pause boundary and collision-aware placement of the
    /// summoned lectern.
    /// </summary>
    internal sealed class GrimoirePauseZone
    {
        private readonly Collider[] _overlaps = new Collider[
            GrimoirePauseZoneConstants.OverlapsOverlaps
        ];

        private readonly RaycastHit[] _rays = new RaycastHit[
            GrimoirePauseZoneConstants.RaysRays
        ];

        private readonly Vector3[] _circle = new Vector3[
            GrimoirePauseZoneConstants.CircleCircle
        ];

        private MaterialPropertyBlock _properties;
        private FixedRoomAlignment _alignment;
        private LineRenderer _ring;
        private Vector3 _center;
        private float _floor;

        /// <summary>Gets the radius.</summary>
        public static float Radius =>
            GameConfiguration.Float(SettingId.Ui_PauseZone_Radius);

        /// <summary>Gets a value indicating whether active.</summary>
        public bool Active { get; private set; }

        /// <summary>Computes begin.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="head">The head.</param>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        public void Begin(
            FixedRoomAlignment room,
            Transform head,
            Material material
        )
        {
            this._alignment = room;
            Transform content = room.ContentTransform;
            this._center = content.InverseTransformPoint(head.position);
            this._floor = content.TryGetComponent<RoomSnapshotPreview>(
                out RoomSnapshotPreview snapshot
            )
                ? snapshot.RoomBounds.min.y
                : 0f;
            this._center.y =
                this._floor
                + GameConfiguration.Float(SettingId.Ui_PauseZone_Begin_Y);
            if (!this._ring)
            {
                this._ring = new GameObject(
                    GrimoirePauseZoneConstants.PausePerimeter
                ).AddComponent<LineRenderer>();
                this._ring.sharedMaterial = material;
                this._ring.useWorldSpace = false;
                this._ring.loop = true;
                this._ring.positionCount = this._circle.Length;
                this._ring.startWidth = this._ring.endWidth =
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_Begin_EndWidth
                    );
                this._ring.shadowCastingMode = ShadowCastingMode.Off;
                this._ring.receiveShadows = false;
                for (int i = 0; i < this._circle.Length; i++)
                {
                    float angle =
                        i
                        * Mathf.PI
                        * GameConfiguration.Integer(
                            SettingId.Ui_PauseZone_Begin_Angle
                        )
                        / this._circle.Length;
                    this._circle[i] = new Vector3(
                        Mathf.Cos(angle) * Radius,
                        0,
                        Mathf.Sin(angle) * Radius
                    );
                }

                this._ring.SetPositions(this._circle);
            }

            this.Active = true;
            this.UpdateRing(head);
        }

        /// <summary>Determines whether the value is inside.</summary>
        /// <param name="head">The head.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool IsInside(Transform head)
        {
            if (!this.Active || !head)
            {
                return true;
            }

            return this.Distance(head)
                <= Radius
                    + GameConfiguration.Float(
                        SettingId.Ui_PauseZone_IsInside_Value
                    );
        }

        /// <summary>Computes return message.</summary>
        /// <param name="head">The head.</param>
        /// <returns>The resulting string.</returns>
        public string ReturnMessage(Transform head)
        {
            Vector3 toCenter =
                this._alignment.ContentTransform.TransformPoint(this._center)
                - head.position;
            Vector3 forward = Vector3
                .ProjectOnPlane(head.forward, Vector3.up)
                .normalized;
            float angle = Vector3.SignedAngle(
                forward,
                Vector3.ProjectOnPlane(toCenter, Vector3.up),
                Vector3.up
            );
            string direction = (
                Mathf.Abs(angle)
                > GameConfiguration.Integer(
                    SettingId.Ui_PauseZone_ReturnMessage_Direction
                )
            ) switch
            {
                true => GameConfiguration.Text(TextId.PauseZone_Behind),
                false
                    when angle
                        > GameConfiguration.Integer(
                            SettingId.Ui_PauseZone_ReturnMessage_Direction2
                        ) => GameConfiguration.Text(TextId.PauseZone_Right),
                false
                    when angle
                        < -GameConfiguration.Integer(
                            SettingId.Ui_PauseZone_ReturnMessage_Direction3
                        ) => GameConfiguration.Text(TextId.PauseZone_Left),
                false => GameConfiguration.Text(TextId.PauseZone_Ahead),
            };
            return GameConfiguration.Format(
                TextId.PauseZone_ReturnMessage,
                direction,
                Mathf.Max(
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_MinDisplayDistance
                    ),
                    this.Distance(head) - Radius
                )
            );
        }

        /// <summary>Updates ring.</summary>
        /// <param name="head">The head.</param>
        public void UpdateRing(Transform head)
        {
            if (!this._ring)
            {
                return;
            }

            bool visible = this.Active && this._alignment.IsLocalized;
            this._ring.enabled = visible;
            if (!visible)
            {
                return;
            }

            Transform content = this._alignment.ContentTransform;
            this._ring.transform.SetPositionAndRotation(
                content.TransformPoint(this._center),
                content.rotation
            );
            Color color = this.IsInside(head) switch
            {
                true => new Color(
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_UpdateRing_Color_R
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_UpdateRing_Color_G
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_UpdateRing_Color_B
                    )
                ),
                false => new Color(
                    1f,
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_UpdateRing_Color_G2
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_UpdateRing_Color_B2
                    )
                ),
            };
            this._properties ??= new MaterialPropertyBlock();
            this._properties.SetColor(
                GrimoirePauseZoneConstants.BaseColor,
                color
            );
            Color setColorInput =
                color
                * GameConfiguration.Float(
                    SettingId.Ui_PauseZone_UpdateRing_SetColorArg2
                );
            this._properties.SetColor(
                GrimoirePauseZoneConstants.EmissionColor,
                setColorInput
            );
            this._properties.SetFloat(GrimoirePauseZoneConstants.Cutoff, 0f);
            this._ring.SetPropertyBlock(this._properties);
        }

        /// <summary>Attempts to place.</summary>
        /// <param name="head">The head.</param>
        /// <param name="pose">Receives the pose.</param>
        /// <returns>Whether the operation succeeded.</returns>
        public bool TryPlace(Transform head, out Pose pose)
        {
            pose = default;
            if (!this._alignment.IsLocalized || !head)
            {
                return false;
            }

            Transform room = this._alignment.ContentTransform;
            Vector3 headFloor = room.InverseTransformPoint(head.position);
            headFloor.y = this._floor;
            Vector3 forward = Vector3
                .ProjectOnPlane(head.forward, Vector3.up)
                .normalized;
            if (
                forward.sqrMagnitude
                < GameConfiguration.Float(SettingId.Ui_PauseZone_TryPlace_Value)
            )
            {
                forward = Vector3.forward;
            }

            Physics.SyncTransforms();
            foreach (
                float distance in new[]
                {
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value2
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value3
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value4
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value5
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value6
                    ),
                }
            )
            {
                foreach (
                    float yaw in new[]
                    {
                        0f,
                        -GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value7
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value8
                        ),
                        -GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value9
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value10
                        ),
                        -GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value11
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value12
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value13
                        ),
                        -GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value14
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value15
                        ),
                    }
                )
                {
                    Vector3 direction = Quaternion.Euler(0, yaw, 0) * forward;
                    Vector3 candidate =
                        room.TransformPoint(headFloor) + (direction * distance);
                    Quaternion rotation = Quaternion.LookRotation(
                        direction,
                        Vector3.up
                    );
                    if (
                        !this.IsPlacementClear(
                            room,
                            candidate,
                            rotation,
                            head.position
                        )
                    )
                    {
                        continue;
                    }

                    pose = new Pose(
                        room.InverseTransformPoint(candidate),
                        Quaternion.Inverse(room.rotation) * rotation
                    );
                    return true;
                }
            }

            return false;
        }

        /// <summary>Computes end.</summary>
        public void End()
        {
            this.Active = false;
            if (this._ring)
            {
                this._ring.enabled = false;
            }
        }

        /// <summary>Releases the resources owned by this instance.</summary>
        public void Dispose()
        {
            if (this._ring)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(this._ring.gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(this._ring.gameObject);
                }
            }
        }

        /// <summary>
        /// Checks floor support, the lectern footprint and the player's
        /// unobstructed view.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="candidate">The candidate.</param>
        /// <param name="rotation">The rotation.</param>
        /// <param name="headPosition">The head position.</param>
        /// <returns>
        /// Whether the candidate can safely contain the lectern.
        /// </returns>
        private bool IsPlacementClear(
            Transform room,
            Vector3 candidate,
            Quaternion rotation,
            Vector3 headPosition
        )
        {
            if (!this.HasFloor(room, candidate))
            {
                return false;
            }

            bool supported = this.HasSupportedFootprint(
                room,
                candidate,
                rotation
            );

            if (!supported)
            {
                return false;
            }

            int count = Physics.OverlapBoxNonAlloc(
                candidate
                    + (
                        Vector3.up
                        * GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Count
                        )
                    ),
                new Vector3(
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_CountX
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_CountY
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_CountZ
                    )
                ),
                this._overlaps,
                rotation,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            bool obstructed = false;
            this.OverlapsRoomGeometry(room, count, ref obstructed);

            if (obstructed || count == this._overlaps.Length)
            {
                return false;
            }

            Vector3 target =
                candidate
                + (
                    Vector3.up
                    * GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Target
                    )
                );
            Vector3 delta = target - headPosition;
            float maxDistance =
                delta.magnitude
                - GameConfiguration.Float(
                    SettingId.Ui_PauseZone_TryPlace_Count5
                );
            count = Physics.RaycastNonAlloc(
                headPosition,
                delta.normalized,
                this._rays,
                maxDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            this.RayHitsRoomGeometry(room, count, ref obstructed);

            if (obstructed)
            {
                return false;
            }

            return true;
        }

        /// <summary>Computes distance.</summary>
        /// <param name="head">The head.</param>
        /// <returns>The resulting float.</returns>
        private float Distance(Transform head)
        {
            Vector3 point =
                this._alignment.ContentTransform.InverseTransformPoint(
                    head.position
                );
            return Vector2.Distance(
                new Vector2(point.x, point.z),
                new Vector2(this._center.x, this._center.z)
            );
        }

        /// <summary>Determines whether there is supported footprint.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="candidate">The candidate.</param>
        /// <param name="rotation">
        /// The orientation used by the operation.
        /// </param>
        /// <returns>Whether the stated condition holds.</returns>
        private bool HasSupportedFootprint(
            Transform room,
            Vector3 candidate,
            Quaternion rotation
        )
        {
            bool supported = true;
            foreach (
                float x in new[]
                {
                    -GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value16
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_PauseZone_TryPlace_Value17
                    ),
                }
            )
            {
                foreach (
                    float z in new[]
                    {
                        -GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value18
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_PauseZone_TryPlace_Value19
                        ),
                    }
                )
                {
                    supported &= this.HasFloor(
                        room,
                        candidate + (rotation * new Vector3(x, 0, z))
                    );
                }
            }

            return supported;
        }

        /// <summary>Determines whether there is floor.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="point">The point being evaluated.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private bool HasFloor(Transform room, Vector3 point)
        {
            // Use the measured floor collider, including the non-rectangular
            // edges of the scan.
            int count = Physics.RaycastNonAlloc(
                point
                    + (
                        Vector3.up
                        * GameConfiguration.Float(
                            SettingId.Ui_PauseZone_HasFloor_Count
                        )
                    ),
                Vector3.down,
                this._rays,
                GameConfiguration.Float(SettingId.Ui_PauseZone_HasFloor_Count2),
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            for (int i = 0; i < count; i++)
            {
                if (
                    this._rays[i]
                        .collider.name.StartsWith(
                            GrimoirePauseZoneConstants.FLOOREffectMesh,
                            StringComparison.Ordinal
                        ) && this._rays[i].collider.transform.IsChildOf(room)
                )
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks the overlapping colliders for physical room obstructions.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="count">The count.</param>
        /// <param name="obstructed">
        /// The obstructed updated by this operation.
        /// </param>
        private void OverlapsRoomGeometry(
            Transform room,
            int count,
            ref bool obstructed
        )
        {
            for (int i = 0; i < count && !obstructed; i++)
            {
                obstructed = this._overlaps[i].transform.IsChildOf(room);
            }
        }

        /// <summary>
        /// Checks the placement ray hits for physical room obstructions.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="count">The count.</param>
        /// <param name="obstructed">
        /// The obstructed updated by this operation.
        /// </param>
        private void RayHitsRoomGeometry(
            Transform room,
            int count,
            ref bool obstructed
        )
        {
            for (int i = 0; i < count && !obstructed; i++)
            {
                obstructed = this._rays[i].collider.transform.IsChildOf(room);
            }
        }
    }
}
