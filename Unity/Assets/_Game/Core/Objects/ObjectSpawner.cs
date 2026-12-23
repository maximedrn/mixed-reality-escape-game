using System.Collections.Generic;
using System.Linq;
using RoomGeneration.Items;
using RoomGeneration.Items.Interactions;
using UnityEngine;

namespace RoomGeneration.Objects
{
    internal static class ObjectSpawner
    {
        public static void Spawn(
            GameObject model,
            Bounds bounds,
            ObjectDefinition definition,
            GameObject item,
            ItemPhysicsSettings physics
        )
        {
            Transform visual = Object.Instantiate(model, item.transform, false).transform;
            visual.localPosition = -bounds.center;
            var bodyCollider = item.AddComponent<BoxCollider>();
            bodyCollider.size = bounds.size;

            if (definition.Item != null)
            {
                var instance = item.AddComponent<ItemInstance>();
                instance.Definition = definition.Item;
                ConfigureFreeParts(visual, instance, bodyCollider, physics);
                if (definition.Item.Mass.HasValue)
                {
                    item.AddComponent<ItemPhysics>().Initialize(instance, physics);
                }
            }
        }

        private static void ConfigureFreeParts(
            Transform visual,
            ItemInstance item,
            BoxCollider bodyCollider,
            ItemPhysicsSettings physics
        )
        {
            if (item.Definition.FreeParts is not { Length: > 0 } parts)
            {
                return;
            }

            var targets = new List<Transform>(parts.Length);
            foreach (FreePartDefinition part in parts)
            {
                Transform target = visual.Find(part.Target);
                if (!target || target == visual || targets.Exists(p => target.IsChildOf(p) || p.IsChildOf(target)))
                {
                    Debug.LogWarning(
                        $"Skipping free part '{part.Target}' on '{visual.name}': expected a separate child transform."
                    );
                    continue;
                }

                Bounds bounds = ModelBounds.MeasureLocal(target);
                if (Mathf.Min(bounds.size.x, bounds.size.y, bounds.size.z) <= 0f)
                {
                    Debug.LogWarning($"Skipping free part '{part.Target}' on '{visual.name}': its bounds are empty.");
                    continue;
                }

                targets.Add(target);
                var collider = target.gameObject.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = bounds.size;
                collider.isTrigger = part.Detachment != null;
                var point = target.gameObject.AddComponent<InteractionPoint>();
                point.Initialize(InteractionPrimitive.Free, target);
                if (part.Detachment != null)
                {
                    point.EnableDetachment(item, collider, part.Detachment, physics);
                }
            }

            if (targets.Count == 0)
            {
                return;
            }

            // A hull follows a narrow neck more closely than the box enclosing the entire body.
            Renderer[] bodyRenderers = visual
                .GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.enabled && !IsFreePart(renderer))
                .Take(2)
                .ToArray();
            if (bodyRenderers.Length == 1 && bodyRenderers[0].TryGetComponent(out MeshFilter mesh) && mesh.sharedMesh)
            {
                var hull = mesh.gameObject.AddComponent<MeshCollider>();
                hull.convex = true;
                hull.sharedMesh = mesh.sharedMesh;
                bodyCollider.enabled = false;
                return;
            }

            Bounds body = ModelBounds.Measure(visual, IsFreePart);
            bodyCollider.center = body.center + visual.localPosition;
            bodyCollider.size = body.size;
            bodyCollider.enabled = body.size.sqrMagnitude > 0f;

            bool IsFreePart(Renderer renderer) => targets.Exists(renderer.transform.IsChildOf);
        }
    }
}
