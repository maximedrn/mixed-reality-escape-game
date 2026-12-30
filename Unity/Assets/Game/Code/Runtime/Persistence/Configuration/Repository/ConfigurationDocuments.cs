namespace Project.Persistence
{
    using System;
    using System.Security.Cryptography;
    using System.Text;
    using Project.Core.Configuration;

    /// <summary>Manages configuration documents data and behavior.</summary>
    internal sealed class ConfigurationDocuments
    {
        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="ConfigurationDocuments"/> class.
        /// </summary>
        /// <param name="settings">The settings to apply.</param>
        /// <param name="language">The language.</param>
        /// <param name="locale">The selected language's identifier.</param>
        internal ConfigurationDocuments(
            string settings,
            string language,
            string locale = ConfigurationProtocol.DefaultLocale
        )
        {
            this.Settings = settings;
            this.Language = language;
            this.Locale = locale;
        }

        /// <summary>Gets the settings.</summary>
        internal string Settings { get; }

        /// <summary>Gets the language.</summary>
        internal string Language { get; }

        /// <summary>Gets the locale expected in the text document.</summary>
        internal string Locale { get; }

        /// <summary>Computes a hash.</summary>
        /// <param name="content">The content.</param>
        /// <returns>The resulting string.</returns>
        internal static string Hash(string content)
        {
            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(content));
            return BitConverter
                .ToString(hash)
                .Replace(ConfigurationProtocol.HashSeparator, string.Empty)
                .ToLowerInvariant();
        }
    }
}
