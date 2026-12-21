using System.Runtime.Serialization;
using RoomGeneration.Items;

namespace RoomGeneration.Objects
{
    internal sealed class ObjectDefinition
    {
        public string Id { get; set; }
        public string[] Models { get; set; }
        public string FurnitureType { get; set; }
        public PlacementDefinition Placement { get; set; }
        public ItemDefinition Item { get; set; }
    }

    internal sealed class PlacementDefinition
    {
        public PlacementMode[] Modes { get; set; }
        public float Weight { get; set; } = 1f;
        public int MaxCount { get; set; } = 1;
        public bool ProvidesSurface { get; set; }
        public bool WarmLight { get; set; }
    }

    internal enum PlacementMode
    {
        [EnumMember(Value = "on_floor")]
        Floor,

        [EnumMember(Value = "against_wall")]
        AgainstWall,

        [EnumMember(Value = "on_wall")]
        OnWall,

        [EnumMember(Value = "on_surface")]
        Surface,
    }
}
