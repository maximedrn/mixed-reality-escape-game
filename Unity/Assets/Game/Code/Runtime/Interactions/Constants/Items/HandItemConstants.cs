namespace Project.Interactions.Constants
{
    /// <summary>Capacity of the allocation-free item overlap query.</summary>
    internal static class HandItemConstants
    {
        /// <summary>Extra index extension needed to indicate a shelf.</summary>
        internal const float PlacementPointLead = .017f;

        /// <summary>Pointing tolerance around a narrow shelf opening.</summary>
        internal const float PlacementRayPadding = .035f;

        /// <summary>Time to retain the selected opening as fingers close.</summary>
        internal const float PlacementAimMemory = .27f;

        /// <summary>Fragment count for a shattered flask.</summary>
        internal const int VialFragments = 14;

        /// <summary>Maximum colliders tested by a hand at once.</summary>
        internal const int OverlapCapacity = 32;

        /// <summary>All five virtual fingertip pads.</summary>
        internal const int FingertipCount = 5;

        /// <summary>
        /// Shared silhouette material included in the player.
        /// </summary>
        internal const string GrabOutlineResource = "GrabOutline";

        /// <summary>Tint property on the shared silhouette shader.</summary>
        internal const string GrabOutlineColor = "_OutlineColor";

        /// <summary>Amber silhouette of the next alchemy item.</summary>
        internal static readonly (float R, float G, float B) PuzzleGuideColor =
            (1f, .78f, .12f);
    }
}
