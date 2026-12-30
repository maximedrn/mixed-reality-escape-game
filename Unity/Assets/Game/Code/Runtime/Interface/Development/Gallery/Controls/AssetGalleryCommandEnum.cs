namespace Project.Interface
{
    /// <summary>Actions displayed in front of a gallery exhibit.</summary>
    internal enum AssetGalleryCommand
    {
        /// <summary>No button is selected.</summary>
        None,

        /// <summary>Shows the previous exhibit.</summary>
        Previous,

        /// <summary>Shows the next exhibit.</summary>
        Next,

        /// <summary>Reduces the width.</summary>
        Narrower,

        /// <summary>Increases the width.</summary>
        Wider,

        /// <summary>Reduces the height.</summary>
        Shorter,

        /// <summary>Increases the height.</summary>
        Taller,

        /// <summary>Reduces the depth.</summary>
        Shallower,

        /// <summary>Increases the depth.</summary>
        Deeper,

        /// <summary>Turns the exhibit in place.</summary>
        Rotate,
    }
}
