namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Core.Configuration.SettingId;

    /// <summary>A square practice room using the Salon's masonry and wall torches.</summary>
    public sealed partial class WorkshopCrypt : MonoBehaviour
    {
        private const float MaximumSide = 5.2f;
        private const float MinimumSide = 2.4f;
        private const float FitStep = .2f;
        private const float FitLateral = .40f;
        private const float RefugeDepth = .86f;
        private const float CoverHalfWidth = .73f;
        private const float GripSideClearance = .95f;
        private const float CompactSide = 1.73f;
        private const float CompactStep = .10f;
        private const int CompactScaleAttempts = 3;
        private const float CompactExit = .51f;
        private const float WallHeight = 2.17f;
        private const float WallThickness = .10f;
        private const float FloorTolerance = .065f;
        private const float TorchHeight = 1.57f;
        private const float TorchSeparation = .72f;

        [SerializeField]
        private Material _stone;

        [SerializeField]
        private Material _mortar;

        [SerializeField]
        private Material _wall;

        [SerializeField]
        private Material _floor;

        [SerializeField]
        private Material _ceiling;

        [SerializeField]
        private Material _wood;

        [SerializeField]
        private Material _iron;

        [SerializeField]
        private Material _flame;

        [SerializeField]
        private Material _mist;

        [SerializeField]
        private Material _dust;

        [SerializeField]
        private Material _torchWood;

        [SerializeField]
        private Material _torchHardware;

        private readonly List<Mesh> _meshes = new();
        private Transform _surfaces;

        /// <summary>Assigns the production materials used by the Salon.</summary>
        public void Configure(
            Material stone,
            Material mortar,
            Material wall,
            Material floor,
            Material ceiling,
            Material wood,
            Material iron,
            Material flame,
            Material mist,
            Material dust,
            Material torchWood,
            Material torchHardware
        )
        {
            this._stone = stone;
            this._mortar = mortar;
            this._wall = wall;
            this._floor = floor;
            this._ceiling = ceiling;
            this._wood = wood;
            this._iron = iron;
            this._flame = flame;
            this._mist = mist;
            this._dust = dust;
            this._torchWood = torchWood;
            this._torchHardware = torchHardware;
        }

        /// <summary>Fits a square on the measured floor around the hide.</summary>
        /// <param name="floor">The real floor collider, or the desktop preview floor.</param>
        /// <param name="cover">The fitted cover and its inward direction.</param>
        /// <returns>Whether a supported square was found.</returns>
        /// <param name="compact">Uses the compact crossing exercise footprint.</param>
        public bool Fit(
            MeshCollider floor,
            Transform cover,
            bool compact = false
        )
        {
            this.Clear();
            Pose pose = new(cover.position, cover.rotation);
            bool fits = compact
                ? TryCompactSquare(
                    floor,
                    pose,
                    out Vector3 corner,
                    out float size
                )
                : TrySquare(floor, pose, out corner, out size);
            if (!fits)
            {
                return false;
            }

            GameObject surfaces = new(nameof(WorkshopCrypt));
            this._surfaces = surfaces.transform;
            this._surfaces.SetParent(this.transform, false);
            this._surfaces.SetPositionAndRotation(corner, cover.rotation);
            this.Build(size);
            return true;
        }

        /// <summary>Checks whether the Salon shell can fit around this cover pose.</summary>
        public static bool CanFit(MeshCollider floor, Pose cover) =>
            TrySquare(floor, cover, out _, out _);

        private static bool TryCompactSquare(
            MeshCollider floor,
            Pose wall,
            out Vector3 corner,
            out float size
        )
        {
            Vector3 forward = wall.rotation * Vector3.forward;
            Vector3 right = wall.rotation * Vector3.right;
            Vector3 back = wall.position - forward * CompactExit;
            for (int attempt = 0; attempt < CompactScaleAttempts; attempt++)
            {
                size = CompactSide - attempt * CompactStep;
                corner = back - right * (size * .5f);
                if (
                    OnFloor(floor, corner, right * size, forward * size, back.y)
                )
                {
                    return true;
                }
            }

            size = 0f;
            corner = default;
            return false;
        }

        private static bool TrySquare(
            MeshCollider floor,
            Pose cover,
            out Vector3 corner,
            out float size
        )
        {
            Vector3 forward = cover.rotation * Vector3.forward;
            Vector3 right = cover.rotation * Vector3.right;
            Vector3 back = cover.position - forward * RefugeDepth;
            for (size = MaximumSide; size >= MinimumSide; size -= FitStep)
            {
                for (
                    float lateral = CoverHalfWidth;
                    lateral <= size - GripSideClearance;
                    lateral += FitLateral
                )
                {
                    corner = back - right * lateral;
                    if (
                        OnFloor(
                            floor,
                            corner,
                            right * size,
                            forward * size,
                            back.y
                        )
                    )
                    {
                        return true;
                    }
                }
            }

            corner = default;
            return false;
        }

        private static bool OnFloor(
            MeshCollider floor,
            Vector3 corner,
            Vector3 horizontal,
            Vector3 depth,
            float level
        )
        {
            // Corners plus edge midpoints handle concave scanned boundaries.
            const int intervals = 2;
            for (int x = 0; x <= intervals; x++)
            {
                for (int z = 0; z <= intervals; z++)
                {
                    Vector3 point =
                        corner
                        + horizontal * ((float)x / intervals)
                        + depth * ((float)z / intervals);
                    point.y = level + FloorTolerance;
                    if (
                        !floor.Raycast(
                            new Ray(point, Vector3.down),
                            out _,
                            FloorTolerance * 2f
                        )
                    )
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void Build(float size)
        {
            Vector3 right = Vector3.right * size;
            Vector3 forward = Vector3.forward * size;
            Vector3 up = Vector3.up * WallHeight;
            this.FloorSurface(forward, right);
            this.WallCollider(Vector3.zero, right, up);
            this.WallCollider(right, forward, up);
            this.WallCollider(right + forward, -right, up);
            this.WallCollider(forward, -forward, up);

            Vector3[] spring =
            {
                this._surfaces.TransformPoint(up),
                this._surfaces.TransformPoint(up + right),
                this._surfaces.TransformPoint(up + right + forward),
                this._surfaces.TransformPoint(up + forward),
            };
            this._surfaces.gameObject.AddComponent<RoomVaultBuilder>()
                .BuildWorkshopBay(
                    spring,
                    this._surfaces.position.y,
                    this._wall,
                    this._ceiling,
                    this._wood,
                    this._stone,
                    this._mortar
                );

            this.Torch(
                new Vector3(size * TorchSeparation, TorchHeight, 0f),
                Vector3.forward,
                0
            );
            this.Torch(
                new Vector3(size, TorchHeight, size * TorchSeparation),
                Vector3.left,
                1
            );

            Vector3 center = new Vector3(size, WallHeight, size) * .5f;
            RoomShadowLighting.Apply(
                this._surfaces,
                this._surfaces,
                this._surfaces.TransformPoint(center)
            );
            var atmosphere =
                this._surfaces.gameObject.AddComponent<RoomSnapshotPreview>();
            atmosphere.Configure(
                new Bounds(center, new Vector3(size, WallHeight, size)),
                this._mist,
                this._dust
            );
            atmosphere.UseLocalBounds();
        }

        private void WallCollider(Vector3 origin, Vector3 along, Vector3 rise)
        {
            Vector3 inward = Vector3.Cross(along, rise).normalized;
            // Keep the new shell in the same physics/navigation room as MRUK.
            GameObject barrier = new(nameof(BoxCollider));
            barrier.transform.SetParent(this._surfaces, false);
            barrier.transform.localPosition =
                origin + (along + rise) * .5f - inward * WallThickness * .5f;
            barrier.transform.localRotation = Quaternion.LookRotation(inward);
            barrier.AddComponent<BoxCollider>().size = new Vector3(
                along.magnitude,
                rise.magnitude,
                WallThickness
            );
        }

        private void FloorSurface(Vector3 u, Vector3 v)
        {
            GameObject panel = new(nameof(MasonryRelief));
            panel.transform.SetParent(this._surfaces, false);
            float width = u.magnitude;
            float height = v.magnitude;
            Mesh mesh = new()
            {
                vertices = new[] { Vector3.zero, u, u + v, v },
                uv = new[]
                {
                    Vector2.zero,
                    new Vector2(width, 0f),
                    new Vector2(width, height),
                    new Vector2(0f, height),
                },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            this._meshes.Add(mesh);
            panel.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer backing = panel.AddComponent<MeshRenderer>();
            backing.sharedMaterial = this._floor;
            Vector3 normal = this._surfaces.TransformDirection(
                Vector3.Cross(u, v).normalized
            );
            MeshRenderer blocks = MasonryRelief.Attach(
                backing,
                mesh,
                this._stone,
                this._mortar,
                normal,
                (
                    GameConfiguration.Float(Room_Appearance_AddMasonry_Blocks),
                    GameConfiguration.Float(Room_Appearance_AddMasonry_Blocks3)
                ),
                true
            );
            if (blocks)
            {
                this._meshes.Add(blocks.GetComponent<MeshFilter>().sharedMesh);
            }
            else
            {
                backing.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        private void Torch(Vector3 position, Vector3 inward, int number) =>
            RoomAppearance.CreateSconce(
                this._surfaces,
                this._surfaces.TransformPoint(position),
                this._surfaces.TransformDirection(inward),
                number,
                this._iron,
                this._torchWood,
                this._flame,
                true,
                this._meshes,
                this._torchHardware
            );

        private void Clear()
        {
            this._trackedRevision = -1;
            if (this._surfaces)
            {
                this._surfaces.gameObject.SetActive(false);
                Destroy(this._surfaces.gameObject);
            }

            foreach (Mesh mesh in this._meshes)
            {
                Destroy(mesh);
            }

            this._meshes.Clear();
        }

        private void OnDestroy() => this.Clear();
    }
}
