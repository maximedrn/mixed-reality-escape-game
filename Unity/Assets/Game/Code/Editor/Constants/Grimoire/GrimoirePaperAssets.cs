namespace Project.Editor.Constants
{
    /// <summary>Art and import limits for the revised manuscript.</summary>
    internal static class GrimoirePaperAssets
    {
        /// <summary>Original alpha-tested vellum material.</summary>
        internal const string PaperMaterial =
            MaterialFolder + "Binding/IvoryVellum.mat";

        /// <summary>Two-sided material on the moving page.</summary>
        internal const string MovingMaterial =
            MaterialFolder + "Binding/DoubleSidedTurningVellum.mat";

        /// <summary>
        /// Resolved renderable parchment with dissolve alpha.
        /// </summary>
        internal const string PaperTexture =
            TextureFolder + "Paper/FibrousVellum.asset";

        /// <summary>Source photograph-style fibrous parchment.</summary>
        internal const string Source =
            TextureFolder + "Paper/FibrousVellum.png";

        /// <summary>
        /// Approved transparent illustrations for the alchemy table.
        /// </summary>
        internal const string Drawings =
            TextureFolder + "Illustrations/AlchemyEngravings.png";

        /// <summary>Text face from the Caveat project.</summary>
        internal const string Handwriting = "Caveat";

        /// <summary>Folder with the source face and license.</summary>
        internal const string FontFamily = "Caveat";

        /// <summary>
        /// Size appropriate for both page formats on the Quest.
        /// </summary>
        internal const int TextureSize = 512;

        /// <summary>
        /// Scale of the uneven alpha used while the book vanishes.
        /// </summary>
        internal const float DissolveGrain = .072f;

        /// <summary>
        /// Makes the dissolve map span the usable cutoff range.
        /// </summary>
        internal const float DissolveContrast = 1.65f;

        /// <summary>
        /// Standard color sampler on the stationary parchment.
        /// </summary>
        internal const string BaseMap = "_BaseMap";

        /// <summary>Sampler on the rotating leaf.</summary>
        internal const string MovingPaper = "_Paper";

        /// <summary>Uniform tint for the physical paper surface.</summary>
        internal const string PaperTint = "_PaperColor";

        /// <summary>Ink weight applied by the distance-field shader.</summary>
        internal const string InkDilate = "_FaceDilate";

        /// <summary>Edge control for the distance-field shader.</summary>
        internal const string InkSharpness = "_Sharpness";

        /// <summary>
        /// Strengthens narrow pen strokes at reading distance.
        /// </summary>
        internal const float FaceDilation = .075f;

        /// <summary>Keeps the stroke edges distinct on the Quest.</summary>
        internal const float EdgeSharpness = .15f;

        private const string Root = "Assets/Game/Art/";
        private const string TextureFolder = Root + "Interface/Textures/";
        private const string MaterialFolder =
            Root + "Interface/Materials/Grimoire/";
    }
}
