using System;
using System.Collections.Generic;
using RoomGeneration.Items.Interactions;
using UnityEngine;

namespace RoomGeneration.Items
{
    [DisallowMultipleComponent]
    public sealed class ItemInstance : MonoBehaviour
    {
        private readonly List<InteractionPoint> _points = new();

        public ItemDefinition Definition { get; internal set; }
        public ItemCapabilities Capabilities
        {
            get
            {
                ItemCapabilities capabilities = Definition?.Capabilities ?? ItemCapabilities.None;
                GetComponentsInChildren(_points);
                foreach (InteractionPoint point in _points)
                {
                    if (point.ContainingItem == this && point.IsAvailable)
                    {
                        capabilities |=
                            point.Primitive == InteractionPrimitive.Press
                                ? ItemCapabilities.Activatable
                                : ItemCapabilities.Manipulable;
                    }
                }

                return capabilities;
            }
        }

        public bool IsBroken { get; private set; }
        public ItemGrabber Holder { get; private set; }
        public bool IsHeld => Holder != null;

        public event Action<ItemInstance> OnGrab;
        public event Action<ItemInstance> OnRelease;
        public event Action<ItemInstance> OnBreak;
        public event Action<InteractionPoint> OnManipulationStarted;
        public event Action<InteractionPoint> OnManipulated;
        public event Action<InteractionPoint> OnManipulationEnded;
        public event Action<InteractionPoint> OnActivate;

        internal void NotifyManipulationStarted(InteractionPoint point) => OnManipulationStarted?.Invoke(point);

        internal void NotifyManipulated(InteractionPoint point) => OnManipulated?.Invoke(point);

        internal void NotifyManipulationEnded(InteractionPoint point) => OnManipulationEnded?.Invoke(point);

        internal void NotifyActivation(InteractionPoint point) => OnActivate?.Invoke(point);

        internal void SetHolder(ItemGrabber holder)
        {
            Holder = holder;
            InteractionGlow.RefreshAll();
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
            InteractionGlow.Refresh(this);
            EndInteractions();
            if (Holder)
            {
                Holder.Release();
            }

            OnBreak?.Invoke(this);
        }

        private void OnEnable() => InteractionGlow.Register(this);

        private void Start() => InteractionGlow.Refresh(this);

        private void OnDisable()
        {
            InteractionGlow.Forget(this);
            EndInteractions();
            if (Holder)
            {
                Holder.Release();
            }
        }

        private void EndInteractions()
        {
            foreach (InteractionPoint point in GetComponentsInChildren<InteractionPoint>(true))
            {
                if (point.Item == this && point.Manipulator)
                {
                    point.Manipulator.End(allowReattachment: false);
                }
            }
        }
    }
}
