using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Meta.XR.MRUtilityKit;
using RoomGeneration;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.UI;
using Labels = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

namespace EnvironmentSandbox
{
    [RequireComponent(typeof(MRUK))]
    public sealed class ScannedRoomTextures : MonoBehaviour
    {
        private const string Log = "[Textured MRUK]";
        private const Labels Furniture = Labels.TABLE | Labels.COUCH | Labels.STORAGE | Labels.BED |
            Labels.SCREEN | Labels.LAMP | Labels.PLANT | Labels.OTHER;

        [SerializeField] private Material stone;
        [SerializeField] private Material floor;
        [SerializeField] private Material ceiling;
        [SerializeField] private Material ribs;
        [SerializeField] private Material doors;
        [SerializeField] private Material furniture;
        [SerializeField] private Text status;

        private readonly List<EffectMesh> surfaces = new();
        private readonly List<Mesh> vaultMeshes = new();
        private bool showTextures = true;
        private string summary;

        private async void Start()
        {
            if (Application.isEditor)
            {
                SetStatus("Lancez cette scène sur le Quest pour charger une pièce");
                return;
            }

            try
            {
                bool granted = await RequestScenePermission();
                if (!this)
                    return;
                if (!granted)
                {
                    SetStatus("Accès aux données spatiales refusé");
                    Debug.LogWarning($"{Log} Spatial data permission denied.", this);
                    return;
                }

                MRUK mruk = GetComponent<MRUK>();
                SetStatus("Chargement de la pièce MRUK…");
                MRUK.LoadDeviceResult result = await mruk.LoadSceneFromDevice();
                if (!this)
                    return;
                Debug.Log($"{Log} LoadSceneFromDevice: {result}, rooms: {mruk.Rooms.Count}.", this);
                if (result != MRUK.LoadDeviceResult.Success)
                {
                    SetStatus($"Relevé MRUK indisponible · {result}");
                    return;
                }

                float deadline = Time.realtimeSinceStartup + 5f;
                MRUKRoom room = mruk.GetCurrentRoom();
                while (!room && Time.realtimeSinceStartup < deadline)
                {
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                    room = mruk.GetCurrentRoom();
                }

                if (room)
                    Apply(room);
                else
                    SetStatus("Placez-vous dans la pièce enregistrée par le Quest");
            }
            catch (OperationCanceledException) when (!this) { }
            catch (Exception error)
            {
                if (this)
                    SetStatus("Erreur pendant le chargement du décor");
                Debug.LogException(error, this);
            }
        }

        private static Task<bool> RequestScenePermission()
        {
            const string permission = OVRPermissionsRequester.ScenePermission;
            if (Permission.HasUserAuthorizedPermission(permission))
                return Task.FromResult(true);

            var result = new TaskCompletionSource<bool>();
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => result.TrySetResult(true);
            callbacks.PermissionDenied += _ => result.TrySetResult(false);
            Permission.RequestUserPermission(permission, callbacks);
            return result.Task;
        }

        private void SetStatus(string message) => status.text = message;

