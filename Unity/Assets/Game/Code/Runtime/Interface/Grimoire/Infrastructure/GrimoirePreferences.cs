namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Interface.Constants.GrimoireControllerConstants;

    /// <summary>Stores local grimoire and audio preferences.</summary>
    internal sealed class GrimoirePreferences
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GrimoirePreferences"/>
        /// class.
        /// </summary>
        /// <param name="volume">Audio volume.</param>
        /// <param name="scale">UI scale.</param>
        /// <param name="leftHand">
        /// Whether the left hand controls the menu.
        /// </param>
        /// <param name="highContrast">
        /// Whether the grimoire uses high contrast.
        /// </param>
        /// <param name="reducedMotion">
        /// Whether to limit interface animation.
        /// </param>
        internal GrimoirePreferences(
            float volume,
            float scale,
            bool leftHand,
            bool highContrast,
            bool reducedMotion
        )
        {
            this.Volume = volume;
            this.Scale = scale;
            this.LeftHand = leftHand;
            this.HighContrast = highContrast;
            this.ReducedMotion = reducedMotion;
        }

        /// <summary>Gets the audio volume.</summary>
        internal float Volume { get; }

        /// <summary>Gets the UI scale.</summary>
        internal float Scale { get; }

        /// <summary>
        /// Gets a value indicating whether the left hand opens the menu.
        /// </summary>
        internal bool LeftHand { get; }

        /// <summary>
        /// Gets a value indicating whether high contrast is enabled.
        /// </summary>
        internal bool HighContrast { get; }

        /// <summary>
        /// Gets a value indicating whether grimoire motion is limited.
        /// </summary>
        internal bool ReducedMotion { get; }

        /// <summary>
        /// Reads local preferences with the configured defaults.
        /// </summary>
        /// <returns>The current player's preferences.</returns>
        internal static GrimoirePreferences Read() =>
            new GrimoirePreferences(
                ReadVolume(),
                Mathf.Clamp(
                    PlayerPrefs.GetFloat(
                        TohannicUIScale,
                        GameConfiguration.Float(
                            SettingId.Ui_Preferences_HudScale
                        )
                    ),
                    GameConfiguration.Float(SettingId.Ui_Preferences_UiScale),
                    GameConfiguration.Float(SettingId.Ui_Preferences_UiScale2)
                ),
                ReadFlag(TohannicUILeftHand, SettingId.Ui_Preferences_LeftHand),
                ReadFlag(
                    TohannicUIContrast,
                    SettingId.Ui_Preferences_HighContrast
                ),
                ReadFlag(
                    TohannicUIReduceMotion,
                    SettingId.Ui_Preferences_ReducedMotion
                )
            );

        /// <summary>
        /// Saves settings under the existing persistent keys.
        /// </summary>
        internal void Save()
        {
            PlayerPrefs.SetFloat(TohannicUIVolume, this.Volume);
            PlayerPrefs.SetFloat(TohannicUIScale, this.Scale);
            PlayerPrefs.SetInt(TohannicUILeftHand, this.LeftHand ? 1 : 0);
            PlayerPrefs.SetInt(TohannicUIContrast, this.HighContrast ? 1 : 0);
            PlayerPrefs.SetInt(
                TohannicUIReduceMotion,
                this.ReducedMotion ? 1 : 0
            );
            PlayerPrefs.Save();
        }

        /// <summary>Restores audio muted by the old default once.</summary>
        /// <returns>The stored volume or the configured default.</returns>
        private static float ReadVolume()
        {
            float fallback = GameConfiguration.Float(
                SettingId.Ui_Preferences_Volume
            );
            float volume = Mathf.Clamp01(
                PlayerPrefs.GetFloat(TohannicUIVolume, fallback)
            );
            if (volume <= 0f && !PlayerPrefs.HasKey(AudioOutputMigration))
            {
                volume = fallback;
                PlayerPrefs.SetFloat(TohannicUIVolume, volume);
            }

            PlayerPrefs.SetInt(AudioOutputMigration, 1);
            return volume;
        }

        /// <summary>Reads a boolean preference stored as an integer.</summary>
        /// <param name="key">The original PlayerPrefs key.</param>
        /// <param name="setting">The configured fallback setting.</param>
        /// <returns>The effective boolean value.</returns>
        private static bool ReadFlag(string key, SettingId setting) =>
            PlayerPrefs.GetInt(key, GameConfiguration.Integer(setting)) != 0;
    }
}
