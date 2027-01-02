namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Dimensions of the oak and iron grimoire hardware.</summary>
    internal static class GrimoireManuscriptModelConstants
    {
        /// <summary>Shared mesh of the riveted relief buttons.</summary>
        internal const string RivetedPlaque = "RivetedPlaque";

        /// <summary>Dark metal on the rails and button frames.</summary>
        internal const string WorkedIron = "WorkedIron";

        /// <summary>Carved wood set into the plaque.</summary>
        internal const string PlaqueOak = "PlaqueOak";

        /// <summary>Number of staggered boards behind the book.</summary>
        internal const int BoardCount = 4;

        /// <summary>Centre of the first board along the reading rest.</summary>
        internal const float FirstBoard = -.247f;

        /// <summary>Vertical spacing of the boards.</summary>
        internal const float BoardStep = .153f;

        /// <summary>Rivet depth measured from the reading surface.</summary>
        internal const float PegFace = .003f;

        /// <summary>Soft reading light shared by the two leaves.</summary>
        internal const float ReadingPower = .29f;

        /// <summary>
        /// Low emission of amber hardware before interaction.
        /// </summary>
        internal const float SigilEmission = .21f;

        /// <summary>Iron reflectance under candle lighting.</summary>
        internal const float IronMetallic = .47f;

        /// <summary>Satin polish on the forged plates.</summary>
        internal const float IronSmoothness = .36f;

        /// <summary>Thin wood varnish under the button text.</summary>
        internal const float WoodSmoothness = .27f;

        /// <summary>Shallow rise of the rounded oak lip.</summary>
        internal static readonly Vector3 OakLip = new(0f, -.367f, -.071f);

        /// <summary>Oak rest face mounted behind the vellum.</summary>
        internal static readonly Vector3 Board = new(.997f, .149f, .078f);

        /// <summary>Overall dimensions of the lower retaining rail.</summary>
        internal static readonly Vector3 LipSize = new(1.05f, .073f, .124f);

        /// <summary>Iron bracket placed just outside the book.</summary>
        internal static readonly Vector3 Corner = new(.47f, .248f, .025f);

        /// <summary>Small pressed plates along the corners.</summary>
        internal static readonly Vector3 IronPlate = new(.107f, .101f, .029f);

        /// <summary>Rivet geometry on each iron plate.</summary>
        internal static readonly Vector3 PegSize = new(.019f, .019f, .012f);

        /// <summary>Squashed depth of the iron plaque base.</summary>
        internal static readonly Vector3 PlaqueBase = new(1f, 1f, .67f);

        /// <summary>Sculpted face raised in the plaque frame.</summary>
        internal static readonly Vector3 FaceSize = new(.825f, .72f, .44f);

        /// <summary>Position of the raised button face.</summary>
        internal static readonly Vector3 FaceOffset = new(0f, 0f, -.30f);

        /// <summary>Four raised studs on the plaque corners.</summary>
        internal static readonly Vector3 PlaqueStud = new(.437f, .266f, -.34f);

        /// <summary>Dimensions of the small device-scale studs.</summary>
        internal static readonly Vector3 PlaqueStudSize = new(
            .035f,
            .12f,
            .12f
        );

        /// <summary>Central ornaments on the metal frame.</summary>
        internal static readonly Vector3 PlaqueDiamond = new(0f, .375f, -.29f);

        /// <summary>Dimensions of the central metal motif.</summary>
        internal static readonly Vector3 DiamondSize = new(.078f, .22f, .14f);

        /// <summary>Brown-black finish for the ironwork.</summary>
        internal static readonly Color IronColor = new(.235f, .187f, .152f);

        /// <summary>Warm wood finish behind the ivory lettering.</summary>
        internal static readonly Color FaceColor = new(.90f, .78f, .64f);

        /// <summary>Neutral warmth illuminating the manuscript.</summary>
        internal static readonly Color ReadingColor = new(1f, .93f, .83f);
    }
}
