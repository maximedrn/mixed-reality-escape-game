using Newtonsoft.Json;

namespace RoomGeneration.Items
{
    internal enum ImpactEffect
    {
        None,
        Reaction,
        Slow,
        Stun,
    }

    internal sealed class ImpactRule
    {
        [JsonConstructor]
        public ImpactRule(ImpactEffect effect, float minImpactStrength, float? baseDuration = null)
        {
            if (!float.IsFinite(minImpactStrength) || minImpactStrength < 0f)
            {
                throw new JsonSerializationException(
                    "An impact rule requires a finite, nonnegative minImpactStrength."
                );
            }

            if (
                (effect is ImpactEffect.Slow or ImpactEffect.Stun && !baseDuration.HasValue)
                || (baseDuration.HasValue && (!float.IsFinite(baseDuration.Value) || baseDuration.Value <= 0f))
            )
            {
                throw new JsonSerializationException("Slow and Stun require a finite, positive baseDuration.");
            }

            Effect = effect;
            MinImpactStrength = minImpactStrength;
            BaseDuration = baseDuration.GetValueOrDefault();
        }

        [JsonProperty(Required = Required.Always)]
        public ImpactEffect Effect { get; }

        [JsonProperty(Required = Required.Always)]
        public float MinImpactStrength { get; }
        public float BaseDuration { get; }
    }
}
