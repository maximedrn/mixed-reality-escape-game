namespace Project.Spatial.Infrastructure
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Core.Configuration.SettingId;

    public sealed partial class WorkshopCrypt
    {
        private const float MinimumTorchWall = .80f;
        private const int MaximumTrackedTorches = 4;
        private int _trackedRevision = -1;

        /// <summary>Dresses the scan without adding a second room boundary.</summary>
        public void FitTracked(MeshCollider floor, WorkshopRoomScan scan)
        {
            if (this._surfaces && this._trackedRevision == scan.Revision)
            {
                return;
            }

            this.Clear();
            this._trackedRevision = scan.Revision;
            this._surfaces = new GameObject(nameof(WorkshopCrypt)).transform;
            this._surfaces.SetParent(this.transform, false);

            Bounds bounds = floor.bounds;
            foreach (WorkshopSurface surface in scan.Surfaces)
            {
                this.DressSurface(surface);
                if (
                    surface.Kind
                    is WorkshopSurfaceKind.Wall
                        or WorkshopSurfaceKind.Ceiling
                )
                {
                    bounds.Encapsulate(surface.Collider.bounds);
                }
            }

            int lightCount = 0;
            foreach (WorkshopWall wall in scan.Walls)
            {
                if (wall.Width < MinimumTorchWall)
                {
                    continue;
                }

                Vector3 torch = wall.Center;
                torch.y = floor.bounds.max.y + TorchHeight;
                this.Torch(
                    this._surfaces.InverseTransformPoint(torch),
                    this._surfaces.InverseTransformDirection(wall.Inward),
                    lightCount
                );
                if (++lightCount == MaximumTrackedTorches)
                {
                    break;
                }
            }

            RoomShadowLighting.Apply(
                this._surfaces,
                this._surfaces,
                bounds.center
            );
            RoomSnapshotPreview atmosphere =
                this._surfaces.gameObject.AddComponent<RoomSnapshotPreview>();
            bounds.center = this._surfaces.InverseTransformPoint(bounds.center);
            atmosphere.Configure(bounds, this._mist, this._dust);
            atmosphere.UseLocalBounds();
        }

        private void DressSurface(WorkshopSurface surface)
        {
            Transform source = surface.Collider.transform;
            GameObject panel = new(surface.Collider.name);
            panel.transform.SetPositionAndRotation(
                source.position,
                source.rotation
            );
            panel.transform.localScale = source.lossyScale;
            panel.transform.SetParent(this._surfaces, true);
            panel.AddComponent<MeshFilter>().sharedMesh = surface.Mesh;
            MeshRenderer renderer = panel.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface.Kind switch
            {
                WorkshopSurfaceKind.Floor => this._floor,
                WorkshopSurfaceKind.Ceiling => this._ceiling,
                WorkshopSurfaceKind.Furniture => this._wood,
                _ => this._wall,
            };
            if (
                surface.Kind
                is WorkshopSurfaceKind.Furniture
                    or WorkshopSurfaceKind.Ceiling
            )
            {
                return;
            }

            bool floor = surface.Kind == WorkshopSurfaceKind.Floor;
            MeshRenderer relief = MasonryRelief.Attach(
                renderer,
                surface.Mesh,
                this._stone,
                this._mortar,
                floor ? Vector3.up : surface.Inward,
                (
                    GameConfiguration.Float(
                        floor
                            ? Room_Appearance_AddMasonry_Blocks
                            : Room_Appearance_AddMasonry_Blocks2
                    ),
                    GameConfiguration.Float(
                        floor
                            ? Room_Appearance_AddMasonry_Blocks3
                            : Room_Appearance_AddMasonry_Blocks4
                    )
                ),
                floor
            );
            if (relief)
            {
                this._meshes.Add(relief.GetComponent<MeshFilter>().sharedMesh);
            }
        }
    }
}
