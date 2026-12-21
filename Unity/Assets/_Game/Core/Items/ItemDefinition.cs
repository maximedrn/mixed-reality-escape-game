using Newtonsoft.Json;

namespace RoomGeneration.Items
{
    public sealed class ItemDefinition
    {
        [JsonIgnore]
        public string Id { get; internal set; }

        [JsonIgnore]
        public ItemCapabilities Capabilities { get; }

        [JsonConstructor]
        internal ItemDefinition([JsonProperty("capabilities")] ItemCapabilities[] capabilities)
        {
            foreach (ItemCapabilities capability in capabilities ?? System.Array.Empty<ItemCapabilities>())
            {
                if (capability is not (ItemCapabilities.Grabbable or ItemCapabilities.Breakable))
                {
                    throw new JsonSerializationException(
                        $"Item capability '{capability}' cannot be configured in JSON."
                    );
                }

                Capabilities |= capability;
            }
        }
    }
}
