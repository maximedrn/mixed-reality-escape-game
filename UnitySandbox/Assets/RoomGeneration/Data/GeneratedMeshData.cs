using UnityEngine;

namespace RoomGeneration
{
    public sealed class GeneratedMeshData
    {
        public string Name;
        public string Group;
        public Vector3[] Vertices;
        public int[] Triangles;
        public Color[] Colors;
        public string Finish;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public MeshCollision Collision;
        public Vector3 BoxSize;
    }

    public enum MeshCollision { None, Surface, FloorBox }
}
