using System.Collections.Generic;
using UnityEngine;
using Settings = RoomGeneration.Database.Floor;

namespace RoomGeneration.Architecture.Structure
{
    internal static class Floor
    {
        public static Mesh Create(List<List<Vector3>> panels, Rect bounds)
        {
            int columns = Mathf.CeilToInt(bounds.width / Settings.TileWidth);
            int rows = Mathf.CeilToInt(bounds.height / Settings.TileDepth);

            float width = bounds.width / columns;
            float depth = bounds.height / rows;

            float gap = Mathf.Min(Settings.Joint, Mathf.Min(width, depth) * 0.5f) * 0.5f;

            Vector3 recess = Vector3.back * Settings.Relief;

            PlaneMesh mesh = new PlaneMesh();

            for (int row = 0; row < rows; row++)
            {
                for (int column = -(row % 2); column < columns; column++)
                {
                    float x = bounds.xMin + ((column + ((row % 2) * 0.5f)) * width);
                    float y = bounds.yMin + (row * depth);

                    List<Vector3> tile = Polygon.Rectangle(x + gap, y + gap, x + width - gap, y + depth - gap);

                    foreach (List<Vector3> panel in panels)
                    {
                        List<Vector3> top = Polygon.Intersect(tile, panel);
                        if (Polygon.Area(top) <= Polygon.Epsilon)
                        {
                            continue;
                        }

                        mesh.AddFace(top);
                        for (int i = 0; i < top.Count; i++)
                        {
                            Vector3 a = top[i],
                                b = top[(i + 1) % top.Count];
                            mesh.AddFace(new[] { a + recess, b + recess, b, a });
                        }
                    }
                }
            }
            return mesh.Build("Floor tiles");
        }
    }
}
