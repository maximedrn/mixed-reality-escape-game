namespace Project.Core.Configuration
{
    using System;
    using System.Globalization;
    using System.Threading;

    /// <summary>
    /// Provides the active immutable configuration without querying SQLite in
    /// game loops.
    /// </summary>
    public static class GameConfiguration
    {
        private static readonly object _gate = new object();
        private static Func<ConfigurationSnapshot> _sourceLoader;
        private static ConfigurationSnapshot _current;
        private static bool _databaseReady;
        private static bool _initializationFailed;

        /// <summary>
        /// Gets a value indicating whether the configuration was read back from
        /// SQLite.
        /// </summary>
        public static bool DatabaseReady => Volatile.Read(ref _databaseReady);

        /// <summary>
        /// Gets a value indicating whether startup configuration initialization
        /// failed.
        /// </summary>
        public static bool InitializationFailed =>
            Volatile.Read(ref _initializationFailed);

        /// <summary>
        /// Reports a failure before a playable configuration could be
        /// published.
        /// </summary>
        public static void MarkInitializationFailed() =>
            Volatile.Write(ref _initializationFailed, true);

        /// <summary>
        /// Registers the resource loader at the Unity composition boundary.
        /// </summary>
        /// <param name="loader">
        /// The resource loader called before the first use.
        /// </param>
        public static void RegisterSource(Func<ConfigurationSnapshot> loader)
        {
            lock (_gate)
            {
                _sourceLoader = loader;
                Volatile.Write(ref _current, null);
                Volatile.Write(ref _databaseReady, false);
                Volatile.Write(ref _initializationFailed, false);
            }
        }

        /// <summary>
        /// Publishes the validated configuration read from the database.
        /// </summary>
        /// <param name="snapshot">The loaded snapshot.</param>
        public static void PublishDatabase(ConfigurationSnapshot snapshot)
        {
            Volatile.Write(
                ref _current,
                snapshot ?? throw new ArgumentNullException(nameof(snapshot))
            );
            Volatile.Write(ref _initializationFailed, false);
            Volatile.Write(ref _databaseReady, true);
        }

        /// <summary>
        /// Publishes the packaged values for initialization before SQLite
        /// completes.
        /// </summary>
        /// <param name="snapshot">The validated packaged snapshot.</param>
        public static void PublishSource(ConfigurationSnapshot snapshot)
        {
            Volatile.Write(
                ref _current,
                snapshot ?? throw new ArgumentNullException(nameof(snapshot))
            );
        }

        /// <summary>Retrieves a message from the selected language.</summary>
        /// <param name="id">The stable message identifier.</param>
        /// <returns>The configured message.</returns>
        public static string Text(TextId id) => Current().Text(id);

        /// <summary>
        /// Formats a localized message with its runtime arguments.
        /// </summary>
        /// <param name="id">The stable message identifier.</param>
        /// <param name="arguments">Values used by the message template.</param>
        /// <returns>The formatted message.</returns>
        public static string Format(TextId id, params object[] arguments) =>
            string.Format(CultureInfo.CurrentCulture, Text(id), arguments);

        /// <summary>Retrieves a floating-point setting.</summary>
        /// <param name="id">The setting identifier.</param>
        /// <returns>The configured floating-point value.</returns>
        public static float Float(SettingId id) => (float)Current().Number(id);

        /// <summary>Retrieves a double-precision setting.</summary>
        /// <param name="id">The setting identifier.</param>
        /// <returns>The configured numeric value.</returns>
        public static double Double(SettingId id) => Current().Number(id);

        /// <summary>Retrieves an integral setting.</summary>
        /// <param name="id">The setting identifier.</param>
        /// <returns>The configured integer.</returns>
        public static int Integer(SettingId id) =>
            checked((int)Current().Number(id));

        /// <summary>
        /// Retrieves a configuration snapshot, loading the packaged source when
        /// necessary.
        /// </summary>
        /// <returns>The active snapshot.</returns>
        private static ConfigurationSnapshot Current()
        {
            ConfigurationSnapshot snapshot = Volatile.Read(ref _current);
            if (snapshot != null)
            {
                return snapshot;
            }

            lock (_gate)
            {
                if (_current == null)
                {
                    _current = (
                        _sourceLoader
                        ?? throw new InvalidOperationException(
                            ConfigurationProtocol.SourceUnavailable
                        )
                    )();
                }

                return _current;
            }
        }
    }
}
