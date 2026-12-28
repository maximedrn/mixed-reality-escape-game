namespace Project.Persistence.Constants
{
    using Project.Core.Configuration;

    /// <summary>
    /// Maps the bundled catalog's stable row identifiers to language entries.
    /// </summary>
    internal static class CatalogLabelConstants
    {
        /// <summary>Catalog version installed by the bundled seed.</summary>
        internal const string CatalogVersion = "documentation-001";

        /// <summary>Updates the bundled content version label.</summary>
        internal const string UpdateVersion =
            "UPDATE content_versions SET label = ? WHERE id = ?;";

        /// <summary>Updates localized labels in difficulties.</summary>
        internal const string UpdateDifficulties =
            "UPDATE difficulties SET label = ? WHERE content_version_id = "
            + "? AND id = ?;";

        /// <summary>Updates localized labels in items.</summary>
        internal const string UpdateItems =
            "UPDATE items SET label = ? WHERE content_version_id = ? AND "
            + "id = ?;";

        /// <summary>Updates localized labels in puzzles.</summary>
        internal const string UpdatePuzzles =
            "UPDATE puzzles SET title = ? WHERE content_version_id = ? AND "
            + "id = ?;";

        /// <summary>Updates localized labels in monsters.</summary>
        internal const string UpdateMonsters =
            "UPDATE monsters SET label = ? WHERE content_version_id = ? "
            + "AND id = ?;";

        /// <summary>
        /// Bundled difficulties identifiers and their corresponding text
        /// entries.
        /// </summary>
        internal static readonly (TextId Text, string Id)[] Difficulties =
        {
            (TextId.Catalog_Difficulties_Peaceful, "Peaceful"),
            (TextId.Catalog_Difficulties_Easy, "Easy"),
            (TextId.Catalog_Difficulties_Normal, "Normal"),
            (TextId.Catalog_Difficulties_Hard, "Hard"),
            (TextId.Catalog_Difficulties_Hardcore, "Hardcore"),
        };

        /// <summary>
        /// Bundled items identifiers and their corresponding text entries.
        /// </summary>
        internal static readonly (TextId Text, string Id)[] Items =
        {
            (TextId.Catalog_Items_PortableTorch, "portable-torch"),
            (TextId.Catalog_Items_Candle, "candle"),
            (TextId.Catalog_Items_Stone, "stone"),
            (TextId.Catalog_Items_Bottle, "bottle"),
            (TextId.Catalog_Items_EmptyVial, "empty-vial"),
            (TextId.Catalog_Items_SmallVial, "small-vial"),
            (TextId.Catalog_Items_SmallBottles, "small-bottles"),
            (TextId.Catalog_Items_VialStopper, "vial-stopper"),
            (TextId.Catalog_Items_ColoredPotion, "colored-potion"),
            (TextId.Catalog_Items_Potion4, "potion-4"),
            (TextId.Catalog_Items_Cauldron, "cauldron"),
            (TextId.Catalog_Items_DistillationDevice, "distillation-device"),
            (TextId.Catalog_Items_Scale, "scale"),
            (TextId.Catalog_Items_MortarAndPestle, "mortar-and-pestle"),
            (TextId.Catalog_Items_IngredientJar, "ingredient-jar"),
            (TextId.Catalog_Items_Chalice, "chalice"),
            (TextId.Catalog_Items_Mug, "mug"),
            (TextId.Catalog_Items_Crystal, "crystal"),
            (TextId.Catalog_Items_MushroomCluster, "mushroom-cluster"),
            (TextId.Catalog_Items_IngredientPouch, "ingredient-pouch"),
            (TextId.Catalog_Items_BookGroup, "book-group"),
            (TextId.Catalog_Items_Book, "book"),
            (TextId.Catalog_Items_BookStack, "book-stack"),
            (TextId.Catalog_Items_Spellbook, "spellbook"),
            (TextId.Catalog_Items_Scroll, "scroll"),
            (TextId.Catalog_Items_OpenManuscript, "open-manuscript"),
            (TextId.Catalog_Items_UnrolledScroll, "unrolled-scroll"),
            (TextId.Catalog_Items_PegRack, "peg-rack"),
            (TextId.Catalog_Items_LargePouch, "large-pouch"),
            (TextId.Catalog_Items_Chain, "chain"),
            (TextId.Catalog_Items_Hatch, "hatch"),
            (TextId.Catalog_Items_CluePlate, "clue-plate"),
            (TextId.Catalog_Items_GraduatedDisc, "graduated-disc"),
            (TextId.Catalog_Items_ClueFragment, "clue-fragment"),
            (TextId.Catalog_Items_Keypad, "keypad"),
        };

        /// <summary>
        /// Bundled puzzles identifiers and their corresponding text entries.
        /// </summary>
        internal static readonly (TextId Text, string Id)[] Puzzles =
        {
            (TextId.Catalog_Puzzles_ChainPull, "chain-pull"),
            (TextId.Catalog_Puzzles_PlateObservation, "plate-observation"),
            (TextId.Catalog_Puzzles_DiscAlignment, "disc-alignment"),
            (TextId.Catalog_Puzzles_FragmentAssembly, "fragment-assembly"),
            (TextId.Catalog_Puzzles_KeypadUnlock, "keypad-unlock"),
            (TextId.Catalog_Puzzles_IngredientMixing, "ingredient-mixing"),
        };

        /// <summary>
        /// Bundled monsters identifiers and their corresponding text entries.
        /// </summary>
        internal static readonly (TextId Text, string Id)[] Monsters =
        {
            (TextId.Catalog_Monsters_Monster, "monster"),
        };
    }
}
