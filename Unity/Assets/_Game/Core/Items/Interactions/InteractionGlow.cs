using System.Collections.Generic;
using RoomGeneration.Materials;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoomGeneration.Items.Interactions
{
    public static class InteractionGlow
    {
        private static readonly Dictionary<
            InteractionPoint,
            List<(MeshRenderer Renderer, Material[] Original)>
        > _points = new();
        private static bool _visible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SetVisible(false);
            _points.Clear();
        }

        public static void SetVisible(bool visible)
        {
            _visible = visible;
            foreach (var (point, meshes) in _points)
            {
                if (visible)
                {
                    Show(point, meshes);
                }
                else
                {
                    Hide(meshes);
                }
            }
        }

        internal static void Register(InteractionPoint point)
        {
            if (!_points.TryGetValue(point, out var meshes))
            {
                meshes = new();
                _points.Add(point, meshes);
            }

            if (_visible)
            {
                Show(point, meshes);
            }
        }

        internal static void Forget(InteractionPoint point)
        {
            if (_points.Remove(point, out var meshes))
            {
                Hide(meshes);
            }
        }

        private static void Show(InteractionPoint point, List<(MeshRenderer Renderer, Material[] Original)> meshes)
        {
            if (!point.IsAvailable || meshes.Count > 0)
            {
                return;
            }

            Material material = InteractionMaterials.Glow;
            Transform target = point.Target ? point.Target : point.transform;
            foreach (MeshRenderer source in target.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (
                    !source.TryGetComponent(out MeshFilter filter)
                    || !filter.sharedMesh
                    || source.sharedMaterial == material
                )
                {
                    continue;
                }

                Mesh mesh = filter.sharedMesh;
                if (mesh.subMeshCount == 1)
                {
                    Material[] materials = source.sharedMaterials;
                    var highlighted = new Material[materials.Length + 1];
                    materials.CopyTo(highlighted, 0);
                    highlighted[^1] = material;
                    source.sharedMaterials = highlighted;
                    meshes.Add((source, materials));
                    continue;
                }

                // An extra material on a MeshRenderer only redraws its last submesh.
                var child = new GameObject("Interaction Glow") { layer = source.gameObject.layer };
                child.transform.SetParent(source.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var overlay = child.AddComponent<MeshRenderer>();
                overlay.shadowCastingMode = ShadowCastingMode.Off;
                overlay.receiveShadows = false;
                overlay.lightProbeUsage = LightProbeUsage.Off;
                overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
                var slots = new Material[mesh.subMeshCount];
                System.Array.Fill(slots, material);
                overlay.sharedMaterials = slots;
                overlay.enabled = source.enabled && !source.forceRenderingOff;
                meshes.Add((overlay, null));
            }
        }

        private static void Hide(List<(MeshRenderer Renderer, Material[] Original)> meshes)
        {
            foreach (var (renderer, original) in meshes)
            {
                if (!renderer)
                {
                    continue;
                }

                if (original != null)
                {
                    renderer.sharedMaterials = original;
                }
                else
                {
                    renderer.enabled = false;
                    Object.Destroy(renderer.gameObject);
                }
            }
            meshes.Clear();
        }
    }
}
