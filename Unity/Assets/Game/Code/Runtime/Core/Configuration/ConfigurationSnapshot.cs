namespace Project.Core.Configuration
{
    /// <summary>
    /// Immutable configuration loaded from the language and settings documents.
    /// </summary>
    public sealed class ConfigurationSnapshot
    {
        private readonly string[] _texts;
        private readonly double[] _numbers;

        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="ConfigurationSnapshot"/> class.
        /// </summary>
        /// <param name="texts">
        /// Messages indexed by their stable text identifier.
        /// </param>
        /// <param name="numbers">
        /// Settings indexed by their stable setting identifier.
        /// </param>
        public ConfigurationSnapshot(string[] texts, double[] numbers)
        {
            this._texts = (string[])texts.Clone();
            this._numbers = (double[])numbers.Clone();
        }

        /// <summary>Retrieves a translated message.</summary>
        /// <param name="id">The message identifier.</param>
        /// <returns>The configured message.</returns>
        public string Text(TextId id) => this._texts[(int)id];

        /// <summary>Retrieves a numeric setting.</summary>
        /// <param name="id">The setting identifier.</param>
        /// <returns>The configured numeric value.</returns>
        public double Number(SettingId id) => this._numbers[(int)id];
    }
}
