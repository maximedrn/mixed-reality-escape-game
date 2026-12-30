namespace Project.Editor
{
    using System;
    using System.Reflection;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.TestRelayStartupConstants;

    /// <summary>
    /// Keep the optional assistant relay out of unattended game tests.
    /// A connection timeout is otherwise attributed to the active test.
    /// </summary>
    internal static class TestRelayStartup
    {
        /// <summary>Run before the relay's deferred editor callback.</summary>
        [InitializeOnLoadMethod]
        private static void Configure()
        {
            if (
                !Application.isBatchMode
                || !Array.Exists(
                    Environment.GetCommandLineArgs(),
                    arg =>
                        string.Equals(
                            arg,
                            TestFlag,
                            StringComparison.OrdinalIgnoreCase
                        )
                )
            )
            {
                return;
            }

            // RelayService is internal to the optional editor package. Use
            // its public test hook without adding a player dependency.
            foreach (
                Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()
            )
            {
                Type relay = assembly.GetType(RelayType, false);
                if (relay != null)
                {
                    relay
                        .GetMethod(
                            TestHook,
                            BindingFlags.Static | BindingFlags.Public
                        )
                        ?.Invoke(null, null);
                    return;
                }
            }
        }
    }
}
