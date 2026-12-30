namespace Project.Editor.Constants
{
    using System.Collections.Generic;

    /// <summary>Subfolders used by existing art generators.</summary>
    internal static class ArtAssetGroups
    {
        /// <summary>Categories for RoomSurface assets.</summary>
        internal static readonly IReadOnlyDictionary<
            string,
            string
        > RoomSurfaceGroups = new Dictionary<string, string>
        {
            ["AlchemyMark"] = "Alchemy/",
            ["AlchemyShard"] = "Alchemy/",
            ["AlchemySmoke"] = "Alchemy/",
            ["ApothecaryGlass"] = "Alchemy/",
            ["ApothecaryLiquid"] = "Alchemy/",
            ["ApothecaryStream"] = "Fluids/",
            ["CarvedFixtureWood"] = "Timber/",
            ["CarvedWood"] = "Timber/",
            ["WeatheredGothicTimber"] = "Timber/",
            ["FlagstoneFloor"] = "Stone/",
            ["MasonryStoneFaces"] = "Stone/",
            ["RecessedMortar"] = "Stone/",
            ["StoneCeiling"] = "Stone/",
            ["StoneWalls"] = "Stone/",
            ["CharredWick"] = "Accents/",
            ["HandReach"] = "Accents/",
            ["HammeredFixtureBrass"] = "Accents/",
            ["WeatheredIvoryWax"] = "Accents/",
            ["WornCandleWax"] = "Accents/",
        };

        /// <summary>Categories for GrimoireMesh assets.</summary>
        internal static readonly IReadOnlyDictionary<
            string,
            string
        > GrimoireMeshGroups = new Dictionary<string, string>
        {
            ["BindingGildedPageEdges"] = "Binding/",
            ["BindingIvoryVellum"] = "Binding/",
            ["BindingOxLeather"] = "Binding/",
            ["BindingTarnishedBrass"] = "Binding/",
            ["CurvedParchmentLeaf"] = "Binding/",
            ["ChamferedRelief"] = "Controls/",
            ["LecternDarkCarvedOak"] = "Lectern/",
            ["LecternTarnishedBrass"] = "Lectern/",
        };

        /// <summary>Categories for GrimoireMaterial assets.</summary>
        internal static readonly IReadOnlyDictionary<
            string,
            string
        > GrimoireMaterialGroups = new Dictionary<string, string>
        {
            ["DoubleSidedTurningVellum"] = "Binding/",
            ["GildedPageEdges"] = "Binding/",
            ["IvoryVellum"] = "Binding/",
            ["OxLeather"] = "Binding/",
            ["AntiqueForgedIron"] = "Hardware/",
            ["EngravedBronzeKeys"] = "Hardware/",
            ["OxbloodEnamelKeys"] = "Hardware/",
            ["TarnishedBrass"] = "Hardware/",
            ["DarkCarvedOak"] = "Wood/",
            ["FittedCabinetOak"] = "Wood/",
            ["EnchantedVerdigris"] = "Effects/",
            ["MagicDust"] = "Effects/",
            ["PausePerimeter"] = "Effects/",
        };

        /// <summary>Categories for GrimoireTexture assets.</summary>
        internal static readonly IReadOnlyDictionary<
            string,
            string
        > GrimoireTextureGroups = new Dictionary<string, string>
        {
            ["AgedVellumFibers"] = "Paper/",
            ["FibrousVellum"] = "Paper/",
            ["AlchemyEngravings"] = "Illustrations/",
            ["CarvedOakDissolveGrain"] = "Binding/",
            ["LeatherPoresDissolve"] = "Binding/",
            ["MetalDissolveGrain"] = "Binding/",
        };
    }
}
