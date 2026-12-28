namespace Project.Spatial.Constants
{
    using Labels = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

    /// <summary>Manages room appearance labels data and behavior.</summary>
    internal static class RoomAppearanceLabels
    {
        /// <summary>Stores the walls.</summary>
        internal const Labels Walls = Labels.WALL_FACE | Labels.INNER_WALL_FACE;

        /// <summary>Stores the furniture.</summary>
        internal const Labels Furniture =
            Labels.TABLE
            | Labels.STORAGE
            | Labels.COUCH
            | Labels.BED
            | Labels.OTHER
            | Labels.SCREEN
            | Labels.WALL_ART
            | Labels.LAMP
            | Labels.PLANT;
    }
}
