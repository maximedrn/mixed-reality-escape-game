namespace Project.Interface
{
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>A floor ring and the transparent volume above it.</summary>
    internal sealed class RoomReturnMarker : System.IDisposable
    {
        private const int Segments = 48;
        private const float RingWidth = .09f;
        private const float AboveFloor = .017f;
        private const string MaterialPath = "Effects/ReturnZone";
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int DepthId = Shader.PropertyToID("_DepthTest");
        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly Material _ring;
        private readonly Material _cylinder;

        internal RoomReturnMarker(Transform room)
        {
            this._root = new GameObject(nameof(RoomReturnMarker));
            this._root.transform.SetParent(room, false);
            this._mesh = BuildMesh();
            this._root.AddComponent<MeshFilter>().sharedMesh = this._mesh;
            MeshRenderer renderer = this._root.AddComponent<MeshRenderer>();
            Material template = Resources.Load<Material>(MaterialPath);
            this._ring = new Material(template);
            this._ring.SetColor(ColorId, new Color(1f, 1f, 1f, .84f));
            this._ring.SetInt(DepthId, (int)CompareFunction.Always);
            this._cylinder = new Material(template);
            this._cylinder.SetColor(ColorId, new Color(1f, 1f, 1f, .09f));
            this._cylinder.SetInt(DepthId, (int)CompareFunction.Always);
            renderer.sharedMaterials = new[] { this._ring, this._cylinder };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        internal void Show(Vector3 center, float radius, float height)
        {
            this._root.transform.position = center + Vector3.up * AboveFloor;
            this._root.transform.localScale = new Vector3(
                radius,
                height,
                radius
            );
            this._root.SetActive(true);
        }

        internal void Hide() => this._root.SetActive(false);

        private static Mesh BuildMesh()
        {
            const int StripVertices = (Segments + 1) * 2;
            var points = new Vector3[StripVertices * 2];
            var uv = new Vector2[points.Length];
            var ring = new int[Segments * 6];
            var column = new int[ring.Length];
            for (int i = 0; i <= Segments; i++)
            {
                float u = (float)i / Segments;
                float angle = u * Mathf.PI * 2f;
                Vector3 edge = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                int j = i * 2;
                points[j] = edge * (1f - RingWidth);
                points[j + 1] = edge * (1f + RingWidth);
                points[j + StripVertices] = edge;
                points[j + StripVertices + 1] = edge + Vector3.up;
                uv[j] = uv[j + StripVertices] = new Vector2(u, 0f);
                uv[j + 1] = uv[j + StripVertices + 1] = new Vector2(u, 1f);
                if (i == Segments)
                {
                    continue;
                }

                StripQuad(ring, i * 6, j);
                StripQuad(column, i * 6, j + StripVertices);
            }

            var mesh = new Mesh
            {
                name = nameof(RoomReturnMarker),
                vertices = points,
                uv = uv,
                subMeshCount = 2,
            };
            mesh.SetTriangles(ring, 0);
            mesh.SetTriangles(column, 1);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static void StripQuad(int[] indices, int at, int start)
        {
            indices[at] = start;
            indices[at + 1] = start + 2;
            indices[at + 2] = start + 1;
            indices[at + 3] = start + 1;
            indices[at + 4] = start + 2;
            indices[at + 5] = start + 3;
        }

        public void Dispose()
        {
            Object.Destroy(this._root);
            Object.Destroy(this._mesh);
            Object.Destroy(this._ring);
            Object.Destroy(this._cylinder);
        }
    }
}
