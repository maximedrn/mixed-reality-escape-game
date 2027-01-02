namespace Project.Monster
{
    using UnityEngine;
    using static CurtainSimulationProfile;
    using static HidingGeometry;

    /// <summary>Forged rail, finials and suspension rings.</summary>
    internal sealed class CurtainHardware : System.IDisposable
    {
        private const int RingSides = 12;
        private const int WireSides = 6;
        private const float WireRadius = .006f;
        private const float RingRadius = .035f;
        private const float CollarRadius = .039f;
        private const float CollarWidth = .032f;
        private const float FinialRadius = .049f;
        private const float FinialWidth = .073f;
        private static readonly Quaternion Across = Quaternion.Euler(0, 0, 90);

        private readonly Transform[] _rings = new Transform[RingCount];
        private readonly Mesh _ringMesh;

        internal CurtainHardware(
            Transform root,
            Material iron,
            CurtainCloth cloth
        )
        {
            Rod(root, iron, 0f, CurtainWidth + RailOverhang, RailRadius);
            float end = (CurtainWidth + RailOverhang) * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Rod(root, iron, side * end, CollarWidth, CollarRadius);
                Primitive(
                    root,
                    PrimitiveType.Sphere,
                    iron,
                    new Vector3(side * end, CurtainHeight, 0f),
                    new Vector3(FinialWidth, FinialRadius, FinialRadius) * 2f,
                    Quaternion.identity
                );
            }

            this._ringMesh = BuildRing();
            for (int i = 0; i < this._rings.Length; i++)
            {
                Transform node = Node(root, nameof(CurtainHardware), default);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh =
                    this._ringMesh;
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                    iron;
                this._rings[i] = node;
            }

            this.UpdateRings(cloth);
        }

        internal void UpdateRings(CurtainCloth cloth)
        {
            for (int i = 0; i < this._rings.Length; i++)
            {
                this._rings[i].localPosition = new Vector3(
                    cloth.RingX(i),
                    CurtainHeight,
                    0f
                );
            }
        }

        public void Dispose() => Object.Destroy(this._ringMesh);

        private static void Rod(
            Transform root,
            Material iron,
            float x,
            float length,
            float radius
        ) =>
            Primitive(
                root,
                PrimitiveType.Cylinder,
                iron,
                new Vector3(x, CurtainHeight, 0f),
                new Vector3(radius * 2f, length * .5f, radius * 2f),
                Across
            );

        private static Mesh BuildRing()
        {
            const int Stride = WireSides + 1;
            var vertices = new Vector3[(RingSides + 1) * Stride];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[RingSides * WireSides * 6];
            int triangle = 0;
            for (int ring = 0; ring <= RingSides; ring++)
            {
                float u = (float)ring / RingSides;
                float radial = u * Mathf.PI * 2f;
                Vector3 outward = new(0f, Mathf.Cos(radial), Mathf.Sin(radial));
                for (int wire = 0; wire <= WireSides; wire++)
                {
                    float v = (float)wire / WireSides;
                    float angle = v * Mathf.PI * 2f;
                    int index = ring * Stride + wire;
                    Vector3 normal =
                        Vector3.right * Mathf.Sin(angle)
                        + outward * Mathf.Cos(angle);
                    vertices[index] =
                        outward * RingRadius + normal * WireRadius;
                    normals[index] = normal;
                    uv[index] = new Vector2(u, v);
                    if (ring == RingSides || wire == WireSides)
                    {
                        continue;
                    }

                    triangles[triangle++] = index;
                    triangles[triangle++] = index + Stride;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + Stride;
                    triangles[triangle++] = index + Stride + 1;
                }
            }

            var mesh = new Mesh
            {
                name = nameof(CurtainHardware),
                vertices = vertices,
                normals = normals,
                uv = uv,
                triangles = triangles,
            };
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
