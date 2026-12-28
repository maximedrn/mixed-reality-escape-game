namespace Project.Editor
{
    using Project.Persistence;
    using UnityEditor;

    /// <summary>
    /// Manages configuration editor startup data and behavior.
    /// </summary>
    internal static class ConfigurationEditorStartup
    {
        /// <summary>Registers.</summary>
        [InitializeOnLoadMethod]
        private static void Register() =>
            ConfigurationResources.RegisterSource();
    }
}
