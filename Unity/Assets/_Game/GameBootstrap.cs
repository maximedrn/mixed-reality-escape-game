using RoomGeneration;
using Tohannic.Core.Monster;
using Tohannic.Desktop;
using UnityEngine;

namespace Tohannic
{
    /// <summary>Starts the Desktop game scene.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private enum Mode
        {
            Desktop,
            VR,
        }

        [SerializeField]
        private Mode _mode = Mode.Desktop;

        [SerializeField]
        private DifficultyLevel _difficulty = DifficultyLevel.Normal;

        private void Awake()
        {
            if (Application.platform == RuntimePlatform.Android || _mode == Mode.VR)
            {
                throw new System.NotSupportedException("VR mode is not implemented.");
            }

            EnvironmentLighting.Create();
            DesktopLauncher.Initialize(DifficultyProfile.Create(_difficulty));
        }
    }
}
