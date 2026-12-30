namespace Project.Monster.Constants
{
    /// <summary>Buffer layout of the right-arm chain.</summary>
    internal static class MonsterStrikeConstants
    {
        /// <summary>Number of transforms in the arm chain.</summary>
        internal const int Joints = 3;

        /// <summary>The upper joint position in the solver buffer.</summary>
        internal const int Shoulder = 0;

        /// <summary>The forearm joint position in the solver buffer.</summary>
        internal const int Elbow = 1;

        /// <summary>The last joint position in the solver buffer.</summary>
        internal const int Wrist = 2;
    }
}
