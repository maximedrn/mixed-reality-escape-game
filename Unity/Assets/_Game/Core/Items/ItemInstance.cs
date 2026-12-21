using UnityEngine;

namespace RoomGeneration.Items
{
    [DisallowMultipleComponent]
    public sealed class ItemInstance : MonoBehaviour
    {
        public ItemDefinition Definition { get; internal set; }
        public ItemCapabilities Capabilities => Definition?.Capabilities ?? ItemCapabilities.None;
    }
}