        private void Apply(MRUKRoom room)
        {
            Labels wallLabel = room.WallAnchors.Exists(wall => wall.HasAnyLabel(Labels.WALL_FACE))
                ? Labels.WALL_FACE : Labels.INNER_WALL_FACE;
            EffectMesh wallGeometry = AddSurface(room, stone, wallLabel, Labels.DOOR_FRAME);
            CloseWallTextureLoop(wallGeometry);
            int wallCount = wallGeometry.EffectMeshObjects.Count;
            int floorCount = AddSurface(room, floor, Labels.FLOOR).EffectMeshObjects.Count;
            int vaultCount = AddVaults(room, wallGeometry);
            EffectMesh doorGeometry = AddSurface(room, doors, Labels.DOOR_FRAME,
                coordinates: EffectMesh.AnchorTextureCoordinateMode.STRETCH, castShadows: true);
            foreach (var door in doorGeometry.EffectMeshObjects)
            {
                if (door.Key.ParentAnchor)
                {
                    // Keep the doorway face clear of the wall's cut edge even if the anchors coincide.
                    door.Value.effectMeshGO.transform.position += door.Key.ParentAnchor.transform.forward * 0.012f;
                }
            }
            int doorCount = doorGeometry.EffectMeshObjects.Count;
            int furnitureCount = AddFurniture(room);

            if (wallCount + floorCount + vaultCount + doorCount + furnitureCount == 0)
            {
                SetStatus("Aucune surface texturable dans ce relevé MRUK");
                Debug.LogWarning($"{Log} No textured surfaces were generated.", this);
                return;
            }

            summary = $"Murs {wallCount} · Sol {floorCount} · Voûtes {vaultCount} · Portes {doorCount} · Meubles {furnitureCount}";
            Debug.Log($"{Log} {summary}", this);
            ShowStatus();
        }

        private EffectMesh AddSurface(MRUKRoom room, Material material, Labels labels, Labels openings = 0,
            EffectMesh.AnchorTextureCoordinateMode coordinates = EffectMesh.AnchorTextureCoordinateMode.METRIC,
            bool castShadows = false)
        {
            EffectMesh geometry = CreateLayer(material, castShadows);
            geometry.Labels = labels;
            geometry.CutHoles = openings;
            geometry.textureCoordinateModes[0].AnchorUV = coordinates;
            geometry.CreateMesh(room);
            return geometry;
        }

        private static void CloseWallTextureLoop(EffectMesh geometry)
        {
            float perimeter = 0f;
            foreach (MRUKAnchor wall in geometry.EffectMeshObjects.Keys)
                perimeter += wall.PlaneRect.Value.width;
            if (perimeter < 0.01f)
                return;

            float scale = Mathf.Max(1f, Mathf.Round(perimeter)) / perimeter;
            foreach (var wall in geometry.EffectMeshObjects.Values)
            {
                Vector2[] uv = wall.mesh.uv;
                for (int i = 0; i < uv.Length; i++)
                    uv[i].x *= scale;
                wall.mesh.uv = uv;
            }
        }

        private int AddVaults(MRUKRoom room, EffectMesh wallGeometry)
        {
            EffectMesh geometry = CreateLayer(ceiling);
            var walls = new List<WallSurface>();
            foreach (var wall in wallGeometry.EffectMeshObjects)
            {
                Vector3[] vertices = wall.Value.mesh.vertices;
                Vector2[] uv = wall.Value.mesh.uv;
                if (vertices.Length == 0 || !wall.Key.PlaneRect.HasValue)
                    continue;

                int left = 0;
                int right = 0;
                for (int i = 1; i < vertices.Length; i++)
                {
                    if (vertices[i].x < vertices[left].x) left = i;
                    if (vertices[i].x > vertices[right].x) right = i;
                }
                float width = vertices[right].x - vertices[left].x;
                if (width > 0.001f)
                    walls.Add(new WallSurface(wall.Key.transform, wall.Key.PlaneRect.Value, vertices[left], uv[left],
                        (uv[right].x - uv[left].x) / width));
            }
            foreach (MRUKAnchor anchor in room.CeilingAnchors)
            {
                if (!anchor.PlaneRect.HasValue || anchor.PlaneBoundary2D is not { Count: >= 3 })
                    continue;

                EffectMesh.EffectMeshObject instance = geometry.CreateEffectMesh(anchor);
                if (instance == null)
                    continue;

                Mesh plane = instance.mesh;
                Vector3 up = anchor.transform.InverseTransformDirection(Vector3.up);
                Mesh vault = ScannedCeilingVault.Create(plane, anchor.PlaneBoundary2D, up,
                    (edge, point) => JoinWallTop(anchor.transform, walls, edge, point));
                if (!vault)
                {
                    geometry.DestroyMesh(anchor);
                    Destroy(plane);
                    continue;
                }

                instance.mesh = vault;
                instance.effectMeshGO.GetComponent<MeshFilter>().sharedMesh = vault;
                instance.effectMeshGO.GetComponent<MeshRenderer>().sharedMaterials = new[] { ceiling, stone, ribs };
                vaultMeshes.Add(vault);
                Destroy(plane);
            }
            return geometry.EffectMeshObjects.Count;
        }

