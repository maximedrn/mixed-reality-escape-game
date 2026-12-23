using System;
using UnityEngine;

namespace RoomGeneration.Events
{
    public static class GameEvents
    {
        private static GameObject _capturedPlayer;

        public static event Action<NoiseEvent> Noise;
        public static event Action<ImpactEvent> Impact;
        public static event Action<GameObject> PlayerCaptured;

        public static void EmitNoise(NoiseEvent noise) => Noise?.Invoke(noise);

        public static void EmitImpact(ImpactEvent impact) => Impact?.Invoke(impact);

        internal static bool HasCapturedPlayer(GameObject player) =>
            player is not null && ReferenceEquals(_capturedPlayer, player);

        internal static void EmitPlayerCaptured(GameObject player)
        {
            if (!player || HasCapturedPlayer(player))
            {
                return;
            }

            _capturedPlayer = player;
            PlayerCaptured?.Invoke(player);
        }

        // Also runs when entering Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Noise = null;
            Impact = null;
            PlayerCaptured = null;
            _capturedPlayer = null;
        }
    }
}
