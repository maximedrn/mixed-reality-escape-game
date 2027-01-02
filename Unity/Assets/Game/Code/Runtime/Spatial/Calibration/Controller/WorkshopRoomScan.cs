namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using Meta.XR.MRUtilityKit;
    using UnityEngine;

    /// <summary>Supplies invisible physical surfaces from the current Quest room.</summary>
    public sealed class WorkshopRoomScan : MonoBehaviour
    {
        private const float RoomCheckInterval = .25f;
        private const float FloorSearchDepth = 3f;
        private const string FloorColliderName = "FLOOR_EffectMesh";
        private const float InwardProbe = .16f;

        [SerializeField]
        private MRUK _mruk;

        private readonly List<Mesh> _meshes = new();
        private readonly List<MeshCollider> _floors = new();
        private readonly List<WorkshopWall> _walls = new();
        private readonly List<WorkshopSurface> _surfaces = new();
        private readonly HashSet<Collider> _wallColliders = new();
        private readonly HashSet<Collider> _furniture = new();
        private MRUKRoom _current;
        private MeshCollider _floor;
        private EffectMesh _geometry;
        private bool _changed;
        private bool _inside;
        private float _nextCheck;

        /// <summary>Gets the revision of the currently built collision geometry.</summary>
        public int Revision { get; private set; }

        /// <summary>Gets the actual spans used to orient the hiding cover.</summary>
        public IReadOnlyList<WorkshopWall> Walls => this._walls;

        internal IReadOnlyList<WorkshopSurface> Surfaces => this._surfaces;
        internal HashSet<Collider> WallColliders => this._wallColliders;
        internal HashSet<Collider> Furniture => this._furniture;

        /// <summary>Whether the workshop can read the stored spatial scan.</summary>
        public bool HasPermission =>
            Application.platform != RuntimePlatform.Android
            || UnityEngine.Android.Permission.HasUserAuthorizedPermission(
                OVRPermissionsRequester.ScenePermission
            );

        /// <summary>Uses the device MRUK instance and its scene permission flow.</summary>
        /// <param name="mruk">The workshop's device scene loader.</param>
        public void Configure(MRUK mruk) => this._mruk = mruk;

        private void OnEnable()
        {
            this._mruk.RoomUpdatedEvent.AddListener(this.RoomChanged);
            this._mruk.RoomRemovedEvent.AddListener(this.RoomChanged);
        }

        private void OnDisable()
        {
            this._mruk.RoomUpdatedEvent.RemoveListener(this.RoomChanged);
            this._mruk.RoomRemovedEvent.RemoveListener(this.RoomChanged);
        }

        /// <summary>Updates physical surfaces only when the room or scan changes.</summary>
        /// <param name="parent">The shared navigation and gameplay room frame.</param>
        /// <param name="eye">The tracked headset world position.</param>
        /// <returns>The floor on which the workshop can be placed.</returns>
        public MeshCollider FindFloor(Transform parent, Vector3 eye)
        {
            if (!this._mruk.IsInitialized || !this._mruk.IsWorldLockActive)
            {
                return null;
            }

            if (Time.unscaledTime >= this._nextCheck)
            {
                this._nextCheck = Time.unscaledTime + RoomCheckInterval;
                MRUKRoom current = this._mruk.GetCurrentRoom();
                if (current != this._current || this._changed)
                {
                    this.Rebuild(parent, current);
                }

                this._inside = current && current.IsPositionInRoom(eye, false);
            }

            if (!this._current || !this._inside)
            {
                return null;
            }

            if (!this._floor)
            {
                float nearest = FloorSearchDepth;
                Ray down = new(eye, Vector3.down);
                foreach (MeshCollider candidate in this._floors)
                {
                    if (candidate.Raycast(down, out RaycastHit hit, nearest))
                    {
                        nearest = hit.distance;
                        this._floor = candidate;
                    }
                }
            }

            return this._floor;
        }

        private void RoomChanged(MRUKRoom room)
        {
            if (room == this._current)
            {
                this._changed = true;
                this._nextCheck = 0f;
            }
        }

        private void Rebuild(Transform parent, MRUKRoom room)
        {
            this.ClearGeometry();
            this._current = room;
            this._changed = false;
            this.Revision++;
            if (!room)
            {
                return;
            }

            GameObject geometry = new(nameof(WorkshopRoomScan));
            geometry.transform.SetParent(parent, false);
            this._geometry = geometry.AddComponent<EffectMesh>();
            this._geometry.SpawnOnStart = MRUK.RoomFilter.None;
            this._geometry.Colliders = true;
            this._geometry.textureCoordinateModes = new[]
            {
                new EffectMesh.TextureCoordinateModes(),
            };
            foreach (MRUKAnchor wall in room.WallAnchors)
            {
                if (wall.PlaneRect is Rect span)
                {
                    Vector3 center = wall.transform.TransformPoint(span.center);
                    Vector3 direction = WallInward(room, wall, center);
                    if (direction.sqrMagnitude > Mathf.Epsilon)
                    {
                        this._walls.Add(
                            new WorkshopWall(center, direction, span.width)
                        );
                    }
                }
            }

            foreach (MRUKAnchor anchor in room.Anchors)
            {
                bool floor = anchor.HasAnyLabel(MRUKAnchor.SceneLabels.FLOOR);
                bool wall = anchor.HasAnyLabel(
                    MRUKAnchor.SceneLabels.WALL_FACE
                        | MRUKAnchor.SceneLabels.INNER_WALL_FACE
                );
                bool ceiling = anchor.HasAnyLabel(
                    MRUKAnchor.SceneLabels.CEILING
                );
                bool invisible = anchor.HasAnyLabel(
                    MRUKAnchor.SceneLabels.INVISIBLE_WALL_FACE
                );
                if (
                    !floor
                    && !wall
                    && !ceiling
                    && !invisible
                    && !anchor.VolumeBounds.HasValue
                )
                {
                    continue;
                }

                EffectMesh.EffectMeshObject mesh =
                    this._geometry.CreateEffectMesh(anchor);
                if (mesh?.collider == null)
                {
                    continue;
                }

                // Keep the invisible colliders in the same hierarchy as the
                // cover and the monster so they feed navigation and sight.
                mesh.effectMeshGO.transform.SetParent(geometry.transform, true);
                this._meshes.Add(mesh.mesh);
                if (floor && mesh.collider is MeshCollider surface)
                {
                    surface.name = FloorColliderName;
                    this._floors.Add(surface);
                }

                if (wall || invisible)
                {
                    this._wallColliders.Add(mesh.collider);
                }
                else if (anchor.VolumeBounds.HasValue && !floor && !ceiling)
                {
                    this._furniture.Add(mesh.collider);
                }

                if (
                    floor
                    || wall
                    || ceiling
                    || this._furniture.Contains(mesh.collider)
                )
                {
                    WorkshopSurfaceKind kind =
                        floor ? WorkshopSurfaceKind.Floor
                        : wall ? WorkshopSurfaceKind.Wall
                        : ceiling ? WorkshopSurfaceKind.Ceiling
                        : WorkshopSurfaceKind.Furniture;
                    Vector3 inward = wall
                        ? WallInward(room, anchor, anchor.transform.position)
                        : Vector3.zero;
                    this._surfaces.Add(
                        new WorkshopSurface(
                            mesh.collider,
                            mesh.mesh,
                            kind,
                            inward
                        )
                    );
                }
            }

            Physics.SyncTransforms();
        }

        private static Vector3 WallInward(
            MRUKRoom room,
            MRUKAnchor anchor,
            Vector3 point
        )
        {
            Vector3 direction = Vector3
                .ProjectOnPlane(anchor.transform.forward, Vector3.up)
                .normalized;
            return room.IsPositionInRoom(point + direction * InwardProbe, false)
                ? direction
                : -direction;
        }

        private void ClearGeometry()
        {
            if (this._geometry)
            {
                this._geometry.gameObject.SetActive(false);
                Destroy(this._geometry.gameObject);
            }

            foreach (Mesh mesh in this._meshes)
            {
                Destroy(mesh);
            }

            this._meshes.Clear();
            this._floors.Clear();
            this._walls.Clear();
            this._surfaces.Clear();
            this._wallColliders.Clear();
            this._furniture.Clear();
            this._floor = null;
        }

        private void OnDestroy() => this.ClearGeometry();
    }
}
