using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using RoomGeneration.Items.Interactions;

namespace RoomGeneration.Items
{
    public sealed class ItemDefinition
    {
        [JsonIgnore]
        public string Id { get; internal set; }

        [JsonIgnore]
        public ItemCapabilities Capabilities { get; }

        public float? Mass { get; }
        public float? BreakThreshold { get; }
        internal FreePartDefinition[] FreeParts { get; }
        internal IReadOnlyList<ImpactRule> ImpactRules { get; }

        [JsonConstructor]
        internal ItemDefinition(
            [JsonProperty("capabilities")] ItemCapabilities[] capabilities,
            float? mass,
            float? breakThreshold,
            [JsonProperty("freeParts")] FreePartDefinition[] freeParts = null,
            [JsonProperty("impactRules")] ImpactRule[] impactRules = null
        )
        {
            foreach (ItemCapabilities capability in capabilities ?? Array.Empty<ItemCapabilities>())
            {
                if (capability is not (ItemCapabilities.Grabbable or ItemCapabilities.Breakable))
                {
                    throw new JsonSerializationException(
                        $"Item capability '{capability}' cannot be configured in JSON."
                    );
                }

                Capabilities |= capability;
            }

            if (
                (Capabilities.HasFlag(ItemCapabilities.Grabbable) && !mass.HasValue)
                || (mass.HasValue && (!float.IsFinite(mass.Value) || mass.Value <= 0f))
            )
            {
                throw new JsonSerializationException("Mobile items require a finite, positive mass.");
            }

            if (
                (Capabilities.HasFlag(ItemCapabilities.Breakable) && !breakThreshold.HasValue)
                || (breakThreshold.HasValue && (!float.IsFinite(breakThreshold.Value) || breakThreshold.Value < 0f))
            )
            {
                throw new JsonSerializationException("Breakable items require a finite, nonnegative breakThreshold.");
            }

            if (impactRules != null && Array.Exists(impactRules, rule => rule == null))
            {
                throw new JsonSerializationException("impactRules cannot contain null entries.");
            }

            ImpactRules = impactRules ?? Array.Empty<ImpactRule>();
            Mass = mass;
            BreakThreshold = breakThreshold;
            FreeParts = freeParts;
        }
    }
}
