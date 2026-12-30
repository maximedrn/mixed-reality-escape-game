namespace Project.Interface
{
    using UnityEngine;
    using static Project.Interface.Constants.WorkshopGalleryConstants;

    /// <summary>
    /// Measures gallery models without adding visual diagnostics.
    /// </summary>
    internal static class AssetGalleryBounds
    {
        /// <summary>
        /// Measures all visible geometry in the model's own frame.
        /// </summary>
        /// <param name="root">Instance used by the viewing bay.</param>
        /// <returns>Bounds of the visible model.</returns>
        internal static Bounds Measure(Transform root)
        {
            Bounds model = default;
            bool first = true;
            foreach (
                Renderer part in root.GetComponentsInChildren<Renderer>(true)
            )
            {
                if (
                    !part.enabled
                    || part is not (MeshRenderer or SkinnedMeshRenderer)
                )
                {
                    continue;
                }

                Bounds box = part.localBounds;
                foreach (Vector3 sign in Corners)
                {
                    Vector3 corner =
                        box.center + Vector3.Scale(box.extents, sign);
                    Vector3 point = root.InverseTransformPoint(
                        part.transform.TransformPoint(corner)
                    );
                    if (first)
                    {
                        model = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        model.Encapsulate(point);
                    }
                }
            }

            return model;
        }
    }
}
