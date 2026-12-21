using System;
using System.Collections.Generic;
using RoomGeneration.Objects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RoomGeneration.Architecture.Furniture
{
    internal static class FurnitureGenerator
    {
        public static void Generate(
            RoomGeometry room,
            Transform parent,
            Material fallbackMaterial,
            ObjectCatalog catalog
        )
        {
            if (room.Furniture.Count == 0)
            {
                return;
            }

            var group = new GameObject("Furniture");
            group.transform.SetParent(parent, false);
            var random = new System.Random();

            foreach (FurnitureVolume volume in room.Furniture)
            {
                var item = new GameObject(volume.Name);
                item.transform.SetParent(group.transform, false);
                item.transform.SetLocalPositionAndRotation(volume.Frame.position, volume.Frame.rotation);
                item.AddComponent<BoxCollider>().size = volume.Size;

                if (!PlaceModel(volume, item.transform, catalog, random))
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
            ObjectCatalog catalog,
            System.Random random
        )
        {
            var variants = new List<string>();
            string type = volume.Type.ToString();
            foreach (ObjectDefinition definition in catalog.Definitions)
            {
                if (string.Equals(definition.FurnitureType, type, StringComparison.OrdinalIgnoreCase))
                {
                    variants.AddRange(definition.Models);
                }
            }

            if (variants.Count == 0)
            {
                return false;
            }

            int first = random.Next(variants.Count);
            for (int i = 0; i < variants.Count; i++)
            {
                string variant = variants[(first + i) % variants.Count];
                (GameObject model, Bounds bounds) = catalog.FindModel(variant);
                if (!model)
                {
                    continue;
                }

                Vector3 size = bounds.size;

                // Scale in the scan axes while preserving the model's authored rotation.
                var visual = new GameObject("Visual");
                visual.transform.SetParent(parent, false);
                Vector3 scale = new(volume.Size.x / size.x, volume.Size.y / size.y, volume.Size.z / size.z);
                visual.transform.localScale = scale;
                visual.transform.localPosition = -Vector3.Scale(bounds.center, scale);

                Object.Instantiate(model, visual.transform, false).transform.localPosition = Vector3.zero;
                return true;
            }

            return false;
        }
    }
}
