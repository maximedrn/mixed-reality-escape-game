namespace Project.Spatial.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Core.Configuration.SettingId;

    /// <summary>
    /// Reassembles the original furniture's connected parts to fit a measured
    /// volume.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ParametricFurniture : MonoBehaviour
    {
        [SerializeField]
        private Mesh _sourceMesh;

        [SerializeField]
        private Material[] _originalMaterials;

        [SerializeField]
        private Material _metalTrim;

        [SerializeField]
        private Material _woodPanel;

        [SerializeField]
        private Material _metalPanel;

        [SerializeField]
        private Material _clothTrim;

        [SerializeField]
        private Material _clothPanel;

        private Mesh _generatedMesh;

        /// <summary>Gets the dimensions of the source furniture mesh.</summary>
        public Vector3 SourceSize => this._sourceMesh.bounds.size;

        /// <summary>
        /// Assigns the dependencies and settings used by the parametric
        /// furniture.
        /// </summary>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="materials">The materials.</param>
        /// <param name="metal">The metal.</param>
        /// <param name="woodSurface">The wood surface.</param>
        /// <param name="metalSurface">The metal surface.</param>
        /// <param name="cloth">The cloth.</param>
        /// <param name="clothSurface">The cloth surface.</param>
        public void Configure(
            Mesh source,
            Material[] materials,
            Material metal,
            Material woodSurface,
            Material metalSurface,
            Material cloth = null,
            Material clothSurface = null
        )
        {
            this._sourceMesh = source;
            this._originalMaterials = materials;
            this._metalTrim = metal;
            this._woodPanel = woodSurface;
            this._metalPanel = metalSurface;
            this._clothTrim = cloth;
            this._clothPanel = clothSurface;
            this.GetComponent<MeshFilter>().sharedMesh = source;
            this.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }

        /// <summary>
        /// Fits the source furniture mesh to the measured dimensions while
        /// preserving trim, panels and wood relief.
        /// </summary>
        /// <param name="dimensions">The dimensions.</param>
        /// <param name="carveWood">Whether to use carve wood.</param>
        /// <param name="grooveSegmentLength">The groove segment length.</param>
        /// <param name="exactBounds">Match the rebuilt mesh to the box.</param>
        /// <returns>The resulting int.</returns>
        public int Resize(
            Vector3 dimensions,
            bool carveWood = true,
            float grooveSegmentLength =
                ParametricFurnitureConstants.ResizeValue,
            bool exactBounds = false
        )
        {
            Bounds sourceBounds = this._sourceMesh.bounds;
            Vector3[] sourceVertices = this._sourceMesh.vertices;
            Vector3[] sourceNormals = this._sourceMesh.normals;
            Vector2[] sourceUv = this._sourceMesh.uv;
            Color32[] sourceColors = this._sourceMesh.colors32;
            List<Part> parts = this.FindParts(sourceVertices);

            int modules = Mathf.Clamp(
                Mathf.CeilToInt(
                    dimensions.x
                        / (
                            sourceBounds.size.x
                            * GameConfiguration.Float(
                                Room_ParametricFurniture_Resize_Modules
                            )
                        )
                ),
                1,
                GameConfiguration.Integer(
                    Room_ParametricFurniture_Resize_Modules2
                )
            );
            Vector3 moduleSize = dimensions;
            moduleSize.x /= modules;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color32> colors = new List<Color32>();
            List<int>[] indices = new List<int>[
                this._originalMaterials.Length
                    + (
                        this._clothPanel
                            ? ParametricFurnitureConstants.ResizeIndices
                            : ParametricFurnitureConstants.ResizeIndices2
                    )
            ];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = new List<int>();
            }

            for (int module = 0; module < modules; module++)
            {
                Vector3 moduleOffset =
                    Vector3.right
                    * (
                        (
                            (
                                module
                                + GameConfiguration.Float(
                                    Room_ParametricFurniture_Resize_ModuleOffset
                                )
                            ) * moduleSize.x
                        )
                        - (
                            dimensions.x
                            * GameConfiguration.Float(
                                Room_ParametricFurniture_Resize_ModuleOffset2
                            )
                        )
                    );
                foreach (Part part in parts)
                {
                    this.FitPart(
                        part,
                        (
                            sourceBounds,
                            sourceVertices,
                            sourceNormals,
                            sourceUv,
                            sourceColors
                        ),
                        (vertices, normals, uv, colors, indices),
                        (moduleSize, moduleOffset),
                        (carveWood, grooveSegmentLength)
                    );
                }
            }

            if (exactBounds)
            {
                FitBounds(vertices, normals, dimensions);
            }

            Mesh mesh = new Mesh
            {
                name =
                    this._sourceMesh.name + ParametricFurnitureConstants.Fitted,
                indexFormat =
                    vertices.Count > ushort.MaxValue
                        ? IndexFormat.UInt32
                        : IndexFormat.UInt16,
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.subMeshCount = indices.Length;
            for (int i = 0; i < indices.Length; i++)
            {
                mesh.SetTriangles(indices[i], i, false);
            }

            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.RecalculateUVDistributionMetrics();
            this.ReleaseMesh();
            this._generatedMesh = mesh;
            this.GetComponent<MeshFilter>().sharedMesh = mesh;

            Material[] materials = new Material[indices.Length];
            Array.Copy(
                this._originalMaterials,
                materials,
                this._originalMaterials.Length
            );
            materials[this._originalMaterials.Length] = this._woodPanel;
            materials[this._originalMaterials.Length + 1] = this._metalPanel;
            if (this._clothPanel)
            {
                materials[
                    this._originalMaterials.Length
                        + ParametricFurnitureConstants.ResizeIndices2
                ] = this._clothPanel;
            }

            this.GetComponent<MeshRenderer>().sharedMaterials = materials;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_ParametricFurniture_ReliefStats,
                    this._sourceMesh.name,
                    this._sourceMesh.vertexCount,
                    mesh.vertexCount,
                    carveWood
                )
            );
            return parts.Count * modules;
        }

        /// <summary>Fits the envelope of the rebuilt parts.</summary>
        /// <param name="vertices">The assembled furniture vertices.</param>
        /// <param name="normals">The normals of the assembled vertices.</param>
        /// <param name="dimensions">The exact target box size.</param>
        private static void FitBounds(
            List<Vector3> vertices,
            List<Vector3> normals,
            Vector3 dimensions
        )
        {
            if (vertices.Count == 0)
            {
                return;
            }

            Bounds bounds = new(vertices[0], Vector3.zero);
            foreach (Vector3 vertex in vertices)
            {
                bounds.Encapsulate(vertex);
            }

            Vector3 size = bounds.size;
            Vector3 factor = new(
                size.x > Mathf.Epsilon ? dimensions.x / size.x : 1f,
                size.y > Mathf.Epsilon ? dimensions.y / size.y : 1f,
                size.z > Mathf.Epsilon ? dimensions.z / size.z : 1f
            );
            Vector3 inverse = new(1f / factor.x, 1f / factor.y, 1f / factor.z);
            for (int i = 0; i < vertices.Count; ++i)
            {
                vertices[i] = Vector3.Scale(
                    vertices[i] - bounds.center,
                    factor
                );
                normals[i] = Vector3.Scale(normals[i], inverse).normalized;
            }
        }

        /// <summary>
        /// Fits one source triangle and appends the deformed or carved
        /// geometry.
        /// </summary>
        /// <param name="triangle">The triangle.</param>
        /// <param name="part">The part.</param>
        /// <param name="source">The source.</param>
        /// <param name="output">The output.</param>
        /// <param name="fit">The fit.</param>
        /// <param name="material">The material.</param>
        /// <param name="settings">The settings.</param>
        private static void FitTriangle(
            int triangle,
            Part part,
            (
                Bounds Bounds,
                Vector3[] Vertices,
                Vector3[] Normals,
                Vector2[] Uv,
                Color32[] Colors
            ) source,
            (
                List<Vector3> Vertices,
                List<Vector3> Normals,
                List<Vector2> Uv,
                List<Color32> Colors,
                List<int>[] Indices
            ) output,
            (
                AxisFit X,
                AxisFit Y,
                AxisFit Z,
                Vector3 PanelOrigin,
                Bounds FittedPart
            ) fit,
            (bool Metal, bool Cloth, bool UsePanel, int MaterialIndex) material,
            (
                bool CarveWood,
                float GrooveSegmentLength,
                Vector3 ModuleOffset
            ) settings
        )
        {
            (
                Bounds _,
                Vector3[] sourceVertices,
                Vector3[] sourceNormals,
                Vector2[] sourceUv,
                Color32[] sourceColors
            ) = source;
            (
                List<Vector3> vertices,
                List<Vector3> normals,
                List<Vector2> uv,
                List<Color32> colors,
                List<int>[] indices
            ) = output;
            (bool carveWood, float grooveSegmentLength, Vector3 moduleOffset) =
                settings;
            (
                AxisFit x,
                AxisFit y,
                AxisFit z,
                Vector3 panelOrigin,
                Bounds fittedPart
            ) = fit;
            (bool metal, bool cloth, bool usePanel, int materialIndex) =
                material;

            int a = part.Triangles[triangle];
            int b = part.Triangles[triangle + 1];
            int c = part.Triangles[
                triangle + ParametricFurnitureConstants.ResizeIndices2
            ];
            Vector3 pa = Map(sourceVertices[a]);
            Vector3 pb = Map(sourceVertices[b]);
            Vector3 pc = Map(sourceVertices[c]);
            Vector3 faceNormal = Vector3.Cross(pb - pa, pc - pa);
            WoodGrooves.Vertex first = MakeVertex(a, pa);
            WoodGrooves.Vertex second = MakeVertex(b, pb);
            WoodGrooves.Vertex third = MakeVertex(c, pc);
            if (
                !carveWood
                || metal
                || cloth
                || !WoodGrooves.Carve(
                    first,
                    second,
                    third,
                    fittedPart,
                    grooveSegmentLength,
                    Emit
                )
            )
            {
                Emit(first, second, third);
            }

            WoodGrooves.Vertex MakeVertex(int index, Vector3 position)
            {
                Vector3 original = sourceVertices[index];
                Vector3 normal = sourceNormals[index];
                Vector3 normal2 = new Vector3(
                    normal.x / x.Slope(original.x),
                    normal.y / y.Slope(original.y),
                    normal.z / z.Slope(original.z)
                ).normalized;
                Vector2 uv2 = usePanel switch
                {
                    true => PanelUv(
                        position - panelOrigin,
                        faceNormal,
                        part.Bounds.size,
                        metal
                    ),
                    false => sourceUv[index],
                };
                Color32 color =
                    sourceColors.Length == sourceVertices.Length
                        ? sourceColors[index]
                        : DefaultVertexColor();
                return new WoodGrooves.Vertex(position, normal2, uv2, color);
            }

            void Emit(
                WoodGrooves.Vertex p,
                WoodGrooves.Vertex q,
                WoodGrooves.Vertex r
            )
            {
                Append(p);
                Append(q);
                Append(r);
            }

            void Append(WoodGrooves.Vertex vertex)
            {
                indices[materialIndex].Add(vertices.Count);
                vertices.Add(vertex.Position + moduleOffset);
                normals.Add(vertex.Normal);
                uv.Add(vertex.UV);
                colors.Add(vertex.Color);
            }

            Vector3 Map(Vector3 position) =>
                new(x.Map(position.x), y.Map(position.y), z.Map(position.z));
        }

        /// <summary>
        /// Reads the fallback vertex color from the furniture configuration.
        /// </summary>
        /// <returns>
        /// The fallback color used when the source mesh has no vertex colors.
        /// </returns>
        private static Color32 DefaultVertexColor()
        {
            int red = GameConfiguration.Integer(
                Room_ParametricFurniture_Resize_Value_R
            );
            int green = GameConfiguration.Integer(
                Room_ParametricFurniture_Resize_Value_G
            );
            int blue = GameConfiguration.Integer(
                Room_ParametricFurniture_Resize_Value_B
            );
            int alpha = GameConfiguration.Integer(
                Room_ParametricFurniture_Resize_Value_A
            );
            return new Color32(
                checked((byte)red),
                checked((byte)green),
                checked((byte)blue),
                checked((byte)alpha)
            );
        }

        /// <summary>Computes panel UV.</summary>
        /// <param name="position">The position used by the operation.</param>
        /// <param name="normal">The surface normal.</param>
        /// <param name="partSize">The part size.</param>
        /// <param name="metal">Whether to use metal.</param>
        /// <returns>The resulting vector 2.</returns>
        private static Vector2 PanelUv(
            Vector3 position,
            Vector3 normal,
            Vector3 partSize,
            bool metal
        )
        {
            Vector3 absolute = new(
                Mathf.Abs(normal.x),
                Mathf.Abs(normal.y),
                Mathf.Abs(normal.z)
            );
            int perpendicular = (
                absolute.x >= absolute.y && absolute.x >= absolute.z
            ) switch
            {
                true => 0,
                false when absolute.y >= absolute.z => 1,
                false => GameConfiguration.Integer(
                    Room_ParametricFurniture_PanelUv_Perpendicular
                ),
            };
            int u =
                (perpendicular + 1)
                % GameConfiguration.Integer(Room_ParametricFurniture_PanelUv_U);
            int v =
                (
                    perpendicular
                    + GameConfiguration.Integer(
                        Room_ParametricFurniture_PanelUv_V
                    )
                )
                % GameConfiguration.Integer(
                    Room_ParametricFurniture_PanelUv_V2
                );
            if (partSize[v] > partSize[u])
            {
                (u, v) = (v, u);
            }

            float pointY =
                position[v]
                / metal switch
                {
                    true => GameConfiguration.Float(
                        Room_ParametricFurniture_PanelUv_Value_Y
                    ),
                    false => GameConfiguration.Float(
                        Room_ParametricFurniture_PanelUv_Value_Y2
                    ),
                };
            return new Vector2(
                position[u]
                    / metal switch
                    {
                        true => GameConfiguration.Float(
                            Room_ParametricFurniture_PanelUv_Value_X
                        ),
                        false => GameConfiguration.Float(
                            Room_ParametricFurniture_PanelUv_Value_X2
                        ),
                    },
                pointY
            );
        }

        /// <summary>Finds.</summary>
        /// <param name="index">The index.</param>
        /// <param name="parents">The parents.</param>
        /// <returns>The resulting int.</returns>
        private static int Find(int index, int[] parents)
        {
            while (parents[index] != index)
            {
                parents[index] = parents[parents[index]];
                index = parents[index];
            }

            return index;
        }

        /// <summary>Computes union.</summary>
        /// <param name="first">The first.</param>
        /// <param name="second">The second.</param>
        /// <param name="parents">The parents.</param>
        private static void Union(int first, int second, int[] parents) =>
            parents[Find(first, parents)] = Find(second, parents);

        /// <summary>Finds parts.</summary>
        /// <param name="vertices">The vertex positions of the geometry.</param>
        /// <returns>The resulting list&lt;part&gt;.</returns>
        private List<Part> FindParts(Vector3[] vertices)
        {
            List<Part> parts = new List<Part>();
            this.CollectConnectedParts(vertices, parts);

            return parts;
        }

        /// <summary>Releases mesh.</summary>
        private void ReleaseMesh()
        {
            if (!this._generatedMesh)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(this._generatedMesh);
            }
            else
            {
                DestroyImmediate(this._generatedMesh);
            }

            this._generatedMesh = null;
        }

        /// <summary>Releases resources owned by the component.</summary>
        private void OnDestroy() => this.ReleaseMesh();

        /// <summary>
        /// Identifies the connected components of each source mesh submesh.
        /// </summary>
        /// <param name="vertices">The vertices.</param>
        /// <param name="parts">The parts.</param>
        private void CollectConnectedParts(Vector3[] vertices, List<Part> parts)
        {
            for (
                int submesh = 0;
                submesh < this._sourceMesh.subMeshCount;
                submesh++
            )
            {
                this.CollectSubmeshParts(vertices, parts, submesh);
            }
        }

        /// <summary>Finds connected parts of a single source submesh.</summary>
        /// <param name="vertices">The vertices.</param>
        /// <param name="parts">The parts.</param>
        /// <param name="submesh">The submesh.</param>
        private void CollectSubmeshParts(
            Vector3[] vertices,
            List<Part> parts,
            int submesh
        )
        {
            int[] triangles = this._sourceMesh.GetTriangles(submesh);
            int[] parents = new int[vertices.Length];
            for (int i = 0; i < parents.Length; i++)
            {
                parents[i] = i;
            }

            Dictionary<Vector3Int, int> welded =
                new Dictionary<Vector3Int, int>();
            foreach (int index in triangles)
            {
                Vector3Int key = Vector3Int.RoundToInt(
                    vertices[index]
                        * GameConfiguration.Float(
                            Room_ParametricFurniture_FindParts_Key
                        )
                );
                if (welded.TryGetValue(key, out int other))
                {
                    Union(index, other, parents);
                }
                else
                {
                    welded.Add(key, index);
                }
            }

            for (
                int i = 0;
                i < triangles.Length;
                i += ParametricFurnitureConstants.ResizeIndices
            )
            {
                Union(triangles[i], triangles[i + 1], parents);
                Union(
                    triangles[i],
                    triangles[i + ParametricFurnitureConstants.ResizeIndices2],
                    parents
                );
            }

            Dictionary<int, Part> groups = new Dictionary<int, Part>();
            for (
                int triangle = 0;
                triangle < triangles.Length;
                triangle += ParametricFurnitureConstants.ResizeIndices
            )
            {
                int root = Find(triangles[triangle], parents);
                if (!groups.TryGetValue(root, out Part part))
                {
                    part = new Part(submesh, vertices[triangles[triangle]]);
                    groups.Add(root, part);
                    parts.Add(part);
                }

                Bounds bounds = part.Bounds;
                for (
                    int corner = 0;
                    corner < ParametricFurnitureConstants.ResizeIndices;
                    corner++
                )
                {
                    int index = triangles[triangle + corner];
                    part.Triangles.Add(index);
                    bounds.Encapsulate(vertices[index]);
                }

                part.Bounds = bounds;
            }
        }

        // Long pieces grow in the center while their bevels and the thickness
        // of small pieces are preserved.

        /// <summary>
        /// Fits a connected furniture part while preserving its original trim
        /// and panel proportions.
        /// </summary>
        /// <param name="part">The part.</param>
        /// <param name="source">The source.</param>
        /// <param name="output">The output.</param>
        /// <param name="module">The module.</param>
        /// <param name="settings">The settings.</param>
        private void FitPart(
            Part part,
            (
                Bounds Bounds,
                Vector3[] Vertices,
                Vector3[] Normals,
                Vector2[] Uv,
                Color32[] Colors
            ) source,
            (
                List<Vector3> Vertices,
                List<Vector3> Normals,
                List<Vector2> Uv,
                List<Color32> Colors,
                List<int>[] Indices
            ) output,
            (Vector3 Size, Vector3 Offset) module,
            (bool CarveWood, float GrooveSegmentLength) settings
        )
        {
            Bounds sourceBounds = source.Bounds;
            (Vector3 moduleSize, Vector3 moduleOffset) = module;
            (bool carveWood, float grooveSegmentLength) = settings;

            bool metal =
                this._originalMaterials[part.MaterialIndex] == this._metalTrim;
            bool cloth =
                this._clothTrim
                && this._originalMaterials[part.MaterialIndex]
                    == this._clothTrim;
            AxisFit x = AxisFit.Create(
                sourceBounds.min.x,
                sourceBounds.max.x,
                moduleSize.x,
                part.Bounds.min.x,
                part.Bounds.max.x,
                metal
            );
            AxisFit y = AxisFit.Create(
                sourceBounds.min.y,
                sourceBounds.max.y,
                moduleSize.y,
                part.Bounds.min.y,
                part.Bounds.max.y,
                metal
            );
            AxisFit z = AxisFit.Create(
                sourceBounds.min.z,
                sourceBounds.max.z,
                moduleSize.z,
                part.Bounds.min.z,
                part.Bounds.max.z,
                metal
            );
            bool usePanel = x.Extended || y.Extended || z.Extended;
            int materialIndex = usePanel
                ? this._originalMaterials.Length
                    + metal switch
                    {
                        true => 1,
                        false when cloth && this._clothPanel =>
                            GameConfiguration.Integer(
                                Room_ParametricFurniture_Resize_MaterialIndex
                            ),
                        false => 0,
                    }
                : part.MaterialIndex;
            Vector3 panelOrigin = new(
                x.DestinationMin,
                y.DestinationMin,
                z.DestinationMin
            );
            Vector3 panelMax = new(
                x.DestinationMax,
                y.DestinationMax,
                z.DestinationMax
            );
            Bounds fittedPart = new Bounds(
                (panelOrigin + panelMax)
                    * GameConfiguration.Float(
                        Room_ParametricFurniture_Resize_FittedPart
                    ),
                panelMax - panelOrigin
            );

            for (
                int triangle = 0;
                triangle < part.Triangles.Count;
                triangle += ParametricFurnitureConstants.ResizeIndices
            )
            {
                FitTriangle(
                    triangle,
                    part,
                    source,
                    output,
                    (x, y, z, panelOrigin, fittedPart),
                    (metal, cloth, usePanel, materialIndex),
                    (carveWood, grooveSegmentLength, moduleOffset)
                );
            }
        }

        /// <summary>Represents axis fit data.</summary>
        private readonly struct AxisFit
        {
            private readonly float _sourceMin;
            private readonly float _sourceMax;
            private readonly float _destinationMin;
            private readonly float _destinationMax;
            private readonly float _border;

            /// <summary>
            /// Initializes a new instance of the <see cref="AxisFit"/> struct.
            /// </summary>
            /// <param name="sourceMin">The source min.</param>
            /// <param name="sourceMax">The source max.</param>
            /// <param name="destinationMin">The destination min.</param>
            /// <param name="destinationMax">The destination max.</param>
            /// <param name="extend">Whether to use extend.</param>
            private AxisFit(
                float sourceMin,
                float sourceMax,
                float destinationMin,
                float destinationMax,
                bool extend
            )
            {
                this._sourceMin = sourceMin;
                this._sourceMax = sourceMax;
                this._destinationMin = destinationMin;
                this._destinationMax = destinationMax;
                this._border = 0f;
                if (extend)
                {
                    float sourceBorder =
                        (sourceMax - sourceMin)
                        * GameConfiguration.Float(
                            Room_ParametricFurniture_AxisFit_Border2
                        );
                    float destinationBorder =
                        (destinationMax - destinationMin)
                        * GameConfiguration.Float(
                            Room_ParametricFurniture_AxisFit_Border3
                        );
                    this._border = Mathf.Min(
                        GameConfiguration.Float(
                            Room_ParametricFurniture_AxisFit_Border
                        ),
                        sourceBorder,
                        destinationBorder
                    );
                }

                this.Extended =
                    extend
                    && Mathf.Abs(
                        (sourceMax - sourceMin)
                            - (destinationMax - destinationMin)
                    )
                        > GameConfiguration.Float(
                            Room_ParametricFurniture_AxisFit_Extended
                        );
            }

            /// <summary>Gets the destination min.</summary>
            public float DestinationMin => this._destinationMin;

            /// <summary>Gets the destination max.</summary>
            public float DestinationMax => this._destinationMax;

            /// <summary>Gets a value indicating whether extended.</summary>
            public bool Extended { get; }

            /// <summary>Creates.</summary>
            /// <param name="modelMin">The model min.</param>
            /// <param name="modelMax">The model max.</param>
            /// <param name="targetLength">The target length.</param>
            /// <param name="partMin">The part min.</param>
            /// <param name="partMax">The part max.</param>
            /// <param name="metal">Whether to use metal.</param>
            /// <returns>The resulting axis fit.</returns>
            public static AxisFit Create(
                float modelMin,
                float modelMax,
                float targetLength,
                float partMin,
                float partMax,
                bool metal
            )
            {
                float modelLength = modelMax - modelMin;
                float targetMin =
                    -targetLength
                    * GameConfiguration.Float(
                        Room_ParametricFurniture_Create_TargetMin
                    );
                float partLength = partMax - partMin;
                float minimumSpan =
                    modelLength
                    * metal switch
                    {
                        true => GameConfiguration.Float(
                            Room_ParametricFurniture_Create_Spans3
                        ),
                        false => GameConfiguration.Float(
                            Room_ParametricFurniture_Create_Spans4
                        ),
                    };
                bool spans =
                    partLength
                        >= Mathf.Max(
                            metal switch
                            {
                                true => GameConfiguration.Float(
                                    Room_ParametricFurniture_Create_Spans
                                ),
                                false => GameConfiguration.Float(
                                    Room_ParametricFurniture_Create_Spans2
                                ),
                            },
                            minimumSpan
                        )
                    || (
                        partMin
                            <= modelMin
                                + GameConfiguration.Float(
                                    Room_ParametricFurniture_Create_Spans5
                                )
                        && partMax
                            >= modelMax
                                - GameConfiguration.Float(
                                    Room_ParametricFurniture_Create_Spans6
                                )
                    );
                float protectedEdgeInput =
                    modelLength
                    * GameConfiguration.Float(
                        Room_ParametricFurniture_Create_ProtectedEdge2
                    );
                float protectedEdgeInput2 =
                    targetLength
                    * GameConfiguration.Float(
                        Room_ParametricFurniture_Create_ProtectedEdge3
                    );
                float protectedEdge = Mathf.Min(
                    GameConfiguration.Float(
                        Room_ParametricFurniture_Create_ProtectedEdge
                    ),
                    protectedEdgeInput,
                    protectedEdgeInput2
                );
                float MapWhole(float coordinate) =>
                    Slice(
                        coordinate,
                        modelMin,
                        modelMax,
                        targetMin,
                        -targetMin,
                        protectedEdge
                    );

                if (spans)
                {
                    return new AxisFit(
                        partMin,
                        partMax,
                        MapWhole(partMin),
                        MapWhole(partMax),
                        true
                    );
                }

                float length = Mathf.Min(partLength, targetLength);
                float center = MapWhole(
                    (partMin + partMax)
                        * GameConfiguration.Float(
                            Room_ParametricFurniture_Create_Center
                        )
                );
                float left = Mathf.Clamp(
                    center
                        - (
                            length
                            * GameConfiguration.Float(
                                Room_ParametricFurniture_Create_Left
                            )
                        ),
                    targetMin,
                    -targetMin - length
                );
                if (
                    partMin
                    <= modelMin
                        + GameConfiguration.Float(
                            Room_ParametricFurniture_Create_Value
                        )
                )
                {
                    left = targetMin;
                }
                else if (
                    partMax
                    >= modelMax
                        - GameConfiguration.Float(
                            Room_ParametricFurniture_Create_Value2
                        )
                )
                {
                    left = -targetMin - length;
                }

                return new AxisFit(
                    partMin,
                    partMax,
                    left,
                    left + length,
                    false
                );
            }

            /// <summary>Computes map.</summary>
            /// <param name="coordinate">The coordinate.</param>
            /// <returns>The resulting float.</returns>
            public float Map(float coordinate) =>
                Slice(
                    coordinate,
                    this._sourceMin,
                    this._sourceMax,
                    this._destinationMin,
                    this._destinationMax,
                    this._border
                );

            /// <summary>Computes slope.</summary>
            /// <param name="coordinate">The coordinate.</param>
            /// <returns>The resulting float.</returns>
            public float Slope(float coordinate)
            {
                if (
                    this._border > 0f
                    && (
                        coordinate <= this._sourceMin + this._border
                        || coordinate >= this._sourceMax - this._border
                    )
                )
                {
                    return 1f;
                }

                float sourceInterior =
                    this._sourceMax
                    - this._sourceMin
                    - (
                        GameConfiguration.Float(
                            Room_ParametricFurniture_Slope_MaxArg22
                        ) * this._border
                    );
                float maxInput =
                    (
                        this._destinationMax
                        - this._destinationMin
                        - (
                            GameConfiguration.Float(
                                Room_ParametricFurniture_Slope_MaxArg2
                            ) * this._border
                        )
                    )
                    / Mathf.Max(
                        GameConfiguration.Float(
                            Room_ParametricFurniture_Slope_MaxArg12
                        ),
                        sourceInterior
                    );
                return Mathf.Max(
                    GameConfiguration.Float(
                        Room_ParametricFurniture_Slope_MaxArg1
                    ),
                    maxInput
                );
            }

            /// <summary>Computes slice.</summary>
            /// <param name="coordinate">The coordinate.</param>
            /// <param name="sourceMin">The source min.</param>
            /// <param name="sourceMax">The source max.</param>
            /// <param name="destinationMin">The destination min.</param>
            /// <param name="destinationMax">The destination max.</param>
            /// <param name="edge">The edge.</param>
            /// <returns>The resulting float.</returns>
            private static float Slice(
                float coordinate,
                float sourceMin,
                float sourceMax,
                float destinationMin,
                float destinationMax,
                float edge
            )
            {
                if (
                    sourceMax - sourceMin
                    < GameConfiguration.Float(
                        Room_ParametricFurniture_Slice_Value
                    )
                )
                {
                    return destinationMin;
                }

                if (edge > 0f && coordinate <= sourceMin + edge)
                {
                    return destinationMin + coordinate - sourceMin;
                }

                if (edge > 0f && coordinate >= sourceMax - edge)
                {
                    return destinationMax - (sourceMax - coordinate);
                }

                return Mathf.Lerp(
                    destinationMin + edge,
                    destinationMax - edge,
                    Mathf.InverseLerp(
                        sourceMin + edge,
                        sourceMax - edge,
                        coordinate
                    )
                );
            }
        }

        /// <summary>Manages part data and behavior.</summary>
        private sealed class Part
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Part"/> class.
            /// </summary>
            /// <param name="materialIndex">The material index.</param>
            /// <param name="firstPoint">The first point.</param>
            public Part(int materialIndex, Vector3 firstPoint)
            {
                this.MaterialIndex = materialIndex;
                this.Bounds = new Bounds(firstPoint, Vector3.zero);
            }

            /// <summary>Gets the material index.</summary>
            public int MaterialIndex { get; }

            /// <summary>Gets the triangles.</summary>
            public List<int> Triangles { get; } = new();

            /// <summary>Gets or sets the bounds.</summary>
            public Bounds Bounds { get; set; }
        }
    }
}
