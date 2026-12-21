using System;
using RoomGeneration.Items.Interactions;
using UnityEngine;

namespace RoomGeneration.Items
{
    [DisallowMultipleComponent]
    public sealed class ItemInstance : MonoBehaviour
    {
        public ItemDefinition Definition { get; internal set; }
        public ItemCapabilities Capabilities => Definition?.Capabilities ?? ItemCapabilities.None;
        public bool IsBroken { get; private set; }
        public ItemGrabber Holder { get; private set; }
        public bool IsHeld => Holder != null;

        public event Action<ItemInstance> OnGrab;
        public event Action<ItemInstance> OnRelease;
        public event Action<ItemInstance> OnBreak;

        internal void SetHolder(ItemGrabber holder)
        {
            Holder = holder;
            if (Holder)
            {
                OnGrab?.Invoke(this);
            }
            else
            {
                OnRelease?.Invoke(this);
            }
        }

        internal bool CanBreak(float impactSpeed) =>
            !IsBroken && Capabilities.HasFlag(ItemCapabilities.Breakable) && impactSpeed >= Definition.BreakThreshold;

        internal void MarkBroken()
        {
            if (IsBroken)
            {
                return;
            }

            IsBroken = true;
            if (Holder)
            {
                Holder.Release();
            }

            OnBreak?.Invoke(this);
        }

        private void OnDisable()
        {
            if (Holder)
            {
                Holder.Release();
            }
        }
    }
}
