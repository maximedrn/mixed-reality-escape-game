using System;
using UnityEngine;

namespace RoomGeneration.Events
{
    public static class GameEvents
    {
        public static event Action<NoiseEvent> Noise;
        public static event Action<ImpactEvent> Impact;

        public static void EmitNoise(NoiseEvent noise) => Noise?.Invoke(noise);

        public static void EmitImpact(ImpactEvent impact) => Impact?.Invoke(impact);

        // Also runs when entering Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Noise = null;
            Impact = null;
        }
    }
}
