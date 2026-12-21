using System;

namespace RoomGeneration.Items
{
    [Flags]
    public enum ItemCapabilities
    {
        None = 0,
        Grabbable = 1 << 0,
        Manipulable = 1 << 1,
        Activatable = 1 << 2,
        Breakable = 1 << 3,
    }
}
