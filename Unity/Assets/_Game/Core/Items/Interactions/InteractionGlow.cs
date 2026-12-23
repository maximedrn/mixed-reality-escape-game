using System.Collections.Generic;
using RoomGeneration.Materials;
using UnityEngine;

namespace RoomGeneration.Items.Interactions
{
    public static class InteractionGlow
    {
        private static readonly Dictionary<ItemInstance, List<MeshRenderer>> _items = new();
        private static readonly List<MeshRenderer> _renderers = new();
        private static readonly List<InteractionPoint> _points = new();
        private static bool _pointsVisible;

        internal static Dictionary<MeshRenderer, (Material Material, int SubMeshes, bool Local)> Renderers { get; } =
            new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _items.Clear();
            _renderers.Clear();
            _points.Clear();
            Renderers.Clear();
            _pointsVisible = false;
        }

        public static void SetPointsVisible(bool visible)
        {
            if (_pointsVisible != visible)
            {
                _pointsVisible = visible;
                RefreshAll();
            }
        }

        internal static void Register(ItemInstance item)
        {
            _items.Add(item, new List<MeshRenderer>());
            Refresh(item);
        }

        internal static void Forget(ItemInstance item)
        {
            if (_items.Remove(item, out var glows))
            {
                Clear(glows);
            }
        }

        internal static void RefreshAll()
        {
            foreach (ItemInstance item in _items.Keys)
            {
                Refresh(item);
            }
        }

        internal static void Refresh(ItemInstance item)
        {
            if (!item || !_items.TryGetValue(item, out var glows))
            {
                return;
            }

            Clear(glows);
            Material global =
                item.isActiveAndEnabled && !item.IsBroken ? InteractionMaterials.GlowFor(item.Capabilities) : null;
            if (!global)
            {
                return;
            }

            item.GetComponentsInChildren(true, _renderers);
            item.GetComponentsInChildren(true, _points);
            foreach (MeshRenderer source in _renderers)
            {
                if (
                    source.GetComponentInParent<ItemInstance>(true) != item
                    || !source.TryGetComponent(out MeshFilter filter)
                    || !filter.sharedMesh
                    || filter.sharedMesh.subMeshCount == 0
                )
                {
                    continue;
                }

                var (material, local) = GetMaterial(item, source.transform, global);
                if (material)
                {
                    glows.Add(source);
                    Renderers[source] = (material, filter.sharedMesh.subMeshCount, local);
                }
            }

            _renderers.Clear();
            _points.Clear();
        }

        private static (Material Material, bool Local) GetMaterial(
            ItemInstance item,
            Transform renderer,
            Material global
        )
        {
            bool unavailable = false;
            foreach (InteractionPoint point in _points)
            {
                Transform target = point.Target ? point.Target : point.transform;
                if (point.ContainingItem != item || !renderer.IsChildOf(target) || !point.IsConfigured)
                {
                    continue;
                }

                ItemInstance owner = point.Item;
                if (point.IsAvailable && (point.AllowWhileHeld || !owner || !owner.IsHeld))
                {
                    return _pointsVisible
                        ? (InteractionMaterials.GlowFor(ItemCapabilities.Manipulable), true)
                        : (global, false);
                }

                unavailable = true;
            }

            return (unavailable ? null : global, false);
        }

        private static void Clear(List<MeshRenderer> glows)
        {
            foreach (MeshRenderer renderer in glows)
            {
                Renderers.Remove(renderer);
            }

            glows.Clear();
        }
    }
}
