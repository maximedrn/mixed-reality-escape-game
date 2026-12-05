using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RoomGeneration
{
    // One spawner owns a room and its runtime resources. Call Clear on teardown.
    public sealed class EnvironmentSpawner
    {
        private const string RootName = "GeneratedEnvironment";
        private readonly Transform parent;
        private GameObject root;
        private List<Mesh> meshes = new();
        private Dictionary<string, Material> materials = new();

        public EnvironmentSpawner(Transform parent = null) => this.parent = parent;

        public GameObject Spawn(GeneratedMeshData[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Shader shader = Resources.Load<Shader>(Database.Materials.ShaderResource);
            if (!shader) throw new InvalidOperationException($"Missing shader '{Database.Materials.ShaderResource}'.");

            var nextRoot = new GameObject(RootName);
            nextRoot.SetActive(false);
            nextRoot.transform.SetParent(parent, false);
            var nextMeshes = new List<Mesh>(data.Length);
            var nextMaterials = new Dictionary<string, Material>();
            try
            {
                foreach (GeneratedMeshData piece in data)
                {
                    string finish = piece.Finish ?? Database.Materials.StoneFinish;
                    if (!nextMaterials.TryGetValue(finish, out Material material))
                    {
                        material = new Material(shader) { name = finish };
                        nextMaterials.Add(finish, material);
                    }
                    SpawnMesh(piece, FindGroup(nextRoot.transform, piece.Group), material, nextMeshes);
                }
            }
            catch
            {
                Release(nextRoot, nextMeshes, nextMaterials);
                throw;
            }

            Clear();
            root = nextRoot;
            meshes = nextMeshes;
            materials = nextMaterials;
            root.SetActive(true);
            return root;
        }

        public void Clear()
        {
            Release(root, meshes, materials);
            root = null;
            meshes.Clear();
            materials.Clear();
        }

        private static Transform FindGroup(Transform root, string path)
        {
            foreach (string segment in path.Split('/'))
            {
                Transform group = root.Find(segment);
                if (!group)
                {
                    group = new GameObject(segment).transform;
                    group.SetParent(root, false);
                }
                root = group;
            }
            return root;
        }

        private static void SpawnMesh(GeneratedMeshData data, Transform parent, Material material, List<Mesh> meshes)
        {
            var mesh = new Mesh { name = data.Name };
            meshes.Add(mesh);
            if (data.Vertices.Length > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = data.Vertices;
            mesh.triangles = data.Triangles;
            mesh.colors = data.Colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var piece = new GameObject(data.Name);
            piece.transform.SetParent(parent, false);
            piece.transform.SetLocalPositionAndRotation(data.Position, data.Rotation);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = material;

            if (data.Collision == MeshCollision.Surface)
                piece.AddComponent<MeshCollider>().sharedMesh = mesh;
            else if (data.Collision == MeshCollision.FloorBox)
            {
                var collider = piece.AddComponent<BoxCollider>();
                collider.center = Vector3.down * (data.BoxSize.y * 0.5f);
                collider.size = data.BoxSize;
            }
        }

        private static void Release(GameObject root, List<Mesh> meshes, Dictionary<string, Material> materials)
        {
            if (root)
            {
                root.SetActive(false);
                root.transform.SetParent(null, false);
                root.name = RootName + " (retired)";
                Destroy(root);
            }
            foreach (Mesh mesh in meshes) Destroy(mesh);
            foreach (Material material in materials.Values) Destroy(material);
        }

        private static void Destroy(Object target)
        {
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}
