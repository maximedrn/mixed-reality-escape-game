using UnityEngine;

namespace RoomGeneration.Architecture.Furniture
{
    internal static class FurnitureGenerator
    {
        private static readonly string[] _tableModels = { "Table_Large", "Workbench" };
        private static readonly string[] _storageModels = { "Bookcase_2", "Cabinet", "Nightstand_Shelf" };

        public static void Generate(RoomGeometry room, Transform parent, Material fallbackMaterial)
        {
            if (room.Furniture.Count == 0)
            {
                return;
            }

            var group = new GameObject("Furniture");
            group.transform.SetParent(parent, false);
            var library = Resources.Load<GameObject>("Furniture");
            var random = new System.Random();

            foreach (FurnitureVolume volume in room.Furniture)
            {
                var item = new GameObject(volume.Name);
                item.transform.SetParent(group.transform, false);
                item.transform.SetLocalPositionAndRotation(volume.Frame.position, volume.Frame.rotation);
                item.AddComponent<BoxCollider>().size = volume.Size;

                if (!library || !PlaceModel(volume, item.transform, library.transform, random))
                {
                    GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "Volume";
                    box.transform.SetParent(item.transform, false);
                    box.transform.localScale = volume.Size;
                    BoxCollider duplicate = box.GetComponent<BoxCollider>();
                    duplicate.enabled = false;
                    Object.Destroy(duplicate);
                    box.GetComponent<MeshRenderer>().sharedMaterial = fallbackMaterial;
                }
            }
        }

        private static bool PlaceModel(
            FurnitureVolume volume,
            Transform parent,
            Transform library,
            System.Random random
        )
        {
            string[] names = volume.Type switch
            {
                FurnitureType.Table => _tableModels,
                FurnitureType.Storage => _storageModels,
                _ => null,
            };
            if (names == null)
            {
                return false;
            }

            int first = random.Next(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                Transform source = library.Find(names[(first + i) % names.Length]);
                if (!source)
                {
                    continue;
                }

                Bounds bounds = ModelBounds.Measure(source);
                Vector3 size = bounds.size;
                if (Mathf.Min(size.x, size.y, size.z) <= 0.0001f)
                {
                    continue;
                }

                // Scale in the scan axes while preserving the model's authored rotation.
                var visual = new GameObject("Visual");
                visual.transform.SetParent(parent, false);
                Vector3 scale = new(volume.Size.x / size.x, volume.Size.y / size.y, volume.Size.z / size.z);
                visual.transform.localScale = scale;
                visual.transform.localPosition = -Vector3.Scale(bounds.center, scale);

                GameObject model = Object.Instantiate(source.gameObject, visual.transform, false);
                model.transform.localPosition = Vector3.zero;
                return true;
            }

            return false;
        }
    }
}
