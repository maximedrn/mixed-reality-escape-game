namespace Project.Interface
{
    using Oculus.Interaction;
    using UnityEngine;

    /// <summary>
    /// Disables the SDK interaction pipeline while retaining hand skeletons.
    /// </summary>
    public static class QuestInteractionSource
    {
        /// <summary>Identifies SDK game interaction drivers.</summary>
        /// <param name="behaviour">A component in the active scene.</param>
        /// <returns>Whether the component performs SDK interaction.</returns>
        public static bool IsGameInteraction(MonoBehaviour behaviour) =>
            behaviour is IInteractor || behaviour is PointableCanvasModule;

        /// <summary>Disables SDK interaction drivers in the scene.</summary>
        public static void DisableGameInteractions()
        {
            MonoBehaviour[] behaviours =
                Object.FindObjectsByType<MonoBehaviour>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                );
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (IsGameInteraction(behaviour))
                {
                    behaviour.enabled = false;
                }
            }
        }
    }
}
