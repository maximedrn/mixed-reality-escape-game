using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal static class ModelBounds
    {
        public static Bounds Measure(Transform root, System.Predicate<Renderer> exclude = null)
        {
            Matrix4x4 toVisual =
                Matrix4x4.TRS(Vector3.zero, root.localRotation, root.localScale) * root.worldToLocalMatrix;
            return Measure(root, toVisual, exclude);
        }

        public static Bounds MeasureLocal(Transform root) => Measure(root, root.worldToLocalMatrix, null);

        private static Bounds Measure(Transform root, Matrix4x4 toVisual, System.Predicate<Renderer> exclude)
        {
            Vector3 min = Vector3.positiveInfinity;
            Vector3 max = Vector3.negativeInfinity;
            var vertices = new List<Vector3>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (
                    !renderer.enabled
                    || renderer is not (MeshRenderer or SkinnedMeshRenderer)
                    || exclude?.Invoke(renderer) == true
                )
                {
                    continue;
                }

                Matrix4x4 toModel = toVisual * renderer.localToWorldMatrix;
                if (
                    renderer.TryGetComponent(out MeshFilter filter)
                    && filter.sharedMesh is Mesh mesh
                    && mesh.isReadable
                )
                {
                    // A rotated mesh can be smaller than its transformed local box.
                    mesh.GetVertices(vertices);
                    foreach (Vector3 vertex in vertices)
                    {
                        Include(toModel.MultiplyPoint3x4(vertex));
                    }

                    continue;
                }

                Bounds local = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = new(
                        (corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z
                    );
                    Include(toModel.MultiplyPoint3x4(point));
                }
            }

            return float.IsFinite(min.x) ? new Bounds((min + max) * 0.5f, max - min) : default;

            void Include(Vector3 point)
            {
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }
        }
    }
}
