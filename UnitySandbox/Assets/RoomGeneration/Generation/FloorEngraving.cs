using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal sealed class FloorEngraving
    {
        private const float Epsilon = Database.Geometry.Epsilon;
        private const float MinimumArea = Epsilon * Epsilon;
        private readonly List<GrooveStrip> strips = new();
        public bool HasGrooves => strips.Count > 0;

        public FloorEngraving(float smallSpan)
        {
            if (Database.Floor.Sigil)
            {
                float radius = smallSpan * Database.Floor.SigilRadiusFraction;
                float inner = radius * Database.Floor.InnerRingFraction;
                float width = Mathf.Min(Database.Floor.GrooveWidth, (radius - inner) * 0.5f);
                if (width <= Epsilon) return;
                Ring(radius, Database.Floor.CircleSegments, 1f);
                Ring(inner, Database.Floor.CircleSegments, 1f);
                Ring(inner, 3, 1f);
                Ring(inner, 3, -1f);
                for (int i = 0; i < Database.Floor.RadialSegments; i++)
                {
                    Vector2 radial = Polar(i, Database.Floor.RadialSegments);
                    Stroke(new[] { radial * inner, radial * radius }, closed: false, width);
                }

                void Ring(float r, int count, float sign)
                {
                    var points = new Vector2[count];
                    for (int i = 0; i < count; i++) points[i] = Polar(i, count) * (r * sign);
                    Stroke(points, closed: true, width);
                }
            }
        }

        private void Stroke(Vector2[] points, bool closed, float width)
        {
            int count = points.Length;
            var miters = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 incoming = Normal(points[closed ? (i + count - 1) % count : Mathf.Max(0, i - 1)], points[i]);
                Vector2 outgoing = Normal(points[i], points[closed ? (i + 1) % count : Mathf.Min(count - 1, i + 1)]);
                if (incoming == Vector2.zero) incoming = outgoing;
                if (outgoing == Vector2.zero) outgoing = incoming;
                miters[i] = (incoming + outgoing) / (1f + Vector2.Dot(incoming, outgoing));
            }

            float outer = width * 0.5f;
            float bevel = Mathf.Clamp(Database.Floor.GrooveBevel, Epsilon,
                outer * Database.Floor.GrooveBevelWidthLimit);
            float inner = outer - bevel;
            float depth = Database.Floor.GrooveDepth;
            for (int i = 0; i < (closed ? count : count - 1); i++)
            {
                int next = (i + 1) % count;
                Vector2 normal = Normal(points[i], points[next]);
                Vector2 slope = normal * (depth / bevel);
                float origin = Vector2.Dot(points[i], slope);
                // Three planar strips form the two sides and the flat bottom of a groove.
                Add(-outer, -inner, slope, outer * depth / bevel - origin);
                Add(-inner, inner, Vector2.zero, depth);
                Add(inner, outer, -slope, outer * depth / bevel + origin);

                void Add(float from, float to, Vector2 gradient, float constant)
                {
                    var footprint = new List<Vector3>
                    {
                        points[i] + miters[i] * from, points[next] + miters[next] * from,
                        points[next] + miters[next] * to, points[i] + miters[i] * to
                    };
                    strips.Add(new GrooveStrip(footprint, new Vector3(gradient.x, gradient.y, constant)));
                }
            }
        }

        public bool Intersects(Rect bounds)
        {
            foreach (GrooveStrip strip in strips)
                if (bounds.Overlaps(strip.Bounds)) return true;
            return false;
        }

        public void Emit(MeshBuilder mesh, Rect bounds, float height, Color stone, float thickness = 0f)
        {
            List<Vector3> surface = Polygon.Rectangle(bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax);
            var patches = new List<GrooveStrip> { new(surface, Vector3.zero) };
            foreach (GrooveStrip strip in strips)
            {
                if (!bounds.Overlaps(strip.Bounds)) continue;
                // Process only existing patches. Pieces from this cut already have the correct depth.
                for (int i = patches.Count - 1; i >= 0; i--)
                {
                    GrooveStrip patch = patches[i];
                    if (!patch.Bounds.Overlaps(strip.Bounds)) continue;
                    List<Vector3> inside = Polygon.Intersect(patch.Points, strip.Points);
                    if (Polygon.Area(inside) <= MinimumArea) continue;

                    Vector3 delta = strip.Depth - patch.Depth;
                    float difference = float.NegativeInfinity;
                    foreach (Vector3 point in inside) difference = Mathf.Max(difference, DepthAt(delta, point));
                    if (difference <= Epsilon) continue;

                    patches.RemoveAt(i);
                    List<Vector3> uncut = patch.Points;
                    for (int j = 0; j < strip.Points.Count; j++)
                    {
                        Vector3 a = strip.Points[j];
                        Vector2 outward = -Polygon.LeftNormal(a, strip.Points[(j + 1) % strip.Points.Count]);
                        float limit = Vector2.Dot(a, outward);
                        Add(Polygon.Clip(uncut, -outward, -limit), patch.Depth);
                        uncut = Polygon.Clip(uncut, outward, limit);
                    }

                    // Keep the deeper profile at crossings, with a single surface at every point.
                    Vector2 gradient = delta;
                    if (gradient.sqrMagnitude <= MinimumArea)
                        Add(inside, strip.Depth);
                    else
                    {
                        Add(Polygon.Clip(inside, gradient, -delta.z), patch.Depth);
                        Add(Polygon.Clip(inside, -gradient, delta.z), strip.Depth);
                    }
                }
            }

            foreach (GrooveStrip patch in patches)
            {
                float totalDepth = 0f;
                foreach (Vector3 point in patch.Points) totalDepth += DepthAt(patch.Depth, point);
                float average = totalDepth / patch.Points.Count;
                float shade = Mathf.Clamp01(average / Mathf.Max(Epsilon, Database.Floor.GrooveDepth))
                    * Database.Floor.GrooveTint;
                Color color = Color.Lerp(stone, Database.Materials.Sigil, shade);
                mesh.Face(patch.Points, WorldPoint, color, reverse: true);
                if (thickness <= 0f) continue;
                for (int i = 0; i < patch.Points.Count; i++)
                {
                    Vector3 a = patch.Points[i];
                    Vector3 b = patch.Points[(i + 1) % patch.Points.Count];
                    if (!OnEdge(a.x, b.x, bounds.xMin) && !OnEdge(a.x, b.x, bounds.xMax) &&
                        !OnEdge(a.y, b.y, bounds.yMin) && !OnEdge(a.y, b.y, bounds.yMax)) continue;
                    Vector3 topA = WorldPoint(a);
                    Vector3 topB = WorldPoint(b);
                    mesh.Quad(topA + Vector3.down * thickness, topA, topB, topB + Vector3.down * thickness, color);
                }

                Vector3 WorldPoint(Vector3 p)
                {
                    float depth = Mathf.Clamp(DepthAt(patch.Depth, p), 0f, Database.Floor.GrooveDepth);
                    return new Vector3(p.x, height - depth, p.y);
                }
            }

            void Add(List<Vector3> points, Vector3 depth)
            {
                if (Polygon.Area(points) > MinimumArea) patches.Add(new GrooveStrip(points, depth));
            }
        }

        private static bool OnEdge(float a, float b, float edge) =>
            Mathf.Abs(a - edge) <= Epsilon && Mathf.Abs(b - edge) <= Epsilon;

        private static float DepthAt(Vector3 plane, Vector3 point) => plane.x * point.x + plane.y * point.y + plane.z;

        private static Vector2 Normal(Vector2 start, Vector2 end) => new Vector2(start.y - end.y, end.x - start.x).normalized;

        private static Vector2 Polar(int i, int count)
        {
            float angle = 2f * Mathf.PI * i / count;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private readonly struct GrooveStrip
        {
            public readonly List<Vector3> Points;
            public readonly Vector3 Depth;
            public readonly Rect Bounds;

            public GrooveStrip(List<Vector3> points, Vector3 depth)
            {
                Points = points;
                Depth = depth;
                Bounds = Polygon.Bounds(points);
            }
        }
    }
}
