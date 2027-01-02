namespace Project.Spatial.Infrastructure
{
    using UnityEngine;

    /// <summary>A vertical strip of the localized room boundary.</summary>
    public readonly struct WorkshopWall
    {
        /// <summary>Creates a wall span in world metres.</summary>
        public WorkshopWall(Vector3 center, Vector3 inward, float width)
        {
            this.Center = center;
            this.Inward = inward;
            this.Width = width;
        }

        /// <summary>Gets the measured center of the wall.</summary>
        public Vector3 Center { get; }

        /// <summary>Gets the horizontal direction into the room.</summary>
        public Vector3 Inward { get; }

        /// <summary>Gets the wall's width in metres.</summary>
        public float Width { get; }
    }
}
