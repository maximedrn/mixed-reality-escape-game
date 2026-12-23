using System;
using System.Collections.Generic;
using RoomGeneration.Architecture.Furniture;
using RoomGeneration.Architecture.Structure;
using RoomGeneration.Materials;
using RoomGeneration.Objects;
using UnityEngine;

namespace RoomGeneration.Architecture
{
    internal sealed class ArchitectureGenerator : MonoBehaviour
    {
        private readonly HashSet<Mesh> _meshes = new();
        private EnvironmentMaterials _materials;

        public void Generate(RoomGeometry room, ObjectCatalog catalog)
        {
            if (room.Floors.Count == 0 || room.Walls.Count == 0 || room.Ceilings.Count == 0)
            {
                throw new InvalidOperationException("Room requires floor, walls and ceiling.");
            }

            _materials = new EnvironmentMaterials();
            var upperPanels = new Dictionary<PlaneGeometry, List<List<Vector3>>>();
            foreach (WallGeometry wall in room.Walls)
            {
                upperPanels.Add(wall.Surface, new List<List<Vector3>>());
            }

            foreach (PlaneGeometry ceiling in room.Ceilings)
            {
                (Mesh shell, Mesh ribs, Mesh tympans) = ScannedCeilingVault.Create(ceiling, room.Walls, upperPanels);
                Spawn(ceiling.Name, ceiling.Frame, shell, _materials.Vault, true);
                Spawn("Vault ribs", ceiling.Frame, ribs, _materials.Ribs);
                Spawn("Tympans", ceiling.Frame, tympans, _materials.Mortar, true);
            }

            for (int i = 0; i < room.Walls.Count; i++)
            {
                WallGeometry wall = room.Walls[i];
                PlaneGeometry surface = wall.Surface;
                List<List<Vector3>> panels = PlaneMesh.Panels(surface, wall.Doors);
                Mesh backing = BuildPanels(panels, surface.Name);
                Spawn(surface.Name, surface.Frame, backing, _materials.Mortar, true);

                Rect bounds = surface.Rect;
                foreach (List<Vector3> panel in upperPanels[surface])
                {
                    panels.Add(panel);
                    bounds.yMax = Mathf.Max(bounds.yMax, Polygon.Bounds(panel).yMax);
                }
                Mesh stones = Masonry.Create(bounds, panels, Database.Walls.Seed + i);
                Spawn("Wall stones", surface.Frame, stones, _materials.Stone);
                foreach (PlaneGeometry door in wall.Doors)
                {
                    AddDoor(surface, door);
                }
            }

            foreach (PlaneGeometry floor in room.Floors)
            {
                List<List<Vector3>> panels = PlaneMesh.Panels(floor);
                Mesh backing = BuildPanels(panels, floor.Name);
                Spawn("Floor collision", floor.Frame, backing, null, true);
                Vector3 recess = floor.Frame.rotation * (Vector3.back * Database.Floor.Relief);
                Pose bed = new Pose(floor.Frame.position + recess, floor.Frame.rotation);
                Spawn("Floor joints", bed, backing, _materials.Mortar);
                Spawn("Floor tiles", floor.Frame, Floor.Create(panels, floor.Rect), _materials.Floor);
            }

            FurnitureGenerator.Generate(room, transform, _materials.Door, catalog);
        }

        private void AddDoor(PlaneGeometry wall, PlaneGeometry door)
        {
            const float trim = 0.12f;
            const float depth = 0.12f;
            const float overlap = 0.005f;
            Spawn(door.Name, door.Frame, BuildPanels(PlaneMesh.Panels(door), door.Name), _materials.Door, true);

            var outline = new List<Vector3>();
            foreach (Vector2 point in door.Boundary)
            {
                outline.Add(wall.ToLocal(door.ToRoom(point)));
            }

            Rect rect = Polygon.Bounds(outline);
            // Cover the cut stone faces so they do not share a plane with the trim.
            float lintelBottom = rect.yMax - overlap;
            AddTrim(rect.xMin - trim, rect.yMin, rect.xMin + overlap, lintelBottom);
            AddTrim(rect.xMax - overlap, rect.yMin, rect.xMax + trim, lintelBottom);
            AddTrim(rect.xMin - trim, lintelBottom, rect.xMax + trim, rect.yMax + trim);

            void AddTrim(float xMin, float yMin, float xMax, float yMax)
            {
                xMin = Mathf.Max(xMin, wall.Rect.xMin);
                yMin = Mathf.Max(yMin, wall.Rect.yMin);
                xMax = Mathf.Min(xMax, wall.Rect.xMax);
                yMax = Mathf.Min(yMax, wall.Rect.yMax);
                if (xMax <= xMin || yMax <= yMin)
                {
                    return;
                }

                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                BoxCollider collider = piece.GetComponent<BoxCollider>();
                collider.enabled = false;
                Destroy(collider);
                piece.name = "Door frame";
                piece.transform.SetParent(transform, false);
                piece.transform.SetLocalPositionAndRotation(
                    wall.ToRoom(new Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, depth / 2f)),
                    wall.Frame.rotation
                );
                piece.transform.localScale = new Vector3(xMax - xMin, yMax - yMin, depth);
                piece.GetComponent<MeshRenderer>().sharedMaterial = _materials.Ribs;
            }
        }

        private static Mesh BuildPanels(List<List<Vector3>> panels, string name)
        {
            var mesh = new PlaneMesh();
            foreach (List<Vector3> panel in panels)
            {
                mesh.AddFace(panel);
            }

            return mesh.Build(name);
        }

        private void Spawn(string name, Pose frame, Mesh mesh, Material material, bool collision = false)
        {
            _meshes.Add(mesh);
            var surface = new GameObject(name);
            surface.transform.SetParent(transform, false);
            surface.transform.SetLocalPositionAndRotation(frame.position, frame.rotation);
            if (material)
            {
                surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                surface.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            if (collision && mesh.vertexCount > 0)
            {
                surface.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes)
            {
                if (mesh)
                {
                    Destroy(mesh);
                }
            }

            _materials?.Release();
        }
    }
}
