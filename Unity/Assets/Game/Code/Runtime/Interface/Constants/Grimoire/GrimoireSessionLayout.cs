namespace Project.Interface.Constants
{
    /// <summary>Fixed positions of the session pages on the spread.</summary>
    internal static class GrimoireSessionLayout
    {
        /// <summary>Text size of the elapsed clock.</summary>
        internal const int ClockSize = 62;

        /// <summary>Session title at the top of the left leaf.</summary>
        internal static readonly (float, float, float, float) SessionTitle = (
            -.238f,
            .32f,
            .357f,
            .12f
        );

        /// <summary>Ornament below the session heading.</summary>
        internal static readonly (float, float, float, float) SessionCrest = (
            -.238f,
            .227f,
            .241f,
            .072f
        );

        /// <summary>Full readable paragraph on the left leaf.</summary>
        internal static readonly (float, float, float, float) SessionNote = (
            -.238f,
            .018f,
            .341f,
            .259f
        );

        /// <summary>Label above the session counter.</summary>
        internal static readonly (float, float, float, float) ElapsedLabel = (
            -.238f,
            -.207f,
            .30f,
            .086f
        );

        /// <summary>Elapsed minutes and seconds.</summary>
        internal static readonly (float, float, float, float) Clock = (
            -.238f,
            -.306f,
            .29f,
            .099f
        );

        /// <summary>Top action on the right leaf.</summary>
        internal static readonly (float, float, float, float) FirstAction = (
            .237f,
            .249f,
            .342f,
            .111f
        );

        /// <summary>Second action on the right leaf.</summary>
        internal static readonly (float, float, float, float) SecondAction = (
            .237f,
            .089f,
            .342f,
            .111f
        );

        /// <summary>Third action on the right leaf.</summary>
        internal static readonly (float, float, float, float) ThirdAction = (
            .237f,
            -.071f,
            .342f,
            .111f
        );

        /// <summary>Last action on the right leaf.</summary>
        internal static readonly (float, float, float, float) FourthAction = (
            .237f,
            -.231f,
            .342f,
            .111f
        );

        /// <summary>The primary confirmation button.</summary>
        internal static readonly (float, float, float, float) Accept = (
            .237f,
            .122f,
            .353f,
            .125f
        );

        /// <summary>The safe return action in a confirmation.</summary>
        internal static readonly (float, float, float, float) Cancel = (
            .237f,
            -.081f,
            .328f,
            .112f
        );

        /// <summary>Difficulty on the right of a completed run.</summary>
        internal static readonly (float, float, float, float) ResultMode = (
            .237f,
            .25f,
            .342f,
            .104f
        );

        /// <summary>Hints used by the completed run.</summary>
        internal static readonly (float, float, float, float) ResultHints = (
            .237f,
            .103f,
            .342f,
            .088f
        );
    }
}
