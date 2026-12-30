namespace Project.Persistence
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using Newtonsoft.Json.Linq;
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>
    /// Reads and validates complete configuration documents before they enter
    /// the database.
    /// </summary>
    public static class ConfigurationResources
    {
        /// <summary>Registers source.</summary>
        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterAssembliesLoaded
        )]
        public static void RegisterSource() =>
            GameConfiguration.RegisterSource(() => Parse(ReadPackaged()));

        /// <summary>Reads the configuration resources inputs.</summary>
        /// <returns>The decoded .</returns>
        internal static ConfigurationDocuments Read()
        {
            ConfigurationDocuments packaged = ReadPackaged();
            if (Application.isEditor)
            {
                return packaged;
            }

            string directory = Path.Combine(
                Application.persistentDataPath,
                ConfigurationProtocol.OverrideDirectory
            );
            string settings = Path.Combine(
                directory,
                ConfigurationProtocol.SettingsFileName
            );
            string language = Path.Combine(
                directory,
                packaged.Locale + ConfigurationProtocol.LanguageExtension
            );
            string language2 = File.Exists(language)
                ? File.ReadAllText(language)
                : packaged.Language;
            return new ConfigurationDocuments(
                File.Exists(settings)
                    ? File.ReadAllText(settings)
                    : packaged.Settings,
                language2,
                packaged.Locale
            );
        }

        /// <summary>Parses.</summary>
        /// <param name="documents">The documents.</param>
        /// <returns>The resulting configuration snapshot.</returns>
        internal static ConfigurationSnapshot Parse(
            ConfigurationDocuments documents
        )
        {
            JObject language = ReadDocument(documents.Language);
            JObject settings = ReadDocument(documents.Settings);
            if (
                ReadString(language, ConfigurationProtocol.LocaleProperty)
                != documents.Locale
            )
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            string[] texts = ReadLanguage(language);
            double[] numbers = ReadSettings(settings);
            ConfigurationValidation.Validate(numbers);
            return new ConfigurationSnapshot(texts, numbers);
        }

        /// <summary>Reads packaged.</summary>
        /// <returns>The decoded packaged.</returns>
        private static ConfigurationDocuments ReadPackaged()
        {
            TextAsset settings = Resources.Load<TextAsset>(
                ConfigurationProtocol.SettingsResource
            );

            // Authoring tools use the source language. Players prefer the
            // translation matching their system UI language.
            string locale = Application.isEditor
                ? ConfigurationProtocol.DefaultLocale
                : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            TextAsset language = LoadLanguage(locale);
            if (!language && locale != ConfigurationProtocol.DefaultLocale)
            {
                locale = ConfigurationProtocol.DefaultLocale;
                language = LoadLanguage(locale);
            }

            if (!settings || !language)
            {
                throw new InvalidOperationException(
                    ConfigurationProtocol.SourceUnavailable
                );
            }

            return new ConfigurationDocuments(
                settings.text,
                language.text,
                locale
            );
        }

        /// <summary>
        /// Resolves the imported translation for a language code.
        /// </summary>
        /// <param name="locale">The lower-case language code.</param>
        /// <returns>The packaged text, if available.</returns>
        private static TextAsset LoadLanguage(string locale) =>
            Resources.Load<TextAsset>(
                ConfigurationProtocol.LanguageResources
                    + locale
                    + ConfigurationProtocol.AssetPathSeparator
                    + locale
            );

        /// <summary>Reads document.</summary>
        /// <param name="json">The JSON.</param>
        /// <returns>The decoded document.</returns>
        private static JObject ReadDocument(string json)
        {
            JObject document = JObject.Parse(
                json,
                new JsonLoadSettings
                {
                    CommentHandling = CommentHandling.Ignore,
                    DuplicatePropertyNameHandling =
                        DuplicatePropertyNameHandling.Error,
                }
            );
            JToken version = document[ConfigurationProtocol.VersionProperty];
            if (
                version?.Type != JTokenType.Integer
                || (int)version != ConfigurationProtocol.FormatVersion
            )
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            return document;
        }

        /// <summary>Computes entries.</summary>
        /// <param name="document">The document to read or validate.</param>
        /// <param name="prefix">The prefix.</param>
        /// <returns>
        /// The resulting i enumerable&lt;(string ID, j token value)&gt;.
        /// </returns>
        private static IEnumerable<(string Id, JToken Value)> Entries(
            JObject document,
            string prefix = null
        )
        {
            foreach (JProperty property in document.Properties())
            {
                if (
                    prefix == null
                    && (
                        property.Name == ConfigurationProtocol.VersionProperty
                        || property.Name == ConfigurationProtocol.LocaleProperty
                    )
                )
                {
                    continue;
                }

                string id = EntryId(property.Name, prefix);
                if (property.Value is JObject children)
                {
                    if (!children.HasValues)
                    {
                        throw new FormatException(
                            ConfigurationProtocol.InvalidDocument
                        );
                    }

                    foreach (
                        (string Id, JToken Value) child in Entries(children, id)
                    )
                    {
                        yield return child;
                    }
                }
                else
                {
                    yield return (id, property.Value);
                }
            }
        }

        /// <summary>
        /// Validates an individual configuration key and joins it to the parent
        /// key.
        /// </summary>
        /// <param name="segment">The JSON property name.</param>
        /// <param name="prefix">The parent configuration key, if any.</param>
        /// <returns>The canonical configuration identifier.</returns>
        private static string EntryId(string segment, string prefix)
        {
            if (string.IsNullOrEmpty(segment) || !char.IsLower(segment[0]))
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            foreach (char character in segment)
            {
                if (!char.IsLetterOrDigit(character))
                {
                    throw new FormatException(
                        ConfigurationProtocol.InvalidDocument
                    );
                }
            }

            string part =
                char.ToUpperInvariant(segment[0]) + segment.Substring(1);
            return prefix == null
                ? part
                : prefix + ConfigurationProtocol.IdSeparator + part;
        }

        /// <summary>Reads language.</summary>
        /// <param name="document">The document to read or validate.</param>
        /// <returns>The decoded language.</returns>
        private static string[] ReadLanguage(JObject document)
        {
            string[] texts = new string[Enum.GetValues(typeof(TextId)).Length];
            HashSet<TextId> seen = new HashSet<TextId>();
            foreach ((string Id, JToken Value) entry in Entries(document))
            {
                string key = entry.Id;
                if (
                    !Enum.TryParse(key, out TextId id)
                    || !Enum.IsDefined(typeof(TextId), id)
                    || key != id.ToString()
                    || !seen.Add(id)
                )
                {
                    throw new FormatException(
                        ConfigurationProtocol.InvalidDocument
                    );
                }

                if (entry.Value.Type != JTokenType.String)
                {
                    throw new FormatException(
                        ConfigurationProtocol.InvalidDocument
                    );
                }

                string text = (string)entry.Value;
                int arity = TextTemplateConstants.ArgumentCount(id);
                if (arity >= 0)
                {
                    _ = string.Format(
                        CultureInfo.InvariantCulture,
                        text,
                        new object[arity]
                    );
                }

                texts[(int)id] = text;
            }

            if (seen.Count != texts.Length)
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            return texts;
        }

        /// <summary>Reads settings.</summary>
        /// <param name="document">The document to read or validate.</param>
        /// <returns>The decoded settings.</returns>
        private static double[] ReadSettings(JObject document)
        {
            double[] values = new double[
                Enum.GetValues(typeof(SettingId)).Length
            ];
            HashSet<SettingId> seen = new HashSet<SettingId>();
            foreach ((string Id, JToken Value) entry in Entries(document))
            {
                string key = entry.Id;
                if (
                    !Enum.TryParse(key, out SettingId id)
                    || !Enum.IsDefined(typeof(SettingId), id)
                    || key != id.ToString()
                    || !seen.Add(id)
                )
                {
                    throw new FormatException(
                        ConfigurationProtocol.InvalidDocument
                    );
                }

                string kind = SettingKinds.Expected(id);
                JToken token = entry.Value;
                if (
                    token == null
                    || (
                        token.Type != JTokenType.Integer
                        && token.Type != JTokenType.Float
                    )
                )
                {
                    throw new FormatException(
                        ConfigurationProtocol.InvalidDocument
                    );
                }

                double value = (double)token;
                if (
                    double.IsNaN(value)
                    || double.IsInfinity(value)
                    || (
                        kind == ConfigurationProtocol.FloatKind
                        && Math.Abs(value) > float.MaxValue
                    )
                    || (
                        kind == ConfigurationProtocol.IntegerKind
                        && (
                            Math.Abs(value - Math.Truncate(value)) > 0d
                            || value < int.MinValue
                            || value > int.MaxValue
                        )
                    )
                )
                {
                    throw new FormatException(
                        ConfigurationProtocol.InvalidDocument
                    );
                }

                values[(int)id] = value;
            }

            if (seen.Count != values.Length)
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            return values;
        }

        /// <summary>Reads string.</summary>
        /// <param name="entry">The entry.</param>
        /// <param name="property">The property.</param>
        /// <returns>The decoded string.</returns>
        private static string ReadString(JObject entry, string property)
        {
            JToken token = entry[property];
            if (token?.Type != JTokenType.String)
            {
                throw new FormatException(
                    ConfigurationProtocol.InvalidDocument
                );
            }

            return (string)token;
        }
    }
}
