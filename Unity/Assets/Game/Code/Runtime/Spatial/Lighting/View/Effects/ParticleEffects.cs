namespace Project.Spatial
{
    using UnityEngine;

    /// <summary>Loads the authored effect templates for dynamic room objects.</summary>
    public static class ParticleEffects
    {
        public const string ResourceRoot = "Effects/Particles/";

        /// <summary>Groups the runtime resources by their owning feature.</summary>
        public static string Path(ParticleEffectKind effect) =>
            ResourceRoot
            + (
                effect switch
                {
                    ParticleEffectKind.RoomMist
                    or ParticleEffectKind.RoomDust
                    or ParticleEffectKind.TorchEmbers
                    or ParticleEffectKind.CandleEmbers => "Room/",
                    ParticleEffectKind.GrimoireMotes
                    or ParticleEffectKind.GrimoireDust
                    or ParticleEffectKind.LecternDust
                    or ParticleEffectKind.BookMagic => "Grimoire/",
                    _ => "Alchemy/",
                }
            )
            + effect;

        /// <summary>Finds the saved prefab for a shared effect.</summary>
        public static GameObject Load(ParticleEffectKind effect) =>
            Resources.Load<GameObject>(Path(effect));

        /// <summary>Spawns an authored emitter in the supplied local space.</summary>
        public static ParticleSystem Create(
            ParticleEffectKind effect,
            Transform parent
        )
        {
            GameObject prefab = Load(effect);
            return prefab
                ? Object
                    .Instantiate(prefab, parent, false)
                    .GetComponent<ParticleSystem>()
                : null;
        }
    }
}
