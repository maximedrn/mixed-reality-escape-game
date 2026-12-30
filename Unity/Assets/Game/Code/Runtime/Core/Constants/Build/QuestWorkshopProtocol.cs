namespace Project.Core.Constants
{
    /// <summary>
    /// Android launch arguments for the separate workshop APK.
    /// </summary>
    public static class QuestWorkshopProtocol
    {
        /// <summary>
        /// Intent key selecting a scene from the workshop build.
        /// </summary>
        public const string SceneExtra = "tohannic_workshop";

        /// <summary>Intent method reading the stored scene index.</summary>
        public const string ReadIndex = "getIntExtra";
    }
}
