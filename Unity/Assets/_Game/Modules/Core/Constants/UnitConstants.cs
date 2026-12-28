namespace Project.Core.Constants
{
    /// <summary>Unit conversions and mathematical mesh invariants.</summary>
    public static class UnitConstants
    {
        /// <summary>Percentage numerator for a normalized fraction.</summary>
        public const int Percent = 100;

        /// <summary>Seconds in one minute.</summary>
        public const int SecondsPerMinute = 60;

        /// <summary>Millimetres in one metre.</summary>
        public const int MillimetresPerMetre = 1000;

        /// <summary>Indices forming a triangle.</summary>
        public const int IndicesPerTriangle = 3;

        /// <summary>Ratio between a circle's diameter and radius.</summary>
        public const int DiameterFactor = 2;

        /// <summary>
        /// Fraction of a whole corresponding to its midpoint.
        /// </summary>
        public const float Half = 0.5f;
    }
}
