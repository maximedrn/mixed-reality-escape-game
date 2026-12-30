namespace Project.Monster
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Monster.Constants.MonsterNavigationConstants;

    /// <summary>
    /// A triangle graph in calibrated room coordinates. Unity only supplies the
    /// baked surface.
    /// </summary>
    public sealed class MonsterNavigation
    {
        private readonly List<Triangle> _triangles = new();

        private readonly List<Vector3> _centers = new();
        private readonly List<Vector3> _mainRegion = new();
        private readonly float[] _costs;
        private readonly int[] _previous;
        private readonly bool[] _closed;
        private readonly List<(int Node, float Priority)> _open = new();
        private readonly List<int> _corridor = new();
        private readonly List<(Vector3 Left, Vector3 Right)> _portals = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterNavigation"/>
        /// class.
        /// </summary>
        /// <param name="vertices">The vertex positions of the geometry.</param>
        /// <param name="indices">
        /// The indices defining the geometry&apos;s triangles.
        /// </param>
        public MonsterNavigation(Vector3[] vertices, int[] indices)
        {
            Dictionary<Vector3Int, int> welded =
                new Dictionary<Vector3Int, int>();
            Dictionary<(int, int), (int Triangle, Vector3 A, Vector3 B)> edges =
                new Dictionary<
                    (int, int),
                    (int Triangle, Vector3 A, Vector3 B)
                >();
            float triangleEpsilon = GameConfiguration.Float(
                SettingId.Monster_Navigation_TriangleEpsilon
            );
            float weldPrecision = GameConfiguration.Float(
                SettingId.Monster_Navigation_WeldPrecision
            );
            for (
                int i = 0;
                i + MonsterNavigationValue < indices.Length;
                i += LinksLinks
            )
            {
                Vector3 a = vertices[indices[i]],
                    b = vertices[indices[i + 1]],
                    c = vertices[indices[i + MonsterNavigationValue]];
                if (Mathf.Abs(Area(a, b, c)) < triangleEpsilon)
                {
                    continue;
                }

                int id = this._triangles.Count;
                Triangle triangle = new Triangle(a, b, c);
                this._triangles.Add(triangle);
                this._centers.Add(triangle.Center);
                AddEdge(a, b, id);
                AddEdge(b, c, id);
                AddEdge(c, a, id);
            }

            this._costs = new float[this.Count];
            this._previous = new int[this.Count];
            this._closed = new bool[this.Count];
            this.FindMainRegion();

            int Weld(Vector3 p)
            {
                Vector3Int key = Vector3Int.RoundToInt(p * weldPrecision);
                if (!welded.TryGetValue(key, out int id))
                {
                    id = welded.Count;
                    welded.Add(key, id);
                }

                return id;
            }

            void AddEdge(Vector3 a, Vector3 b, int id)
            {
                int x = Weld(a),
                    y = Weld(b);
                if (x == y)
                {
                    return;
                }

                (int, int) key = (Math.Min(x, y), Math.Max(x, y));
                if (
                    edges.TryGetValue(
                        key,
                        out (int Triangle, Vector3 A, Vector3 B) other
                    )
                )
                {
                    float distance = Vector3.Distance(
                        this._centers[id],
                        this._centers[other.Triangle]
                    );
                    this._triangles[id]
                        .Links.Add(new Link(other.Triangle, a, b, distance));
                    this._triangles[other.Triangle]
                        .Links.Add(new Link(id, other.A, other.B, distance));
                    edges.Remove(key);
                }
                else
                {
                    edges.Add(key, (id, a, b));
                }
            }
        }

        /// <summary>Gets the centers.</summary>
        public IReadOnlyList<Vector3> Centers => this._centers;

        /// <summary>Gets the main region.</summary>
        public IReadOnlyList<Vector3> MainRegion => this._mainRegion;

        /// <summary>Gets the count.</summary>
        public int Count => this._triangles.Count;

        /// <summary>Attempts to project.</summary>
        /// <param name="point">The point being evaluated.</param>
        /// <param name="tolerance">The tolerance.</param>
        /// <param name="projected">Receives the projected.</param>
        /// <returns>Whether the operation succeeded.</returns>
        public bool TryProject(
            Vector3 point,
            float tolerance,
            out Vector3 projected
        ) => this.FindTriangle(point, tolerance, out projected) >= 0;

        /// <summary>Attempts to path.</summary>
        /// <param name="start">The start.</param>
        /// <param name="destination">The destination of the operation.</param>
        /// <param name="waypoints">The waypoints.</param>
        /// <param name="tolerance">The tolerance.</param>
        /// <returns>Whether the operation succeeded.</returns>
        public bool TryPath(
            Vector3 start,
            Vector3 destination,
            List<Vector3> waypoints,
            float tolerance = TryPathValue
        )
        {
            waypoints.Clear();
            int from = this.FindTriangle(
                start,
                tolerance,
                out Vector3 startPoint
            );
            int to = this.FindTriangle(
                destination,
                tolerance,
                out Vector3 endPoint
            );
            if (from < 0 || to < 0)
            {
                return false;
            }

            if (from == to)
            {
                waypoints.Add(endPoint);
                return true;
            }

            Array.Fill(this._costs, float.PositiveInfinity);
            Array.Fill(this._previous, -1);
            Array.Clear(this._closed, 0, this._closed.Length);
            this._open.Clear();
            this._costs[from] = 0f;
            this.Push(from, this.Heuristic(from, to));
            while (this._open.Count != 0)
            {
                int current = this.Pop();
                if (this._closed[current])
                {
                    continue;
                }

                if (current == to)
                {
                    this._corridor.Clear();
                    for (int n = to; n >= 0; n = this._previous[n])
                    {
                        this._corridor.Add(n);
                    }

                    this._corridor.Reverse();
                    this.BuildWaypoints(startPoint, endPoint, waypoints);
                    return true;
                }

                this._closed[current] = true;
                this.RelaxNeighbors(to, current);
            }

            return false;
        }

        /// <summary>Computes same.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool Same(Vector3 a, Vector3 b) =>
            PlanarSquared(a - b)
            < GameConfiguration.Float(
                SettingId.Monster_Navigation_PointEpsilon
            );

        /// <summary>Computes planar squared.</summary>
        /// <param name="p">The p.</param>
        /// <returns>The resulting float.</returns>
        private static float PlanarSquared(Vector3 p) =>
            (p.x * p.x) + (p.z * p.z);

        /// <summary>Computes area.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <param name="c">The C input.</param>
        /// <returns>The resulting float.</returns>
        private static float Area(Vector3 a, Vector3 b, Vector3 c) =>
            ((c.x - a.x) * (b.z - a.z)) - ((b.x - a.x) * (c.z - a.z));

        /// <summary>Computes closest point.</summary>
        /// <param name="p">The p.</param>
        /// <param name="t">The interpolation parameter.</param>
        /// <returns>The resulting vector 3.</returns>
        private static Vector3 ClosestPoint(Vector3 p, Triangle t)
        {
            float area = Area(t.A, t.B, t.C);
            float u = Area(p, t.B, t.C) / area,
                v = Area(t.A, p, t.C) / area;
            float w = 1f - u - v;
            if (
                u
                    >= -GameConfiguration.Float(
                        SettingId.Monster_Navigation_ClosestPointEpsilon
                    )
                && v
                    >= -GameConfiguration.Float(
                        SettingId.Monster_Navigation_ClosestEdgeEpsilon
                    )
                && w
                    >= -GameConfiguration.Float(
                        SettingId.Monster_Navigation_ClosestVertexEpsilon
                    )
            )
            {
                return (t.A * u) + (t.B * v) + (t.C * w);
            }

            Vector3 a = Segment(p, t.A, t.B),
                b = Segment(p, t.B, t.C),
                c = Segment(p, t.C, t.A);
            float da = PlanarSquared(p - a),
                db = PlanarSquared(p - b),
                dc = PlanarSquared(p - c);
            return (da <= db && da <= dc) switch
            {
                true => a,
                false when db <= dc => b,
                false => c,
            };
        }

        /// <summary>Computes segment.</summary>
        /// <param name="p">The p.</param>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <returns>The resulting vector 3.</returns>
        private static Vector3 Segment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a,
                offset = p - a;
            float t =
                ((offset.x * delta.x) + (offset.z * delta.z))
                / Mathf.Max(
                    PlanarSquared(delta),
                    GameConfiguration.Float(
                        SettingId.Monster_Navigation_SegmentEpsilon
                    )
                );
            return Vector3.Lerp(a, b, Mathf.Clamp01(t));
        }

        /// <summary>Finds main region.</summary>
        private void FindMainRegion()
        {
            bool[] seen = new bool[this.Count];
            Queue<int> queue = new Queue<int>();
            List<Vector3> region = new List<Vector3>();
            float greatestArea = 0f;
            for (int i = 0; i < this.Count; i++)
            {
                if (seen[i])
                {
                    continue;
                }

                queue.Enqueue(i);
                seen[i] = true;
                region.Clear();
                float area = this.CollectRegion(queue, seen, region);

                if (area <= greatestArea)
                {
                    continue;
                }

                greatestArea = area;
                this._mainRegion.Clear();
                this._mainRegion.AddRange(region);
            }
        }

        /// <summary>Collects region.</summary>
        /// <param name="queue">The queue.</param>
        /// <param name="seen">The seen.</param>
        /// <param name="region">The region.</param>
        /// <returns>The resulting float.</returns>
        private float CollectRegion(
            Queue<int> queue,
            bool[] seen,
            List<Vector3> region
        )
        {
            float area = 0f;
            while (queue.Count > 0)
            {
                int node = queue.Dequeue();
                Triangle triangle = this._triangles[node];
                region.Add(triangle.Center);
                area += Mathf.Abs(Area(triangle.A, triangle.B, triangle.C));
                foreach (Link link in triangle.Links)
                {
                    if (seen[link.Neighbor])
                    {
                        continue;
                    }

                    seen[link.Neighbor] = true;
                    queue.Enqueue(link.Neighbor);
                }
            }

            return area;
        }

        /// <summary>Finds triangle.</summary>
        /// <param name="point">The point being evaluated.</param>
        /// <param name="tolerance">The tolerance.</param>
        /// <param name="projected">Receives the projected.</param>
        /// <returns>The resulting int.</returns>
        private int FindTriangle(
            Vector3 point,
            float tolerance,
            out Vector3 projected
        )
        {
            projected = default;
            int best = -1;
            float distance = tolerance * tolerance;
            for (int i = 0; i < this.Count; i++)
            {
                Triangle t = this._triangles[i];
                Vector3 p = ClosestPoint(point, t);
                float d = PlanarSquared(point - p);
                if (d > distance)
                {
                    continue;
                }

                best = i;
                distance = d;
                projected = p;
                if (
                    d
                    < GameConfiguration.Float(
                        SettingId.Monster_Navigation_ContainsEpsilon
                    )
                )
                {
                    break;
                }
            }

            return best;
        }

        /// <summary>Computes heuristic.</summary>
        /// <param name="from">The from.</param>
        /// <param name="to">The to.</param>
        /// <returns>The resulting float.</returns>
        private float Heuristic(int from, int to) =>
            Vector3.Distance(this._centers[from], this._centers[to]);

        /// <summary>Pushes.</summary>
        /// <param name="node">The node.</param>
        /// <param name="priority">The priority.</param>
        private void Push(int node, float priority)
        {
            int index = this._open.Count;
            this._open.Add((node, priority));
            while (index > 0)
            {
                int parent = (index - 1) / HeapBranchingFactor;
                if (this._open[parent].Priority <= priority)
                {
                    break;
                }

                this._open[index] = this._open[parent];
                index = parent;
            }

            this._open[index] = (node, priority);
        }

        /// <summary>Pops.</summary>
        /// <returns>The resulting int.</returns>
        private int Pop()
        {
            int node = this._open[0].Node;
            (int Node, float Priority) tail = this._open[^1];
            this._open.RemoveAt(this._open.Count - 1);
            if (this._open.Count == 0)
            {
                return node;
            }

            int index = 0;
            while ((index * HeapBranchingFactor) + 1 < this._open.Count)
            {
                int child = (index * HeapBranchingFactor) + 1;
                if (
                    child + 1 < this._open.Count
                    && this._open[child + 1].Priority
                        < this._open[child].Priority
                )
                {
                    child++;
                }

                if (tail.Priority <= this._open[child].Priority)
                {
                    break;
                }

                this._open[index] = this._open[child];
                index = child;
            }

            this._open[index] = tail;
            return node;
        }

        // Funnel through the ordered shared edges, confined to the A* corridor.

        /// <summary>Builds waypoints.</summary>
        /// <param name="start">The start.</param>
        /// <param name="end">The end.</param>
        /// <param name="result">The result.</param>
        private void BuildWaypoints(
            Vector3 start,
            Vector3 end,
            List<Vector3> result
        )
        {
            this._portals.Clear();
            this._portals.Add((start, start));
            this.BuildPortals();

            this._portals.Add((end, end));
            Vector3 apex = start,
                left = start,
                right = start;
            int leftIndex = 0,
                rightIndex = 0;
            int portalIndex = 1;
            this.PullFunnel(
                result,
                apex,
                left,
                right,
                leftIndex,
                rightIndex,
                portalIndex
            );

            if (result.Count == 0 || !Same(result[^1], end))
            {
                result.Add(end);
            }
        }

        /// <summary>
        /// Updates the A-star open set from the current triangle's links.
        /// </summary>
        /// <param name="to">The to.</param>
        /// <param name="current">The current.</param>
        private void RelaxNeighbors(int to, int current)
        {
            foreach (Link link in this._triangles[current].Links)
            {
                int next = link.Neighbor;
                if (this._closed[next])
                {
                    continue;
                }

                float nextCost = this._costs[current] + link.Distance;
                if (nextCost >= this._costs[next])
                {
                    continue;
                }

                this._costs[next] = nextCost;
                this._previous[next] = current;
                this.Push(next, nextCost + this.Heuristic(next, to));
            }
        }

        /// <summary>
        /// Builds the corridor portals from adjacent navigation triangles.
        /// </summary>
        private void BuildPortals()
        {
            for (int i = 0; i < this._corridor.Count - 1; i++)
            {
                int from = this._corridor[i],
                    to = this._corridor[i + 1];
                foreach (Link link in this._triangles[from].Links)
                {
                    if (link.Neighbor != to)
                    {
                        continue;
                    }

                    Vector3 middle =
                        (link.A + link.B)
                        * GameConfiguration.Float(
                            SettingId.Monster_Navigation_PortalMidpoint
                        );
                    bool aLeft =
                        Area(
                            middle,
                            middle + this._centers[to] - this._centers[from],
                            link.A
                        ) < 0f;
                    this._portals.Add(
                        aLeft ? (link.A, link.B) : (link.B, link.A)
                    );
                    break;
                }
            }
        }

        /// <summary>
        /// Applies the funnel algorithm to produce path corners.
        /// </summary>
        /// <param name="result">The result.</param>
        /// <param name="apex">The apex.</param>
        /// <param name="left">The left.</param>
        /// <param name="right">The right.</param>
        /// <param name="leftIndex">The left index.</param>
        /// <param name="rightIndex">The right index.</param>
        /// <param name="portalIndex">The portal index.</param>
        private void PullFunnel(
            List<Vector3> result,
            Vector3 apex,
            Vector3 left,
            Vector3 right,
            int leftIndex,
            int rightIndex,
            int portalIndex
        )
        {
            int apexIndex = 0;
            while (portalIndex < this._portals.Count)
            {
                (Vector3 Left, Vector3 Right) portal = this._portals[
                    portalIndex
                ];
                if (Area(apex, right, portal.Right) <= 0f)
                {
                    if (
                        Same(apex, right)
                        || Area(apex, left, portal.Right) > 0f
                    )
                    {
                        right = portal.Right;
                        rightIndex = portalIndex;
                    }
                    else
                    {
                        result.Add(left);
                        apex = left;
                        apexIndex = leftIndex;
                        left = right = apex;
                        leftIndex = rightIndex = apexIndex;
                        portalIndex = apexIndex + 1;
                        continue;
                    }
                }

                if (Area(apex, left, portal.Left) >= 0f)
                {
                    if (Same(apex, left) || Area(apex, right, portal.Left) < 0f)
                    {
                        left = portal.Left;
                        leftIndex = portalIndex;
                    }
                    else
                    {
                        result.Add(right);
                        apex = right;
                        apexIndex = rightIndex;
                        left = right = apex;
                        leftIndex = rightIndex = apexIndex;
                        portalIndex = apexIndex;
                    }
                }

                portalIndex++;
            }
        }

        /// <summary>Represents link data.</summary>
        private readonly struct Link
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Link"/> struct.
            /// </summary>
            /// <param name="neighbor">The neighbor.</param>
            /// <param name="a">The A input.</param>
            /// <param name="b">The B input.</param>
            /// <param name="distance">
            /// Fixed cost between the triangle centers.
            /// </param>
            public Link(int neighbor, Vector3 a, Vector3 b, float distance)
            {
                this.Neighbor = neighbor;
                this.Distance = distance;
                this.A = a;
                this.B = b;
            }

            /// <summary>Gets the neighbor.</summary>
            public int Neighbor { get; }

            /// <summary>
            /// Gets the precomputed cost of crossing this link.
            /// </summary>
            public float Distance { get; }

            /// <summary>Gets the a.</summary>
            public Vector3 A { get; }

            /// <summary>Gets the b.</summary>
            public Vector3 B { get; }
        }

        /// <summary>Manages triangle data and behavior.</summary>
        private sealed class Triangle
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Triangle"/> class.
            /// </summary>
            /// <param name="a">The A input.</param>
            /// <param name="b">The B input.</param>
            /// <param name="c">The C input.</param>
            public Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                this.A = a;
                this.B = b;
                this.C = c;
                this.Center = (a + b + c) / UnitConstants.IndicesPerTriangle;
            }

            /// <summary>Gets the a.</summary>
            public Vector3 A { get; }

            /// <summary>Gets the b.</summary>
            public Vector3 B { get; }

            /// <summary>Gets the c.</summary>
            public Vector3 C { get; }

            /// <summary>Gets the center.</summary>
            public Vector3 Center { get; }

            /// <summary>Gets the links.</summary>
            public List<Link> Links { get; } = new(LinksLinks);
        }
    }
}
