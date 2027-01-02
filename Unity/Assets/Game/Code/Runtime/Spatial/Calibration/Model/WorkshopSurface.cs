namespace Project.Spatial.Infrastructure
{
    using UnityEngine;

    /// <summary>A renderer source sharing a measured physics surface.</summary>
    internal readonly struct WorkshopSurface
    {
        internal WorkshopSurface(
            Collider collider,
            Mesh mesh,
            WorkshopSurfaceKind kind,
            Vector3 inward
        )
        {
            this.Collider = collider;
            this.Mesh = mesh;
            this.Kind = kind;
            this.Inward = inward;
        }

        internal Collider Collider { get; }
        internal Mesh Mesh { get; }
        internal WorkshopSurfaceKind Kind { get; }
        internal Vector3 Inward { get; }
    }
}
