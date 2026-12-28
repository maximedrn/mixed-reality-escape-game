namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using System.IO;
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Core.Configuration.SettingId;
    using static Project.Spatial.Constants.RoomAppearanceLabels;
    using Labels = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

    /// <summary>
    /// Applies the alchemy room's visual theme to the currently localized MRUK
    /// room.
    /// </summary>
    public sealed class RoomAppearance : MonoBehaviour
    {
        private readonly List<Mesh> _ownedMeshes = new();
        private readonly List<MeshRenderer> _reliefRenderers = new();

        [SerializeField]
        private MRUK _mruk;

        [SerializeField]
        private Material _stone;

        [SerializeField]
        private Material _floor;

        [SerializeField]
        private Material _ceiling;

        [SerializeField]
        private Material _wood;

        [SerializeField]
        private Material _fabric;

        [SerializeField]
        private Material _glass;

        [SerializeField]
        private Material _iron;

        [SerializeField]
        private Material _flame;

        [SerializeField]
        private Material _mistMaterial;

        [SerializeField]
        private Material _dustMaterial;

        [SerializeField]
        private Material _trim;

        [SerializeField]
        private Material _moulding;

        [SerializeField]
        private Material _masonry;

        [SerializeField]
        private Material _mortar;

        [SerializeField]
        private Texture2D _windowCookie;

        [SerializeField]
        private GameObject[] _tableModels = System.Array.Empty<GameObject>();

        [SerializeField]
        private GameObject[] _storageModels = System.Array.Empty<GameObject>();

        [SerializeField]
        private GameObject[] _bedModels = System.Array.Empty<GameObject>();

        [SerializeField]
        private GameObject[] _couchModels = System.Array.Empty<GameObject>();

        private MRUKRoom _currentRoom;
        private EffectMesh _effectMesh;
        private FurnitureAppearanceSpawner _furnitureSpawner;
        private RoomPreviewLocomotion _locomotion;
        private OVRCameraRig _cameraRig;
        private MRUKRoom _exportedRoom;
        private GameObject _decoration;
        private float _nextCheck;
        private bool _revealRoom;
        private bool _rebuild;
        private bool _vaultBuilt;

        /// <summary>Gets the minimum windows.</summary>
        private static int MinimumWindows =>
            GameConfiguration.Integer(Room_Appearance_MinWindows);

        /// <summary>Determines whether there is geometry.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool HasGeometry(MRUKRoom room) =>
            room.FloorAnchors.Count > 0
            && room.CeilingAnchors.Count > 0
            && room.WallAnchors.Count > 0;

        /// <summary>Computes inward.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="anchor">The anchor.</param>
        /// <param name="center">The center.</param>
        /// <returns>The resulting vector 3.</returns>
        private static Vector3 Inward(
            MRUKRoom room,
            MRUKAnchor anchor,
            Vector3 center
        )
        {
            Vector3 normal = Vector3
                .ProjectOnPlane(anchor.transform.forward, Vector3.up)
                .normalized;
            if (
                normal.sqrMagnitude
                < GameConfiguration.Float(Room_Appearance_Inward_Value)
            )
            {
                normal = Vector3
                    .ProjectOnPlane(
                        room.GetRoomBounds().center - center,
                        Vector3.up
                    )
                    .normalized;
            }

            if (
                !room.IsPositionInRoom(
                    center
                        + (
                            normal
                            * GameConfiguration.Float(
                                Room_Appearance_Inward_IsPositionInRoomArg1
                            )
                        ),
                    false
                )
                && room.IsPositionInRoom(
                    center
                        - (
                            normal
                            * GameConfiguration.Float(
                                Room_Appearance_Inward_IsPositionInRoomArg12
                            )
                        ),
                    false
                )
            )
            {
                normal = -normal;
            }

            return normal;
        }

        /// <summary>Attempts to find window.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="wall">The wall.</param>
        /// <param name="occupied">The occupied.</param>
        /// <param name="window">Receives the window.</param>
        /// <returns>Whether the operation succeeded.</returns>
        private static bool TryFindWindow(
            MRUKRoom room,
            MRUKAnchor wall,
            List<Rect> occupied,
            out Rect window
        )
        {
            Rect bounds = wall.PlaneRect.Value;
            window = default;
            if (
                bounds.width
                    < GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Value
                    )
                || bounds.height
                    < GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Value2
                    )
            )
            {
                return false;
            }

            foreach (MRUKAnchor anchor in room.Anchors)
            {
                if (
                    anchor == wall
                    || !anchor.HasAnyLabel(
                        Labels.DOOR_FRAME | Labels.WINDOW_FRAME | Furniture
                    )
                )
                {
                    continue;
                }

                if (TryProjectObstacle(wall, anchor, out Rect obstruction))
                {
                    occupied.Add(obstruction);
                }
            }

            float widthInput =
                bounds.width
                - GameConfiguration.Float(Room_Appearance_TryFindWindow_Width2);
            float width = Mathf.Min(
                GameConfiguration.Float(Room_Appearance_TryFindWindow_Width),
                widthInput
            );
            float heightInput =
                bounds.height
                - GameConfiguration.Float(
                    Room_Appearance_TryFindWindow_Height2
                );
            float height = Mathf.Min(
                GameConfiguration.Float(Room_Appearance_TryFindWindow_Height),
                heightInput
            );
            float bottomInput =
                bounds.height
                - height
                - GameConfiguration.Float(
                    Room_Appearance_TryFindWindow_Bottom2
                );
            float bottom =
                bounds.yMin
                + Mathf.Min(
                    GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Bottom
                    ),
                    bottomInput
                );
            foreach (
                float position in new[]
                {
                    GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Value3
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Value4
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Value5
                    ),
                }
            )
            {
                float leftInput =
                    bounds.xMax
                    - width
                    - GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Left2
                    );
                float left = Mathf.Lerp(
                    bounds.xMin
                        + GameConfiguration.Float(
                            Room_Appearance_TryFindWindow_Left
                        ),
                    leftInput,
                    position
                );
                Rect candidate = new Rect(left, bottom, width, height);
                float clearanceInput =
                    candidate.yMin
                    - GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Clearance2
                    );
                float width2 =
                    candidate.width
                    + GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Clearance3
                    );
                float height2 =
                    candidate.height
                    + GameConfiguration.Float(
                        Room_Appearance_TryFindWindow_Clearance4
                    );
                Rect clearance = new Rect(
                    candidate.xMin
                        - GameConfiguration.Float(
                            Room_Appearance_TryFindWindow_Clearance
                        ),
                    clearanceInput,
                    width2,
                    height2
                );
                if (occupied.Exists(other => other.Overlaps(clearance)))
                {
                    continue;
                }

                window = candidate;
                return true;
            }

            return false;
        }

        /// <summary>Attempts to project obstacle.</summary>
        /// <param name="wall">The wall.</param>
        /// <param name="anchor">The anchor.</param>
        /// <param name="rectangle">Receives the rectangle.</param>
        /// <returns>Whether the operation succeeded.</returns>
        private static bool TryProjectObstacle(
            MRUKAnchor wall,
            MRUKAnchor anchor,
            out Rect rectangle
        )
        {
            Bounds localBounds;
            if (anchor.VolumeBounds is Bounds volume)
            {
                localBounds = volume;
            }
            else if (anchor.PlaneRect is Rect plane)
            {
                localBounds = new Bounds(
                    plane.center,
                    new Vector3(
                        plane.width,
                        plane.height,
                        GameConfiguration.Float(
                            Room_Appearance_TryProjectObstacle_LocalBounds_Z
                        )
                    )
                );
            }
            else
            {
                rectangle = default;
                return false;
            }

            Vector3 min = new(
                float.PositiveInfinity,
                float.PositiveInfinity,
                float.PositiveInfinity
            );
            Vector3 max = new(
                float.NegativeInfinity,
                float.NegativeInfinity,
                float.NegativeInfinity
            );
            for (
                int corner = 0;
                corner < RoomAppearanceConstants.TryProjectObstacleValue;
                corner++
            )
            {
                float pY =
                    (
                        corner
                        & GameConfiguration.Integer(
                            Room_Appearance_TryProjectObstacle_P_Y
                        )
                    ) == 0
                        ? -1
                        : 1;
                float pZ =
                    (
                        corner
                        & GameConfiguration.Integer(
                            Room_Appearance_TryProjectObstacle_P_Z
                        )
                    ) == 0
                        ? -1
                        : 1;
                Vector3 p =
                    localBounds.center
                    + Vector3.Scale(
                        localBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, pY, pZ)
                    );
                p = wall.transform.InverseTransformPoint(
                    anchor.transform.TransformPoint(p)
                );
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }

            rectangle = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return min.z
                    <= GameConfiguration.Float(
                        Room_Appearance_TryProjectObstacle_Value
                    )
                && max.z
                    >= -GameConfiguration.Float(
                        Room_Appearance_TryProjectObstacle_Value2
                    );
        }

        /// <summary>Computes bar.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="from">The from.</param>
        /// <param name="to">The to.</param>
        /// <param name="width">The width.</param>
        /// <param name="depth">The depth.</param>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        private static void Bar(
            Transform parent,
            string name,
            Vector3 from,
            Vector3 to,
            float width,
            float depth,
            Material material
        )
        {
            Transform bar = Box(
                parent,
                name,
                (from + to) * GameConfiguration.Float(Room_Appearance_Bar_Bar),
                new Vector3(width, Vector3.Distance(from, to), depth),
                material
            );
            bar.localRotation = Quaternion.FromToRotation(
                Vector3.up,
                to - from
            );
        }

        /// <summary>Computes box.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="position">The position used by the operation.</param>
        /// <param name="size">The size.</param>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        /// <returns>The resulting transform.</returns>
        private static Transform Box(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 size,
            Material material
        )
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            Destroy(box.GetComponent<BoxCollider>());
            return box.transform;
        }

        /// <summary>
        /// Collects furniture and openings that occupy the wall.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="wall">The wall.</param>
        /// <param name="occupied">The occupied.</param>
        private static void CollectWallObstacles(
            MRUKRoom room,
            MRUKAnchor wall,
            List<Rect> occupied
        )
        {
            foreach (MRUKAnchor anchor in room.Anchors)
            {
                if (
                    anchor != wall
                    && anchor.HasAnyLabel(
                        Furniture | Labels.DOOR_FRAME | Labels.WINDOW_FRAME
                    )
                    && TryProjectObstacle(wall, anchor, out Rect obstacle)
                )
                {
                    occupied.Add(obstacle);
                }
            }
        }

        /// <summary>Starts the room appearance after initialization.</summary>
        private void Start()
        {
            this._furnitureSpawner =
                this.gameObject.AddComponent<FurnitureAppearanceSpawner>();
            this._furnitureSpawner.Configure(
                this._tableModels,
                this._storageModels,
                this._bedModels,
                this._couchModels
            );
            this._cameraRig = FindFirstObjectByType<OVRCameraRig>();
            this._locomotion = new RoomPreviewLocomotion(
                this._mruk,
                this._cameraRig
            );
            this._mruk.RoomUpdatedEvent.AddListener(this.OnRoomUpdated);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientSkyColor_R
                ),
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientSkyColor_G
                ),
                GameConfiguration.Float(Room_Appearance_Start_AmbientSkyColor_B)
            );
            RenderSettings.ambientEquatorColor = new Color(
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientEquatorColor_R
                ),
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientEquatorColor_G
                ),
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientEquatorColor_B
                )
            );
            RenderSettings.ambientGroundColor = new Color(
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientGroundColor_R
                ),
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientGroundColor_G
                ),
                GameConfiguration.Float(
                    Room_Appearance_Start_AmbientGroundColor_B
                )
            );
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
        }

        /// <summary>
        /// Updates the room appearance for the current frame.
        /// </summary>
        private void Update()
        {
            if (
                OVRInput.GetDown(
                    OVRInput.Button.One,
                    OVRInput.Controller.RTouch
                )
            )
            {
                this._revealRoom = !this._revealRoom;
                this._locomotion.Reset();
            }

            this.RefreshLocalizedRoom();

            bool visible =
                this._currentRoom
                && !this._revealRoom
                && (this._mruk.IsWorldLockActive || Application.isEditor);
            this._locomotion.Update(this._currentRoom, visible);
            this.UpdateSurfaceVisibility(visible);

            this._furnitureSpawner.SetVisible(visible);
            foreach (MeshRenderer renderer in this._reliefRenderers)
            {
                if (renderer)
                {
                    renderer.enabled = visible;
                }
            }

            if (this._decoration && this._decoration.activeSelf != visible)
            {
                this._decoration.SetActive(visible);
            }

            if (
                visible
                && (
                    this._exportedRoom != this._currentRoom
                    || OVRInput.GetDown(
                        OVRInput.Button.Two,
                        OVRInput.Controller.LTouch
                    )
                )
            )
            {
                this.ExportCurrentRoom();
            }
        }

        /// <summary>Exports current room.</summary>
        private void ExportCurrentRoom()
        {
            this._exportedRoom = this._currentRoom;
            try
            {
                string path = Path.Combine(
                    Application.persistentDataPath,
                    RoomSnapshotFileConstants.ScanFileName
                );
                string json = this._mruk.SaveSceneToJsonString(
                    true,
                    new List<MRUKRoom> { this._currentRoom }
                );
                File.WriteAllText(path, json);
                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Room_Snapshot_ScanExported,
                        path
                    )
                );
            }
            catch (System.Exception error)
                when (error
                        is IOException
                            or System.UnauthorizedAccessException
                            or System.ArgumentException
                            or System.InvalidOperationException
                            or UnityException
                )
            {
                Debug.LogWarning(
                    GameConfiguration.Format(
                        TextId.Room_Snapshot_ScanExportFailed,
                        error.Message
                    )
                );
            }

            try
            {
                List<MeshRenderer> renderers = new List<MeshRenderer>();
                foreach (
                    KeyValuePair<
                        MRUKAnchor,
                        EffectMesh.EffectMeshObject
                    > pair in this._effectMesh.EffectMeshObjects
                )
                {
                    if (
                        pair.Value.effectMeshGO.TryGetComponent(
                            out MeshRenderer renderer
                        )
                    )
                    {
                        renderers.Add(renderer);
                    }
                }

                renderers.AddRange(this._reliefRenderers);
                this._furnitureSpawner.CollectRenderers(renderers);
                renderers.AddRange(
                    this._decoration.GetComponentsInChildren<MeshRenderer>()
                );
                RoomSnapshotFile.Write(
                    Path.Combine(
                        Application.persistentDataPath,
                        RoomSnapshotFileConstants.FileName
                    ),
                    renderers,
                    this._decoration.GetComponentsInChildren<Light>(),
                    this._currentRoom.GetRoomBounds(),
                    this._cameraRig ? this._cameraRig.centerEyeAnchor : null
                );
            }
            catch (System.Exception error)
                when (error
                        is IOException
                            or System.UnauthorizedAccessException
                            or System.ArgumentException
                            or System.InvalidOperationException
                            or UnityException
                )
            {
                Debug.LogWarning(
                    GameConfiguration.Format(
                        TextId.Room_Snapshot_RenderExportFailed,
                        error.Message
                    )
                );
            }
        }

        /// <summary>Handles room updated.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        private void OnRoomUpdated(MRUKRoom room)
        {
            if (room == this._currentRoom)
            {
                this._rebuild = true;
            }
        }

        /// <summary>Computes dress room.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        private void DressRoom(MRUKRoom room)
        {
            this.ClearRoom();
            this._currentRoom = room;
            this._rebuild = false;

            GameObject surfaces = new GameObject(
                RoomAppearanceConstants.ThemedSurfaces
            );
            surfaces.transform.SetParent(this.transform, false);
            this._effectMesh = surfaces.AddComponent<EffectMesh>();
            this._effectMesh.SpawnOnStart = MRUK.RoomFilter.None;
            this._effectMesh.MeshMaterial = this._stone;
            this._effectMesh.Labels =
                Walls
                | Labels.FLOOR
                | Labels.CEILING
                | Labels.DOOR_FRAME
                | Labels.WINDOW_FRAME
                | Furniture;
            this._effectMesh.CutHoles = Labels.DOOR_FRAME | Labels.WINDOW_FRAME;
            this._effectMesh.Colliders = true;
            this._effectMesh.textureCoordinateModes = new[]
            {
                new EffectMesh.TextureCoordinateModes(),
            };
            this._effectMesh.CreateMesh(room);

            this._furnitureSpawner.Populate(room);

            foreach (
                KeyValuePair<
                    MRUKAnchor,
                    EffectMesh.EffectMeshObject
                > pair in this._effectMesh.EffectMeshObjects
            )
            {
                Material material = this.GetMaterial(pair.Key.Label);
                if (
                    pair.Value.effectMeshGO.TryGetComponent(
                        out MeshRenderer renderer
                    )
                )
                {
                    renderer.sharedMaterial = material;
                }

                this._ownedMeshes.Add(pair.Value.mesh);
            }

            this._decoration = new GameObject(
                RoomAppearanceConstants.GothicCryptArchitectureAndLighting
            );
            this._decoration.transform.SetParent(this.transform, false);

            if (this._moulding)
            {
                try
                {
                    this._vaultBuilt = this
                        ._decoration.AddComponent<RoomVaultBuilder>()
                        .Build(
                            room,
                            this._stone,
                            this._ceiling,
                            this._moulding,
                            this._masonry,
                            this._mortar
                        );
                }
                catch (System.Exception error)
                    when (error
                            is System.ArgumentException
                                or System.InvalidOperationException
                                or UnityException
                    )
                {
                    Debug.LogWarning(
                        GameConfiguration.Format(
                            TextId.Room_Appearance_VaultUnavailable,
                            error.Message
                        )
                    );
                }
            }

            this.AddMasonry(room);

            List<Rect> windows = new List<Rect>();
            int physicalWindows = 0;
            this.DecoratePhysicalWindows(room, ref physicalWindows);

            int addedWindows = 0;
            List<MRUKAnchor> walls = new List<MRUKAnchor>(room.WallAnchors);
            HashSet<MRUKAnchor> decoratedWalls = new HashSet<MRUKAnchor>();
            walls.Sort(
                (a, b) =>
                    (b.PlaneRect?.width ?? 0f).CompareTo(
                        a.PlaneRect?.width ?? 0f
                    )
            );
            this.AddMissingWindows(
                room,
                windows,
                physicalWindows,
                ref addedWindows,
                walls,
                decoratedWalls
            );

            int sconces = this.AddSconces(room, walls, decoratedWalls);
            this.AddAmbientLight(room.GetRoomBounds().center);
            this._decoration.AddComponent<RoomLightFog>().Configure();
            if (this._mistMaterial && this._dustMaterial)
            {
                this._decoration.AddComponent<RoomAtmosphere>()
                    .Configure(room, this._mistMaterial, this._dustMaterial);
            }

            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Appearance_WallSummary,
                    room.WallAnchors.Count
                )
                    + GameConfiguration.Format(
                        TextId.Room_Appearance_SurfaceSummary,
                        this._effectMesh.EffectMeshObjects.Count,
                        physicalWindows
                    )
                    + GameConfiguration.Format(
                        TextId.Room_Appearance_OpeningSummary,
                        addedWindows,
                        sconces,
                        room.GetRoomBounds().size
                    )
            );
        }

        /// <summary>Adds masonry.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        private void AddMasonry(MRUKRoom room)
        {
            if (!this._masonry || !this._mortar)
            {
                return;
            }

            int triangleCount = 0;
            this.BuildMasonryRelief(room, ref triangleCount);

            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Masonry_Summary,
                    this._reliefRenderers.Count,
                    triangleCount
                )
            );
        }

        /// <summary>Gets material.</summary>
        /// <param name="labels">The labels.</param>
        /// <returns>The requested material.</returns>
        private Material GetMaterial(Labels labels)
        {
            if ((labels & Labels.FLOOR) != 0)
            {
                return this._floor;
            }

            if ((labels & Labels.CEILING) != 0)
            {
                return this._ceiling;
            }

            if ((labels & Labels.WINDOW_FRAME) != 0)
            {
                return this._glass;
            }

            if ((labels & (Labels.COUCH | Labels.BED)) != 0)
            {
                return this._fabric;
            }

            if ((labels & (Labels.DOOR_FRAME | Furniture)) != 0)
            {
                return this._wood;
            }

            return this._stone;
        }

        /// <summary>Adds window.</summary>
        /// <param name="center">The center.</param>
        /// <param name="inward">The inward.</param>
        /// <param name="size">The size.</param>
        /// <param name="illuminate">Whether to use illuminate.</param>
        private void AddWindow(
            Vector3 center,
            Vector3 inward,
            Vector2 size,
            bool illuminate
        )
        {
            GameObject window = new GameObject(
                RoomAppearanceConstants.BarredGothicCryptOpening
            );
            window.transform.SetParent(this._decoration.transform, false);
            window.transform.SetPositionAndRotation(
                center
                    + (
                        inward
                        * GameConfiguration.Float(
                            Room_Appearance_AddWindow_SetPositionAndRotationArg1
                        )
                    ),
                Quaternion.LookRotation(inward, Vector3.up)
            );

            float width =
                size.x
                * GameConfiguration.Float(Room_Appearance_AddWindow_Width);
            float height = size.y;
            float frameInput =
                Mathf.Min(width, height)
                * GameConfiguration.Float(Room_Appearance_AddWindow_Frame2);
            float frame = Mathf.Min(
                GameConfiguration.Float(Room_Appearance_AddWindow_Frame),
                frameInput
            );
            float bottom =
                -height
                * GameConfiguration.Float(Room_Appearance_AddWindow_Bottom);
            float spring =
                height
                * GameConfiguration.Float(Room_Appearance_AddWindow_Spring);
            float top =
                height * GameConfiguration.Float(Room_Appearance_AddWindow_Top);
            float half =
                width * GameConfiguration.Float(Room_Appearance_AddWindow_Half);
            float ArchHeight(float x)
            {
                float maxInput =
                    (1f - (Mathf.Abs(x) / half))
                    * (
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_MaxArg2
                        ) + (Mathf.Abs(x) / half)
                    )
                    / GameConfiguration.Float(
                        Room_Appearance_AddWindow_MaxArg22
                    );
                return spring
                    + ((top - spring) * Mathf.Sqrt(Mathf.Max(0f, maxInput)));
            }

            List<Vector3> outline = new List<Vector3>
            {
                new(
                    -half,
                    bottom,
                    GameConfiguration.Float(Room_Appearance_AddWindow_Outline)
                ),
                new(
                    half,
                    bottom,
                    GameConfiguration.Float(Room_Appearance_AddWindow_Outline2)
                ),
            };
            int segments = GameConfiguration.Integer(
                Room_Appearance_AddWindow_Segments
            );
            for (int i = 0; i <= segments; i++)
            {
                float x = Mathf.Lerp(half, -half, (float)i / segments);
                outline.Add(
                    new Vector3(
                        x,
                        ArchHeight(x),
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_AddArgument3_Z
                        )
                    )
                );
            }

            Mesh darkMesh = new Mesh
            {
                name = RoomAppearanceConstants.LancetAperture,
            };
            darkMesh.SetVertices(outline);
            List<Vector2> apertureUv = new List<Vector2>();
            foreach (Vector3 p in outline)
            {
                apertureUv.Add(
                    new Vector2(
                        (p.x / width)
                            + GameConfiguration.Float(
                                Room_Appearance_AddWindow_AddArgument1_X
                            ),
                        (p.y - bottom) / height
                    )
                );
            }

            darkMesh.SetUVs(0, apertureUv);
            List<int> apertureTriangles = new List<int>();
            for (int i = 1; i + 1 < outline.Count; i++)
            {
                apertureTriangles.Add(0);
                apertureTriangles.Add(i);
                apertureTriangles.Add(i + 1);
            }

            darkMesh.SetTriangles(apertureTriangles, 0);
            darkMesh.RecalculateNormals();
            darkMesh.RecalculateBounds();
            GameObject aperture = new GameObject(
                RoomAppearanceConstants.DarkRecess
            );
            aperture.transform.SetParent(window.transform, false);
            aperture.AddComponent<MeshFilter>().sharedMesh = darkMesh;
            MeshRenderer recess = aperture.AddComponent<MeshRenderer>();
            recess.sharedMaterial = this._glass;
            recess.shadowCastingMode = ShadowCastingMode.Off;
            this._ownedMeshes.Add(darkMesh);

            for (int i = 0; i < segments; i++)
            {
                float x0 = Mathf.Lerp(-half, half, (float)i / segments);
                float x1 = Mathf.Lerp(-half, half, (float)(i + 1) / segments);
                Bar(
                    window.transform,
                    RoomAppearanceConstants.ArchVoussoir,
                    new Vector3(
                        x0,
                        ArchHeight(x0),
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BarArgument3_Z
                        )
                    ),
                    new Vector3(
                        x1,
                        ArchHeight(x1),
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BarArgument3_Z2
                        )
                    ),
                    frame,
                    GameConfiguration.Float(Room_Appearance_AddWindow_BarArg6),
                    this._trim
                );
            }

            Box(
                window.transform,
                RoomAppearanceConstants.StoneSill,
                new Vector3(
                    0,
                    bottom,
                    GameConfiguration.Float(
                        Room_Appearance_AddWindow_BoxArgument3_Z
                    )
                ),
                new Vector3(
                    width
                        + (
                            frame
                            * GameConfiguration.Float(
                                Room_Appearance_AddWindow_BoxArgument1_X
                            )
                        ),
                    frame,
                    GameConfiguration.Float(
                        Room_Appearance_AddWindow_BoxArgument3_Z2
                    )
                ),
                this._trim
            );
            foreach (float side in new[] { -1f, 1f })
            {
                float pointY3 =
                    (bottom + spring)
                    * GameConfiguration.Float(
                        Room_Appearance_AddWindow_BoxArgument2_Y
                    );
                Box(
                    window.transform,
                    RoomAppearanceConstants.StoneJamb,
                    new Vector3(
                        side * half,
                        pointY3,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z3
                        )
                    ),
                    new Vector3(
                        frame,
                        spring - bottom,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z4
                        )
                    ),
                    this._trim
                );
            }

            int bars = Mathf.Clamp(
                Mathf.RoundToInt(
                    width
                        / GameConfiguration.Float(
                            Room_Appearance_AddWindow_Bars
                        )
                ),
                GameConfiguration.Integer(Room_Appearance_AddWindow_Bars2),
                GameConfiguration.Integer(Room_Appearance_AddWindow_Bars3)
            );
            for (int i = 1; i < bars; i++)
            {
                float x = Mathf.Lerp(-half, half, (float)i / bars);
                float barTop =
                    ArchHeight(x)
                    - (
                        frame
                        * GameConfiguration.Float(
                            Room_Appearance_AddWindow_BarTop
                        )
                    );
                float pointY =
                    (bottom + barTop)
                    * GameConfiguration.Float(
                        Room_Appearance_AddWindow_BoxArgument2_Y2
                    );
                Box(
                    window.transform,
                    RoomAppearanceConstants.ForgedIronBar,
                    new Vector3(
                        x,
                        pointY,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z5
                        )
                    ),
                    new Vector3(
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument1_X2
                        ),
                        barTop - bottom,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z6
                        )
                    ),
                    this._iron
                );
                float pointY2 =
                    bottom
                    + (
                        height
                        * GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument2_Y3
                        )
                    );
                Box(
                    window.transform,
                    RoomAppearanceConstants.HammeredIronCollar,
                    new Vector3(
                        x,
                        pointY2,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z7
                        )
                    ),
                    new Vector3(
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument1_X3
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument2_Y4
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z8
                        )
                    ),
                    this._iron
                );
            }

            foreach (
                float y in new[]
                {
                    bottom
                        + (
                            height
                            * GameConfiguration.Float(
                                Room_Appearance_AddWindow_Value
                            )
                        ),
                    bottom
                        + (
                            height
                            * GameConfiguration.Float(
                                Room_Appearance_AddWindow_Value2
                            )
                        ),
                }
            )
            {
                Box(
                    window.transform,
                    RoomAppearanceConstants.IronCrossbar,
                    new Vector3(
                        0f,
                        y,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z9
                        )
                    ),
                    new Vector3(
                        width,
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument2_Y5
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddWindow_BoxArgument3_Z10
                        )
                    ),
                    this._iron
                );
            }

            if (!illuminate)
            {
                return;
            }

            Light light = new GameObject(
                RoomAppearanceConstants.ColdMoonlightThroughIronGrille
            ).AddComponent<Light>();
            light.transform.SetParent(window.transform, false);
            float pointY4 =
                height
                * GameConfiguration.Float(
                    Room_Appearance_AddWindow_LocalPosition_Y
                );
            light.transform.localPosition = new Vector3(
                0f,
                pointY4,
                GameConfiguration.Float(
                    Room_Appearance_AddWindow_LocalPosition_Z
                )
            );
            float pointY5 = -GameConfiguration.Float(
                Room_Appearance_AddWindow_LocalRotation_Y
            );
            light.transform.localRotation = Quaternion.LookRotation(
                new Vector3(
                    GameConfiguration.Float(
                        Room_Appearance_AddWindow_LocalRotation_X
                    ),
                    pointY5,
                    1f
                )
            );
            light.type = LightType.Spot;
            light.color = new Color(
                GameConfiguration.Float(Room_Appearance_AddWindow_Color_R),
                GameConfiguration.Float(Room_Appearance_AddWindow_Color_G),
                GameConfiguration.Float(Room_Appearance_AddWindow_Color_B)
            );
            light.intensity = GameConfiguration.Float(
                Room_Appearance_AddWindow_Intensity
            );
            light.range = GameConfiguration.Float(
                Room_Appearance_AddWindow_Range
            );
            light.spotAngle = GameConfiguration.Float(
                Room_Appearance_AddWindow_SpotAngle
            );
            light.innerSpotAngle = GameConfiguration.Float(
                Room_Appearance_AddWindow_InnerSpotAngle
            );
            light.cookie = this._windowCookie;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = GameConfiguration.Float(
                Room_Appearance_AddWindow_ShadowStrength
            );
            light.shadowBias = GameConfiguration.Float(
                Room_Appearance_AddWindow_ShadowBias
            );
            light.shadowNormalBias = GameConfiguration.Float(
                Room_Appearance_AddWindow_ShadowNormalBias
            );
            light.shadowNearPlane = GameConfiguration.Float(
                Room_Appearance_AddWindow_ShadowNearPlane
            );
        }

        /// <summary>Adds sconces.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="walls">The walls.</param>
        /// <param name="decoratedWalls">The decorated walls.</param>
        /// <returns>The resulting int.</returns>
        private int AddSconces(
            MRUKRoom room,
            List<MRUKAnchor> walls,
            HashSet<MRUKAnchor> decoratedWalls
        )
        {
            int count = 0;
            this.PlaceWallSconces(room, walls, decoratedWalls, ref count);

            return count;
        }

        /// <summary>Adds sconce.</summary>
        /// <param name="center">The center.</param>
        /// <param name="inward">The inward.</param>
        /// <param name="index">The index.</param>
        private void AddSconce(Vector3 center, Vector3 inward, int index)
        {
            GameObject sconce = new GameObject(
                RoomAppearanceConstants.FlickeringIronWallTorch
            );
            sconce.transform.SetParent(this._decoration.transform, false);
            sconce.transform.SetPositionAndRotation(
                center
                    + (
                        inward
                        * GameConfiguration.Float(
                            Room_Appearance_AddSconce_SetPositionAndRotationArg1
                        )
                    ),
                Quaternion.LookRotation(inward, Vector3.up)
            );
            Transform root = sconce.transform;
            float pointY6 = -GameConfiguration.Float(
                Room_Appearance_AddSconce_BoxArgument2_Y
            );
            Box(
                root,
                RoomAppearanceConstants.ForgedWallPlate,
                new Vector3(
                    0f,
                    pointY6,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument3_Z
                    )
                ),
                new Vector3(
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument1_X
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument2_Y2
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument3_Z2
                    )
                ),
                this._iron
            );
            float pointY7 = -GameConfiguration.Float(
                Room_Appearance_AddSconce_BarArgument2_Y
            );
            float pointY8 = -GameConfiguration.Float(
                Room_Appearance_AddSconce_BarArgument2_Y2
            );
            Bar(
                root,
                RoomAppearanceConstants.IronSupport,
                new Vector3(
                    0f,
                    pointY7,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BarArgument3_Z
                    )
                ),
                new Vector3(
                    0f,
                    pointY8,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BarArgument3_Z2
                    )
                ),
                GameConfiguration.Float(Room_Appearance_AddSconce_BarArg5),
                GameConfiguration.Float(Room_Appearance_AddSconce_BarArg6),
                this._iron
            );
            float pointY9 = -GameConfiguration.Float(
                Room_Appearance_AddSconce_BarArgument2_Y3
            );
            Bar(
                root,
                RoomAppearanceConstants.TimberTorch,
                new Vector3(
                    0f,
                    pointY9,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BarArgument3_Z3
                    )
                ),
                new Vector3(
                    0f,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BarArgument2_Y4
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BarArgument3_Z4
                    )
                ),
                GameConfiguration.Float(Room_Appearance_AddSconce_BarArg52),
                GameConfiguration.Float(Room_Appearance_AddSconce_BarArg62),
                this._moulding
            );
            Box(
                root,
                RoomAppearanceConstants.IronTorchBand,
                new Vector3(
                    0f,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument2_Y3
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument3_Z3
                    )
                ),
                new Vector3(
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument1_X2
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument2_Y4
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument3_Z4
                    )
                ),
                this._iron
            );
            foreach (float side in new[] { -1f, 1f })
            {
                Bar(
                    root,
                    RoomAppearanceConstants.IronBasket,
                    new Vector3(
                        side
                            * GameConfiguration.Float(
                                Room_Appearance_AddSconce_BarArgument1_X
                            ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconce_BarArgument2_Y5
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconce_BarArgument3_Z5
                        )
                    ),
                    new Vector3(
                        side
                            * GameConfiguration.Float(
                                Room_Appearance_AddSconce_BarArgument1_X2
                            ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconce_BarArgument2_Y6
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconce_BarArgument3_Z6
                        )
                    ),
                    GameConfiguration.Float(Room_Appearance_AddSconce_BarArg53),
                    GameConfiguration.Float(Room_Appearance_AddSconce_BarArg63),
                    this._iron
                );
            }

            Box(
                root,
                RoomAppearanceConstants.IronEmberTray,
                new Vector3(
                    0f,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument2_Y5
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument3_Z5
                    )
                ),
                new Vector3(
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument1_X3
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument2_Y6
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_BoxArgument3_Z6
                    )
                ),
                this._iron
            );

            Transform fire = this.CreateTorchFlame(root);
            if (this._dustMaterial)
            {
                this.AddTorchEmbers(root);
            }

            Light light = new GameObject(
                RoomAppearanceConstants.LowAmberTorchlight
            ).AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(
                0f,
                GameConfiguration.Float(
                    Room_Appearance_AddSconce_LocalPosition_Y
                ),
                GameConfiguration.Float(
                    Room_Appearance_AddSconce_LocalPosition_Z
                )
            );
            float pointY10 = -GameConfiguration.Float(
                Room_Appearance_AddSconce_LocalRotation_Y
            );
            light.transform.localRotation = Quaternion.LookRotation(
                new Vector3(
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_LocalRotation_X
                    ),
                    pointY10,
                    1f
                )
            );
            light.type = LightType.Spot;
            light.color = new Color(
                1f,
                GameConfiguration.Float(Room_Appearance_AddSconce_Color_G),
                GameConfiguration.Float(Room_Appearance_AddSconce_Color_B)
            );
            light.range = GameConfiguration.Float(
                Room_Appearance_AddSconce_Range
            );
            light.spotAngle = GameConfiguration.Float(
                Room_Appearance_AddSconce_SpotAngle
            );
            light.innerSpotAngle = GameConfiguration.Float(
                Room_Appearance_AddSconce_InnerSpotAngle
            );
            light.shadows = LightShadows.Soft;
            light.shadowStrength = GameConfiguration.Float(
                Room_Appearance_AddSconce_ShadowStrength
            );
            light.shadowBias = GameConfiguration.Float(
                Room_Appearance_AddSconce_ShadowBias
            );
            light.shadowNormalBias = GameConfiguration.Float(
                Room_Appearance_AddSconce_ShadowNormalBias
            );
            light.shadowNearPlane = GameConfiguration.Float(
                Room_Appearance_AddSconce_ShadowNearPlane
            );
            Light glow = new GameObject(
                RoomAppearanceConstants.LocalTorchGlow
            ).AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = new Vector3(
                0f,
                GameConfiguration.Float(
                    Room_Appearance_AddSconce_LocalPosition_Y2
                ),
                GameConfiguration.Float(
                    Room_Appearance_AddSconce_LocalPosition_Z2
                )
            );
            glow.type = LightType.Point;
            glow.color = light.color;
            glow.range = GameConfiguration.Float(
                Room_Appearance_AddSconce_Range2
            );
            glow.intensity = GameConfiguration.Float(
                Room_Appearance_AddSconce_Intensity
            );
            glow.shadows = LightShadows.None;
            float phase =
                index
                * GameConfiguration.Float(
                    Room_Appearance_AddSconce_ConfigureArg4
                );
            sconce
                .AddComponent<TorchFlicker>()
                .Configure(
                    light,
                    fire,
                    GameConfiguration.Float(
                        Room_Appearance_AddSconce_ConfigureArg3
                    ),
                    phase,
                    glow
                );
        }

        /// <summary>Creates torch flame.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <returns>The resulting transform.</returns>
        private Transform CreateTorchFlame(Transform parent)
        {
            Mesh mesh = new Mesh
            {
                name = RoomAppearanceConstants.SmallPointedTorchFlame,
            };
            int sides = GameConfiguration.Integer(
                Room_Appearance_CreateTorchFlame_Sides
            );
            float[] heights =
            {
                0f,
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Heights
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Heights2
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Heights3
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Heights4
                ),
            };
            float[] radii =
            {
                GameConfiguration.Float(Room_Appearance_CreateTorchFlame_Radii),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Radii2
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Radii3
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Radii4
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_Radii5
                ),
            };
            List<Vector3> vertices = new List<Vector3>();
            List<int> indices = new List<int>();
            for (int ring = 0; ring < heights.Length; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    float angle =
                        side
                        * Mathf.PI
                        * GameConfiguration.Float(
                            Room_Appearance_CreateTorchFlame_Angle
                        )
                        / sides;
                    float taper =
                        heights[ring]
                        * heights[ring]
                        * GameConfiguration.Float(
                            Room_Appearance_CreateTorchFlame_Taper
                        );
                    vertices.Add(
                        new Vector3(
                            (Mathf.Cos(angle) * radii[ring]) + taper,
                            heights[ring],
                            Mathf.Sin(angle) * radii[ring]
                        )
                    );
                    if (ring == 0)
                    {
                        continue;
                    }

                    int a = ((ring - 1) * sides) + side;
                    int b = ((ring - 1) * sides) + ((side + 1) % sides);
                    int c = (ring * sides) + ((side + 1) % sides);
                    int d = (ring * sides) + side;
                    indices.AddRange(new[] { a, d, c, a, c, b });
                }
            }

            int tip = vertices.Count;
            vertices.Add(
                new Vector3(
                    GameConfiguration.Float(
                        Room_Appearance_CreateTorchFlame_AddArgument1_X
                    ),
                    1f,
                    GameConfiguration.Float(
                        Room_Appearance_CreateTorchFlame_AddArgument3_Z
                    )
                )
            );
            for (int side = 0; side < sides; side++)
            {
                indices.AddRange(
                    new[]
                    {
                        ((heights.Length - 1) * sides) + side,
                        tip,
                        ((heights.Length - 1) * sides) + ((side + 1) % sides),
                    }
                );
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            this._ownedMeshes.Add(mesh);

            GameObject fire = new GameObject(
                RoomAppearanceConstants.SmallFlickeringFlame
            );
            fire.transform.SetParent(parent, false);
            fire.transform.localPosition = new Vector3(
                0f,
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalPosition_Y
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalPosition_Z
                )
            );
            fire.transform.localScale = new Vector3(
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalScale_X
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalScale_Y
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalScale_Z
                )
            );
            fire.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer outer = fire.AddComponent<MeshRenderer>();
            outer.sharedMaterial = this._flame;
            outer.shadowCastingMode = ShadowCastingMode.Off;

            GameObject core = new GameObject(
                RoomAppearanceConstants.WarmFlameCore
            );
            core.transform.SetParent(fire.transform, false);
            core.transform.localPosition = new Vector3(
                0f,
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalPosition_Y2
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalPosition_Z2
                )
            );
            core.transform.localScale = new Vector3(
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalScale_X2
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalScale_Y2
                ),
                GameConfiguration.Float(
                    Room_Appearance_CreateTorchFlame_LocalScale_Z2
                )
            );
            core.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer inner = core.AddComponent<MeshRenderer>();
            inner.sharedMaterial = this._flame;
            inner.shadowCastingMode = ShadowCastingMode.Off;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(
                RoomAppearanceConstants.BaseColor,
                new Color(
                    1f,
                    GameConfiguration.Float(
                        Room_Appearance_CreateTorchFlame_SetColorArgument2_G
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_CreateTorchFlame_SetColorArgument3_B
                    )
                )
            );
            inner.SetPropertyBlock(properties);
            return fire.transform;
        }

        /// <summary>Adds torch embers.</summary>
        /// <param name="parent">The parent transform or container.</param>
        private void AddTorchEmbers(Transform parent)
        {
            GameObject sparks = new GameObject(
                RoomAppearanceConstants.TinyDriftingTorchEmbers
            );
            sparks.transform.SetParent(parent, false);
            sparks.transform.localPosition = new Vector3(
                0f,
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_LocalPosition_Y
                ),
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_LocalPosition_Z
                )
            );
            ParticleSystem particles = sparks.AddComponent<ParticleSystem>();
            particles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.maxParticles = GameConfiguration.Integer(
                Room_Appearance_AddTorchEmbers_MaxParticles
            );
            main.startLifetime = new ParticleSystem.MinMaxCurve(
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_StartLifetime
                ),
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_StartLifetime2
                )
            );
            main.startSize = new ParticleSystem.MinMaxCurve(
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_StartSize
                ),
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_StartSize2
                )
            );
            main.startSpeed = new ParticleSystem.MinMaxCurve(
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_StartSpeed
                ),
                GameConfiguration.Float(
                    Room_Appearance_AddTorchEmbers_StartSpeed2
                )
            );
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(
                    1f,
                    GameConfiguration.Float(
                        Room_Appearance_AddTorchEmbers_StartColor_G
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddTorchEmbers_StartColor_B
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddTorchEmbers_StartColor_A
                    )
                ),
                new Color(
                    1f,
                    GameConfiguration.Float(
                        Room_Appearance_AddTorchEmbers_StartColor_G2
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddTorchEmbers_StartColor_B2
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddTorchEmbers_StartColor_A2
                    )
                )
            );
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = GameConfiguration.Float(
                Room_Appearance_AddTorchEmbers_RateOverTime
            );
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = GameConfiguration.Float(
                Room_Appearance_AddTorchEmbers_Radius
            );
            ParticleSystem.VelocityOverLifetimeModule velocity =
                particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(
                -GameConfiguration.Float(Room_Appearance_AddTorchEmbers_X),
                GameConfiguration.Float(Room_Appearance_AddTorchEmbers_X2)
            );
            velocity.y = new ParticleSystem.MinMaxCurve(
                GameConfiguration.Float(Room_Appearance_AddTorchEmbers_Y),
                GameConfiguration.Float(Room_Appearance_AddTorchEmbers_Y2)
            );
            velocity.z = new ParticleSystem.MinMaxCurve(
                -GameConfiguration.Float(Room_Appearance_AddTorchEmbers_Z),
                GameConfiguration.Float(Room_Appearance_AddTorchEmbers_Z2)
            );
            ParticleSystem.ColorOverLifetimeModule color =
                particles.colorOverLifetime;
            color.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(
                        GameConfiguration.Float(
                            Room_Appearance_AddTorchEmbers_SetKeysArg1
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddTorchEmbers_SetKeysArg2
                        )
                    ),
                    new GradientAlphaKey(0f, 1f),
                }
            );
            color.color = fade;
            ParticleSystemRenderer renderer =
                sparks.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = this._dustMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            particles.Play();
        }

        /// <summary>Adds ambient light.</summary>
        /// <param name="center">The center.</param>
        private void AddAmbientLight(Vector3 center)
        {
            float lightZ = -GameConfiguration.Float(
                Room_Appearance_AddAmbientLight_Value_Z2
            );
            foreach (
                Vector3 direction in new[]
                {
                    new Vector3(
                        GameConfiguration.Float(
                            Room_Appearance_AddAmbientLight_Value_X
                        ),
                        -1f,
                        GameConfiguration.Float(
                            Room_Appearance_AddAmbientLight_Value_Z
                        )
                    ),
                    new Vector3(
                        -GameConfiguration.Float(
                            Room_Appearance_AddAmbientLight_Value_X2
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddAmbientLight_Value_Y
                        ),
                        lightZ
                    ),
                }
            )
            {
                Light light = new GameObject(
                    RoomAppearanceConstants.FaintColdAmbientBounce
                ).AddComponent<Light>();
                light.transform.SetParent(this._decoration.transform, false);
                light.transform.SetPositionAndRotation(
                    center,
                    Quaternion.LookRotation(direction)
                );
                light.type = LightType.Directional;
                light.color = new Color(
                    GameConfiguration.Float(
                        Room_Appearance_AddAmbientLight_Color_R
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddAmbientLight_Color_G
                    ),
                    GameConfiguration.Float(
                        Room_Appearance_AddAmbientLight_Color_B
                    )
                );
                light.intensity = GameConfiguration.Float(
                    Room_Appearance_AddAmbientLight_Intensity
                );
                light.shadows = LightShadows.None;
            }
        }

        /// <summary>Clears room.</summary>
        private void ClearRoom()
        {
            this._locomotion?.Reset();
            if (this._furnitureSpawner)
            {
                this._furnitureSpawner.Clear();
            }

            if (this._effectMesh)
            {
                this._effectMesh.DestroyMesh();
                Destroy(this._effectMesh.gameObject);
            }

            if (this._decoration)
            {
                Destroy(this._decoration);
            }

            foreach (Mesh mesh in this._ownedMeshes)
            {
                if (mesh)
                {
                    Destroy(mesh);
                }
            }

            this._ownedMeshes.Clear();
            this._reliefRenderers.Clear();
            this._effectMesh = null;
            this._decoration = null;
            this._vaultBuilt = false;
            this._currentRoom = null;
        }

        /// <summary>Releases resources owned by the component.</summary>
        private void OnDestroy()
        {
            if (this._mruk)
            {
                this._mruk.RoomUpdatedEvent.RemoveListener(this.OnRoomUpdated);
            }

            this.ClearRoom();
        }

        /// <summary>
        /// Checks for room localization changes and refreshes the theme.
        /// </summary>
        private void RefreshLocalizedRoom()
        {
            if (Time.unscaledTime >= this._nextCheck)
            {
                this._nextCheck =
                    Time.unscaledTime
                    + GameConfiguration.Float(Room_Appearance_Update_NextCheck);
                MRUKRoom room = (
                    this._locomotion.IsDisplaced
                    && this._currentRoom
                    && this._mruk.IsWorldLockActive
                ) switch
                {
                    true => this._currentRoom,
                    false when this._mruk.IsInitialized =>
                        this._mruk.GetCurrentRoom(),
                    false => null,
                };
                if (
                    room
                    && (
                        room != this._currentRoom
                        || (this._rebuild && !this._locomotion.IsDisplaced)
                    )
                    && HasGeometry(room)
                )
                {
                    this.DressRoom(room);
                }
                else if (!room && this._currentRoom)
                {
                    this.ClearRoom();
                }
            }
        }

        /// <summary>
        /// Updates the visibility of the MRUK backing meshes.
        /// </summary>
        /// <param name="visible">The visible.</param>
        private void UpdateSurfaceVisibility(bool visible)
        {
            if (this._effectMesh)
            {
                foreach (
                    KeyValuePair<
                        MRUKAnchor,
                        EffectMesh.EffectMeshObject
                    > pair in this._effectMesh.EffectMeshObjects
                )
                {
                    if (
                        pair.Value.effectMeshGO
                        && pair.Value.effectMeshGO.TryGetComponent(
                            out MeshRenderer renderer
                        )
                    )
                    {
                        renderer.enabled =
                            visible
                            && !this._furnitureSpawner.HasModel(pair.Key)
                            && !(
                                this._vaultBuilt
                                && pair.Key.HasAnyLabel(Labels.CEILING)
                            );
                    }
                }
            }
        }

        /// <summary>Decorates the measured window anchors.</summary>
        /// <param name="room">The room.</param>
        /// <param name="physicalWindows">
        /// The physical windows updated by this operation.
        /// </param>
        private void DecoratePhysicalWindows(
            MRUKRoom room,
            ref int physicalWindows
        )
        {
            foreach (MRUKAnchor anchor in room.Anchors)
            {
                if (
                    !anchor.HasAnyLabel(Labels.WINDOW_FRAME)
                    || !anchor.PlaneRect.HasValue
                )
                {
                    continue;
                }

                Rect rect = anchor.PlaneRect.Value;
                if (
                    rect.width
                        < GameConfiguration.Float(
                            Room_Appearance_DressRoom_Value
                        )
                    || rect.height
                        < GameConfiguration.Float(
                            Room_Appearance_DressRoom_Value2
                        )
                )
                {
                    continue;
                }

                Vector3 center = anchor.transform.TransformPoint(rect.center);
                bool illuminate3 =
                    physicalWindows
                    < GameConfiguration.Integer(
                        Room_Appearance_DressRoom_AddWindowArg4
                    );
                this.AddWindow(
                    center,
                    Inward(room, anchor, center),
                    rect.size,
                    illuminate3
                );
                physicalWindows++;
            }
        }

        /// <summary>
        /// Adds decorative windows where the physical room has too few.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="windows">The windows.</param>
        /// <param name="physicalWindows">The physical windows.</param>
        /// <param name="addedWindows">
        /// The added windows updated by this operation.
        /// </param>
        /// <param name="walls">The walls.</param>
        /// <param name="decoratedWalls">The decorated walls.</param>
        private void AddMissingWindows(
            MRUKRoom room,
            List<Rect> windows,
            int physicalWindows,
            ref int addedWindows,
            List<MRUKAnchor> walls,
            HashSet<MRUKAnchor> decoratedWalls
        )
        {
            foreach (MRUKAnchor wall in walls)
            {
                if (physicalWindows + addedWindows >= MinimumWindows)
                {
                    break;
                }

                if (!wall.HasAnyLabel(Walls) || !wall.PlaneRect.HasValue)
                {
                    continue;
                }

                windows.Clear();
                if (!TryFindWindow(room, wall, windows, out Rect candidate))
                {
                    continue;
                }

                Vector3 center = wall.transform.TransformPoint(
                    candidate.center
                );
                bool illuminate2 =
                    physicalWindows + addedWindows
                    < GameConfiguration.Integer(
                        Room_Appearance_DressRoom_AddWindowArg42
                    );
                this.AddWindow(
                    center,
                    Inward(room, wall, center),
                    candidate.size,
                    illuminate2
                );
                decoratedWalls.Add(wall);
                addedWindows++;
            }
        }

        /// <summary>
        /// Builds relief geometry for the eligible room surfaces.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="triangleCount">
        /// The triangle count updated by this operation.
        /// </param>
        private void BuildMasonryRelief(MRUKRoom room, ref int triangleCount)
        {
            foreach (
                KeyValuePair<
                    MRUKAnchor,
                    EffectMesh.EffectMeshObject
                > pair in this._effectMesh.EffectMeshObjects
            )
            {
                this.ApplyMasonryToSurface(room, ref triangleCount, pair);
            }
        }

        /// <summary>Places torches on the available walls.</summary>
        /// <param name="room">The room.</param>
        /// <param name="walls">The walls.</param>
        /// <param name="decoratedWalls">The decorated walls.</param>
        /// <param name="count">The count updated by this operation.</param>
        private void PlaceWallSconces(
            MRUKRoom room,
            List<MRUKAnchor> walls,
            HashSet<MRUKAnchor> decoratedWalls,
            ref int count
        )
        {
            foreach (MRUKAnchor wall in walls)
            {
                if (
                    count
                    >= GameConfiguration.Integer(
                        Room_Appearance_AddSconces_Value
                    )
                )
                {
                    break;
                }

                if (
                    decoratedWalls.Contains(wall)
                    || !wall.PlaneRect.HasValue
                    || !wall.HasAnyLabel(Walls)
                )
                {
                    continue;
                }

                Rect bounds = wall.PlaneRect.Value;
                if (
                    bounds.width
                        < GameConfiguration.Float(
                            Room_Appearance_AddSconces_Value2
                        )
                    || bounds.height
                        < GameConfiguration.Float(
                            Room_Appearance_AddSconces_Value3
                        )
                )
                {
                    continue;
                }

                List<Rect> occupied = new List<Rect>();
                CollectWallObstacles(room, wall, occupied);

                foreach (
                    float position in new[]
                    {
                        GameConfiguration.Float(
                            Room_Appearance_AddSconces_Value4
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconces_Value5
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconces_Value6
                        ),
                    }
                )
                {
                    float xInput =
                        bounds.xMax
                        - GameConfiguration.Float(
                            Room_Appearance_AddSconces_X2
                        );
                    float x = Mathf.Lerp(
                        bounds.xMin
                            + GameConfiguration.Float(
                                Room_Appearance_AddSconces_X
                            ),
                        xInput,
                        position
                    );
                    float yInput =
                        bounds.height
                        - GameConfiguration.Float(
                            Room_Appearance_AddSconces_Y2
                        );
                    float y =
                        bounds.yMin
                        + Mathf.Min(
                            GameConfiguration.Float(
                                Room_Appearance_AddSconces_Y
                            ),
                            yInput
                        );
                    float clearanceInput2 =
                        y
                        - GameConfiguration.Float(
                            Room_Appearance_AddSconces_Clearance2
                        );
                    Rect clearance = new Rect(
                        x
                            - GameConfiguration.Float(
                                Room_Appearance_AddSconces_Clearance
                            ),
                        clearanceInput2,
                        GameConfiguration.Float(
                            Room_Appearance_AddSconces_Clearance3
                        ),
                        GameConfiguration.Float(
                            Room_Appearance_AddSconces_Clearance4
                        )
                    );
                    if (occupied.Exists(other => other.Overlaps(clearance)))
                    {
                        continue;
                    }

                    Vector3 center = wall.transform.TransformPoint(
                        new Vector2(x, y)
                    );
                    this.AddSconce(center, Inward(room, wall, center), count);
                    count++;
                    break;
                }
            }
        }

        /// <summary>Applies relief to one eligible MRUK surface.</summary>
        /// <param name="room">The room.</param>
        /// <param name="triangleCount">
        /// The triangle count updated by this operation.
        /// </param>
        /// <param name="pair">The pair.</param>
        private void ApplyMasonryToSurface(
            MRUKRoom room,
            ref int triangleCount,
            KeyValuePair<MRUKAnchor, EffectMesh.EffectMeshObject> pair
        )
        {
            MRUKAnchor anchor = pair.Key;
            bool isFloor = anchor.HasAnyLabel(Labels.FLOOR);
            bool isCeiling = anchor.HasAnyLabel(Labels.CEILING);
            if (
                !(anchor.HasAnyLabel(Walls) || isFloor || isCeiling)
                || (isCeiling && this._vaultBuilt)
            )
            {
                return;
            }

            if (
                !pair.Value.effectMeshGO.TryGetComponent(
                    out MeshRenderer backing
                )
            )
            {
                return;
            }

            Vector3 inward = isFloor switch
            {
                true => Vector3.up,
                false when isCeiling => Vector3.down,
                false => Inward(room, anchor, anchor.transform.position),
            };
            float spacing = isFloor
                ? GameConfiguration.Float(Room_Appearance_AddMasonry_Blocks)
                : GameConfiguration.Float(Room_Appearance_AddMasonry_Blocks2);
            float depth2 = isFloor
                ? GameConfiguration.Float(Room_Appearance_AddMasonry_Blocks3)
                : GameConfiguration.Float(Room_Appearance_AddMasonry_Blocks4);
            MeshRenderer blocks = MasonryRelief.Attach(
                backing,
                pair.Value.mesh,
                this._masonry,
                this._mortar,
                inward,
                (spacing, depth2),
                isFloor
            );
            if (!blocks)
            {
                return;
            }

            Mesh mesh = blocks.GetComponent<MeshFilter>().sharedMesh;
            this._reliefRenderers.Add(blocks);
            this._ownedMeshes.Add(mesh);
            triangleCount +=
                (int)mesh.GetIndexCount(0)
                / GameConfiguration.Integer(
                    Room_Appearance_AddMasonry_TriangleCount
                );
        }
    }
}
