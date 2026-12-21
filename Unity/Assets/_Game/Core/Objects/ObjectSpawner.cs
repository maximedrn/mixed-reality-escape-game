using RoomGeneration.Items;
using UnityEngine;

namespace RoomGeneration.Objects
{
    internal static class ObjectSpawner
    {
        public static Transform Spawn(GameObject model, ObjectDefinition definition, Transform parent, GameObject item)
        {
            Transform visual = Object.Instantiate(model, parent, false).transform;
            if (definition.Item != null)
            {
                item.AddComponent<ItemInstance>().Definition = definition.Item;
            }

            return visual;
        }
    }
}
