namespace Project.Interface.Constants
{
    /// <summary>Look-away thresholds shared by Quest workshop scenes.</summary>
    internal static class QuestWorkshopPlacementConstants
    {
        /// <summary>Required horizontal turn away from the fixture.</summary>
        internal const float RecenterAngle = 60f;

        /// <summary>Seconds to hold the new direction before moving.</summary>
        internal const float RecenterDelay = .30f;

        /// <summary>Minimum squared horizontal length of the head direction.</summary>
        internal const float MinimumHorizontalGazeSquared = .04f;
    }
}