        private readonly struct WallSurface
        {
            public readonly Transform Frame;
            public readonly Rect Rect;
            public readonly Vector3 Origin;
            public readonly Vector2 UV;
            public readonly float UScale;

            public WallSurface(Transform frame, Rect rect, Vector3 origin, Vector2 uv, float uScale)
            {
                Frame = frame;
                Rect = rect;
                Origin = origin;
                UV = uv;
                UScale = uScale;
            }
        }

        private static (Vector3 position, Vector2 uv) JoinWallTop(Transform ceilingFrame,
            List<WallSurface> walls, Vector2 edge, Vector2 point)
        {
            Vector3 midpoint = ceilingFrame.TransformPoint(edge);
            float best = 0.16f;
            WallSurface? nearest = null;
            foreach (WallSurface wall in walls)
            {
                Vector3 local = wall.Frame.InverseTransformPoint(midpoint);
                float beyondEdge = Mathf.Abs(local.x - Mathf.Clamp(local.x, wall.Rect.xMin, wall.Rect.xMax));
                float distance = Mathf.Abs(local.z) + beyondEdge + Mathf.Abs(local.y - wall.Rect.yMax);
                if (distance < best)
                {
                    best = distance;
                    nearest = wall;
                }
            }
            if (nearest is not WallSurface match)
                return (point, new Vector2(point.x + point.y, 0f));

            Vector3 sample = match.Frame.InverseTransformPoint(ceilingFrame.TransformPoint(point));
            Vector3 top = new(Mathf.Clamp(sample.x, match.Rect.xMin, match.Rect.xMax), match.Rect.yMax, 0f);
            var uv = new Vector2(match.UV.x + (top.x - match.Origin.x) * match.UScale,
                match.UV.y + top.y - match.Origin.y);
            return (ceilingFrame.InverseTransformPoint(match.Frame.TransformPoint(top)), uv);
        }

        private int AddFurniture(MRUKRoom room)
        {
            EffectMesh geometry = CreateLayer(furniture, castShadows: true);
            foreach (MRUKAnchor anchor in room.Anchors)
            {
                if (anchor.HasAnyLabel(Furniture) && anchor.VolumeBounds is Bounds bounds &&
                    bounds.size.x > 0f && bounds.size.y > 0f && bounds.size.z > 0f)
                    geometry.CreateEffectMesh(anchor);
            }
            return geometry.EffectMeshObjects.Count;
        }

        private EffectMesh CreateLayer(Material material, bool castShadows = false)
        {
            if (!material)
                throw new InvalidOperationException("A scanned room material is missing.");

            EffectMesh geometry = gameObject.AddComponent<EffectMesh>();
            geometry.SpawnOnStart = MRUK.RoomFilter.None;
            geometry.MeshMaterial = material;
            geometry.CastShadow = castShadows;
            surfaces.Add(geometry);
            return geometry;
        }

        private void Update()
        {
            if (summary == null || !OVRInput.GetDown(OVRInput.RawButton.A | OVRInput.RawButton.X))
                return;

            showTextures = !showTextures;
            foreach (EffectMesh geometry in surfaces)
                geometry.HideMesh = !showTextures;
            ShowStatus();
        }

        private void ShowStatus()
        {
            string action = showTextures ? "A / X pour la vue réelle" : "A / X pour le décor";
            SetStatus($"{summary}\n{action}");
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in vaultMeshes)
                Destroy(mesh);
        }
    }
}
