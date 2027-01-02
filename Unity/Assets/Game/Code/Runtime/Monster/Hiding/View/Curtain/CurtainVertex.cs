namespace Project.Monster
{
    using System.Runtime.InteropServices;
    using Unity.Mathematics;

    [StructLayout(LayoutKind.Sequential)]
    internal struct CurtainVertex
    {
        internal float3 Position;
        internal float3 Normal;
        internal float4 Tangent;
        internal float2 Uv;
    }
}
