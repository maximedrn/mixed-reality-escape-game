using RoomGeneration.Items;
using UnityEngine;

namespace RoomGeneration.Objects
{
    internal static class ObjectSpawner
    {
        public static Transform Spawn(
            GameObject model,
            ObjectDefinition definition,
            Transform parent,
            GameObject item,
            ItemPhysicsSettings physics
        )
        {
            Transform visual = Object.Instantiate(model, parent, false).transform;
            if (definition.Item != null)
            {
                var instance = item.AddComponent<ItemInstance>();
                instance.Definition = definition.Item;
                if (definition.Item.Mass.HasValue)
                {
                    item.AddComponent<ItemPhysics>().Initialize(instance, physics);
                }
            }

            return visual;
        }
    }
}
