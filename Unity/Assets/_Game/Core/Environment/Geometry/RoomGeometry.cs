using System.Collections.Generic;
using RoomGeneration.Architecture.Furniture;
using UnityEngine;

namespace RoomGeneration
{
    // All poses are relative to the generated room root, in meters.
    public sealed class RoomGeometry
    {
        public readonly List<PlaneGeometry> Floors = new();
        public readonly List<PlaneGeometry> Ceilings = new();
        public readonly List<WallGeometry> Walls = new();
        public readonly List<FurnitureVolume> Furniture = new();
        public Vector3 Spawn;
    }

    public readonly struct FurnitureVolume
    {
        public readonly string Name;
        public readonly FurnitureType Type;
        public readonly Pose Frame;
        public readonly Vector3 Size;

        // The frame is at the center of the oriented volume, in room coordinates.
        public FurnitureVolume(string name, FurnitureType type, Pose frame, Vector3 size)
        {
            Name = name;
            Type = type;
            Frame = frame;
            Size = size;
        }
    }

    public sealed class PlaneGeometry
    {
        public readonly string Name;
        public readonly Pose Frame;
        public readonly Rect Rect;
        public readonly Vector2[] Boundary;

        public PlaneGeometry(string name, Pose frame, Rect rect, Vector2[] boundary)
        {
            Name = name;
            Frame = frame;
            Rect = rect;
            Boundary = boundary;
        }

        public Vector3 ToRoom(Vector3 point) => Frame.position + (Frame.rotation * point);

        public Vector3 ToLocal(Vector3 point) => Quaternion.Inverse(Frame.rotation) * (point - Frame.position);

        public static PlaneGeometry Rectangle(string name, Pose frame, Rect rect)
        {
            return new PlaneGeometry(
                name,
                frame,
                rect,
                new[] { rect.min, new Vector2(rect.xMax, rect.yMin), rect.max, new Vector2(rect.xMin, rect.yMax) }
            );
        }
    }

    public sealed class WallGeometry
    {
        public readonly PlaneGeometry Surface;
        public readonly List<PlaneGeometry> Doors = new();

        public WallGeometry(PlaneGeometry surface) => Surface = surface;
    }
}
