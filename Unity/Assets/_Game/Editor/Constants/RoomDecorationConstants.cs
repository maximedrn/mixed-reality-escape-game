namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Assets and placement conventions from the room catalog.
    /// </summary>
    internal static class RoomDecorationConstants
    {
        /// <summary>Asset path for the imported models.</summary>
        internal const string Models = "Assets/_Game/Art/Models/Decoration/";

        /// <summary>Imported file extension.</summary>
        internal const string Glb = ".glb";

        /// <summary>Group owned by the decoration installer.</summary>
        internal const string Group = "Room decorations";

        /// <summary>
        /// Rebuild the decorations for the currently opened room.
        /// </summary>
        internal const string DecorMenu =
            "Tohannic/Rooms/Place scanned room decor";

        /// <summary>Asset of the point marker.</summary>
        internal const string Marker =
            "Assets/_Game/Art/Materials/Grimoire/EnchantedVerdigris.mat";

        /// <summary>Fixed table label from the combined scan.</summary>
        internal const string Table = "table ";

        /// <summary>Root node names in the imported models.</summary>
        internal const string Cork = "Cork";

        /// <summary>Asset name of the book.</summary>
        internal const string Book = "Book_5";

        /// <summary>Asset name of the usable potion.</summary>
        internal const string Potion = "Potion_4";

        /// <summary>Asset name of the candle.</summary>
        internal const string Candle = "Candle_1";

        /// <summary>Asset name of the small bottles.</summary>
        internal const string Bottles = "SmallBottles_1";

        /// <summary>Asset name of the lantern.</summary>
        internal const string Lantern = "Lantern_Wall";

        /// <summary>Marker for a scanned barrel volume.</summary>
        internal const string Barrel = "Barrel";

        /// <summary>Marker for a scanned stool volume.</summary>
        internal const string Stool = "Stool";

        /// <summary>
        /// Horizontal fraction of a table width for each slot.
        /// </summary>
        internal const float Slot = .27f;

        /// <summary>
        /// Small decal scale relative to the interaction radius.
        /// </summary>
        internal const float MarkerScale = .44f;

        /// <summary>Metered warm color of a small flame.</summary>
        internal static readonly Color Amber = new Color(1f, .68f, .37f);
    }
}
