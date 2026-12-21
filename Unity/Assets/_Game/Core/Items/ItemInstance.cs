using System;
using UnityEngine;

namespace RoomGeneration.Items
{
    [DisallowMultipleComponent]
    public sealed class ItemInstance : MonoBehaviour
    {
        public ItemDefinition Definition { get; internal set; }
        public ItemCapabilities Capabilities => Definition?.Capabilities ?? ItemCapabilities.None;
        public bool IsBroken { get; private set; }

        public event Action<ItemInstance> OnBreak;

        internal bool CanBreak(float impactSpeed) =>
            !IsBroken && Capabilities.HasFlag(ItemCapabilities.Breakable) && impactSpeed >= Definition.BreakThreshold;

        internal void MarkBroken()
        {
            if (IsBroken)
            {
                return;
            }

            IsBroken = true;
            OnBreak?.Invoke(this);
        }
    }
}
