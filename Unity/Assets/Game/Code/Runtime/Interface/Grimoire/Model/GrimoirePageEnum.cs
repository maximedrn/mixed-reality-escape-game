namespace Project.Interface
{
    /// <summary>Defines the supported grimoire page values.</summary>
    public enum GrimoirePage
    {
        /// <summary>Home.</summary>
        Home,

        /// <summary>Preparation.</summary>
        Preparation,

        /// <summary>HUD.</summary>
        Hud,

        /// <summary>Hint.</summary>
        Hint,

        /// <summary>Pause.</summary>
        Pause,

        /// <summary>Help.</summary>
        Help,

        /// <summary>Asks before closing the application.</summary>
        ConfirmQuitGame,

        /// <summary>Result.</summary>
        Result,

        /// <summary>Death.</summary>
        Death,

        /// <summary>The room's puzzle notes in the same bound volume.</summary>
        Journal,

        /// <summary>Asks before resetting the current run.</summary>
        ConfirmRestart,

        /// <summary>Asks before abandoning the current run.</summary>
        ConfirmReturnToMenu,
    }
}
