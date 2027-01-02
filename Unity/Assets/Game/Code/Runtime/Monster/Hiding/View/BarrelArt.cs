namespace Project.Monster
{
    using System.Collections.Generic;
    using UnityEngine;
    using static HidingGeometry;

    /// <summary>Hollow timber staves and iron bands with fixed shell colliders.</summary>
    internal sealed class BarrelArt
    {
        private const float HandleSpan = .26f;
        private const float HandleDepth = .35f;
        private const float HandleHeight = .053f;
        private const float BandProtrusion = .017f;
        private const float BellyHeight = .53f;
        private const float LowerBand = .24f;
        private const float UpperBand = .78f;
        private const int SurfaceCorners = 4;
        private static readonly float[] _profile =
        {
            0f,
            LowerBand,
            BellyHeight,
            UpperBand,
            1f,
        };
        private readonly Mesh _staves;
        private readonly Mesh _bands;

        internal BarrelArt(
            Transform shell,
            Transform lid,
            Material wood,
            Material iron
        )
        {
            this._staves = BuildStaves();
            this._bands = BuildBands();
            Render(shell, this._staves, wood);
            Render(
                Node(shell, nameof(BuildBands), Vector3.zero),
                this._bands,
                iron
            );
            Primitive(
                shell,
                PrimitiveType.Cylinder,
                wood,
                Vector3.up * BarrelFoot,
                new Vector3(
                    BarrelRadius * 2f * BottomRadiusFactor,
                    BarrelFoot,
                    BarrelRadius * 2f * BottomRadiusFactor
                ),
                Quaternion.identity
            );
            Transform lidDisk = Primitive(
                lid,
                PrimitiveType.Cylinder,
                wood,
                Vector3.forward * BarrelRadius,
                new Vector3(
                    BarrelRadius * 2f,
                    BarrelLidThickness * .5f,
                    BarrelRadius * 2f
                ),
                Quaternion.identity
            );
            Transform plate = Primitive(
                lid,
                PrimitiveType.Cube,
                iron,
                new Vector3(0f, HandleHeight, BarrelRadius + HandleDepth),
                new Vector3(HandleSpan, BarrelLidThickness, BarrelWall),
                Quaternion.identity
            );
            plate.name = nameof(MonsterOpening);
            MeshCollider lidCollider =
                lidDisk.gameObject.AddComponent<MeshCollider>();
            lidCollider.sharedMesh = lidDisk
                .GetComponent<MeshFilter>()
                .sharedMesh;
            lidCollider.convex = true;
            BuildColliders(shell);
        }

        private static void Render(Transform node, Mesh mesh, Material material)
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                material;
        }

        private static Mesh BuildStaves()
        {
            List<Vector3> vertices = new();
            List<Vector2> uv = new();
            List<int> indices = new();
            for (int i = 0; i < BarrelStaves; i++)
            {
                float a = Turn(i + StaveGapFraction, BarrelStaves);
                float b = Turn(i + 1f - StaveGapFraction, BarrelStaves);
                for (int j = 0; j + 1 < _profile.Length; j++)
                {
                    float y = _profile[j];
                    float top = _profile[j + 1];
                    Vector3 a0 = Point(a, Radius(y), y);
                    Vector3 b0 = Point(b, Radius(y), y);
                    Vector3 a1 = Point(a, Radius(top), top);
                    Vector3 b1 = Point(b, Radius(top), top);
                    Vector3 ai0 = Point(a, Radius(y) - BarrelWall, y);
                    Vector3 bi0 = Point(b, Radius(y) - BarrelWall, y);
                    Vector3 ai1 = Point(a, Radius(top) - BarrelWall, top);
                    Vector3 bi1 = Point(b, Radius(top) - BarrelWall, top);
                    Quad(vertices, uv, indices, a0, a1, b1, b0, y, top);
                    Quad(vertices, uv, indices, bi0, bi1, ai1, ai0, y, top);
                    Quad(vertices, uv, indices, ai0, ai1, a1, a0, y, top);
                    Quad(vertices, uv, indices, b0, b1, bi1, bi0, y, top);
                    if (j + 2 == _profile.Length)
                    {
                        Quad(vertices, uv, indices, a1, ai1, bi1, b1, 0f, 1f);
                    }
                }
            }

            return MeshFrom(vertices, uv, indices, nameof(BuildStaves));
        }

        private static Mesh BuildBands()
        {
            List<Vector3> vertices = new();
            List<Vector2> uv = new();
            List<int> indices = new();
            foreach (float y in new[] { LowerBand, UpperBand })
            {
                float top = y + BarrelBandWidth / BarrelRim;
                float r = Radius(y) + BandProtrusion;
                for (int i = 0; i < BarrelStaves; i++)
                {
                    float a = Turn(i, BarrelStaves);
                    float b = Turn(i + 1, BarrelStaves);
                    Quad(
                        vertices,
                        uv,
                        indices,
                        Point(a, r, y),
                        Point(a, r, top),
                        Point(b, r, top),
                        Point(b, r, y),
                        0f,
                        1f
                    );
                    Quad(
                        vertices,
                        uv,
                        indices,
                        Point(a, r, top),
                        Point(a, Radius(top) - BarrelWall * .25f, top),
                        Point(b, Radius(top) - BarrelWall * .25f, top),
                        Point(b, r, top),
                        0f,
                        1f
                    );
                }
            }

            return MeshFrom(vertices, uv, indices, nameof(BuildBands));
        }

        private static float Turn(float index, int sides) =>
            index / sides * Mathf.PI * 2f;

        private static Vector3 Point(float angle, float radius, float height) =>
            new(
                radius * Mathf.Sin(angle),
                height * BarrelRim,
                radius * Mathf.Cos(angle)
            );

        private static float Radius(float height) =>
            BarrelRadius
            * (
                height < BellyHeight
                    ? Mathf.Lerp(BottomRadiusFactor, 1f, height / BellyHeight)
                    : Mathf.Lerp(
                        1f,
                        RimRadiusFactor,
                        Mathf.InverseLerp(BellyHeight, 1f, height)
                    )
            );

        private static void BuildColliders(Transform shell)
        {
            float diameter = BarrelRadius * 2f;
            float chord = diameter * Mathf.Sin(Mathf.PI / BarrelColliders);
            for (int i = 0; i < BarrelColliders; i++)
            {
                float angle = Turn(i, BarrelColliders);
                Vector3 center = Point(
                    angle,
                    BarrelRadius - BarrelWall * .5f,
                    .5f
                );
                Transform stave = Node(shell, nameof(BoxCollider), center);
                stave.localRotation = Quaternion.Euler(
                    0f,
                    angle * Mathf.Rad2Deg,
                    0f
                );
                stave.gameObject.AddComponent<BoxCollider>().size = new Vector3(
                    chord,
                    BarrelRim,
                    BarrelWall * 1.5f
                );
            }
        }

        private static void Quad(
            List<Vector3> vertices,
            List<Vector2> uv,
            List<int> indices,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d,
            float low,
            float high
        )
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            uv.Add(new Vector2(0f, low));
            uv.Add(new Vector2(0f, high));
            uv.Add(new Vector2(1f, high));
            uv.Add(new Vector2(1f, low));
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 1);
            indices.Add(start);
            indices.Add(start + SurfaceCorners - 1);
            indices.Add(start + 2);
        }

        private static Mesh MeshFrom(
            List<Vector3> vertices,
            List<Vector2> uv,
            List<int> indices,
            string name
        )
        {
            Mesh mesh = new() { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        internal void Dispose()
        {
            Object.Destroy(this._staves);
            Object.Destroy(this._bands);
        }
    }
}
