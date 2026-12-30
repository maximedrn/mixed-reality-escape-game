namespace Project.Interface.Constants
{
    /// <summary>
    /// Shader properties and accents of the sculpted controls.
    /// </summary>
    internal static class GrimoireButtonConstants
    {
        /// <summary>Base tint of the metal.</summary>
        internal const string BaseColor = "_BaseColor";

        /// <summary>Emissive tint of the highlighted metal.</summary>
        internal const string EmissionColor = "_EmissionColor";

        /// <summary>Lit shader variant used on hover.</summary>
        internal const string EmissionKeyword = "_EMISSION";

        /// <summary>Amount of gold reflected on hover.</summary>
        internal const float Warmth = .45f;

        /// <summary>Emissive brightness of the hovered surface.</summary>
        internal const float EmissionStrength = .9f;
    }
}
