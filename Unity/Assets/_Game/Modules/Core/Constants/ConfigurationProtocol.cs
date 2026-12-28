namespace Project.Core.Configuration
{
    /// <summary>
    /// Stable identifiers and bootstrap diagnostics for configuration
    /// documents.
    /// </summary>
    public static class ConfigurationProtocol
    {
        /// <summary>Resource key of the game settings document.</summary>
        public const string SettingsResource = "Configuration/game-settings";

        /// <summary>Resource key of the French language document.</summary>
        public const string LanguageResource = "Configuration/fr";

        /// <summary>Persistent document kind for the game settings.</summary>
        public const string SettingsKind = "settings";

        /// <summary>
        /// Persistent document kind for the selected language.
        /// </summary>
        public const string LanguageKind = "language.fr";

        /// <summary>
        /// Only used when a language file has not yet been loaded.
        /// </summary>
        public const string SourceUnavailable = "TOH_CONFIG_MISSING";

        /// <summary>
        /// Bootstrap error code for a malformed configuration before
        /// translations are safe to use.
        /// </summary>
        public const string InvalidDocument = "TOH_CONFIG_INVALID";

        /// <summary>
        /// The separator emitted by the SHA-256 hexadecimal formatter.
        /// </summary>
        public const string HashSeparator = "-";

        /// <summary>The JSON setting type for integral values.</summary>
        public const string IntegerKind = "int";

        /// <summary>
        /// The JSON setting type for Unity floating-point values.
        /// </summary>
        public const string FloatKind = "float";

        /// <summary>Windows path separator.</summary>
        public const char WindowsPathSeparator = '\\';

        /// <summary>Unity asset path separator.</summary>
        public const char AssetPathSeparator = '/';

        /// <summary>
        /// The JSON setting type for double-precision values.
        /// </summary>
        public const string DoubleKind = "double";

        /// <summary>
        /// Persistent directory containing optional local configuration
        /// overrides.
        /// </summary>
        public const string OverrideDirectory = "Configuration";

        /// <summary>Filename of the editable settings document.</summary>
        public const string SettingsFileName = "game-settings.jsonc";

        /// <summary>Filename of the editable language document.</summary>
        public const string LanguageFileName = "fr.jsonc";

        /// <summary>Language code of the bundled French document.</summary>
        public const string Locale = "fr";

        /// <summary>Supported configuration file format.</summary>
        public const int FormatVersion = 2;

        /// <summary>Configuration JSON version property.</summary>
        public const string VersionProperty = "version";

        /// <summary>Configuration JSON locale property.</summary>
        public const string LocaleProperty = "locale";

        /// <summary>
        /// Extension of editor-imported commentable JSON documents.
        /// </summary>
        public const string JsoncExtension = "jsonc";

        /// <summary>Version of the Unity source-text importer.</summary>
        public const int JsoncImporterVersion = 1;

        /// <summary>Stable identifier of its main text asset.</summary>
        public const string JsoncAssetIdentifier = "source";

        /// <summary>Separator between enum identifier segments.</summary>
        public const char IdSeparator = '_';
    }
}
