namespace Project.Monster
{
    using Unity.Collections;
    using Unity.Jobs;
    using Unity.Mathematics;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static CurtainSimulationProfile;
    using static HidingGeometry;

    /// <summary>Owns persistent solver buffers and the mesh.</summary>
    internal sealed class CurtainCloth : System.IDisposable
    {
        private const MeshUpdateFlags UploadFlags =
            MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices;

        private readonly Mesh _mesh = new() { name = nameof(CurtainCloth) };
        private CurtainXpbdJob _solver;
        private JobHandle _running;
        private bool _dirty;
        private Vector3 _grabGoal;

        internal Mesh Create()
        {
            this._solver.Points = Allocate<float3>(VertexCount);
            this._solver.Previous = Allocate<float3>(VertexCount);
            this._solver.Rest = Allocate<float3>(VertexCount);
            this._solver.TetherLengths = Allocate<float>(VertexCount);
            this._solver.Vertices = Allocate<CurtainVertex>(ShellVertexCount);
            this._solver.Capsules = Allocate<CurtainCapsule>(MaxContacts);
            this._solver.GrabMask = Allocate<byte>(VertexCount);
            this._solver.GrabOffsets = Allocate<float3>(VertexCount);
            this._solver.GrabLambdas = Allocate<float3>(VertexCount);

            this.BuildRestPose();
            this.BuildTethers();
            this.BuildTopology();
            this._mesh.MarkDynamic();
            this._mesh.bounds = new Bounds(
                Vector3.up * CurtainHeight * .5f,
                new Vector3(CurtainWidth * 2f, CurtainHeight * 1.3f, 2f)
            );
            this.Step(0f, .02f, default);
            this.Upload();
            return this._mesh;
        }

        private void BuildTethers()
        {
            for (int i = Columns; i < VertexCount; i++)
            {
                int column = i % Columns;
                int left = column - column % RingStride;
                int right = math.min(left + RingStride, Columns - 1);
                float u = (float)(column - left) / RingStride;
                float3 anchor = math.lerp(
                    this._solver.Rest[left],
                    this._solver.Rest[right],
                    u
                );
                this._solver.TetherLengths[i] =
                    math.distance(this._solver.Rest[i], anchor)
                    * MaxTetherStretch;
            }
        }

        private static NativeArray<T> Allocate<T>(int count)
            where T : unmanaged => new(count, Allocator.Persistent);

        private void BuildRestPose()
        {
            for (int i = 0; i < VertexCount; i++)
            {
                float u = (float)(i % Columns) / (Columns - 1);
                float v = (float)(i / Columns) / (Rows - 1);
                float depth =
                    math.sin(u * FoldCount * 2f * math.PI) * FoldDepth;
                if (CurtainXpbdJob.OnRail(i))
                {
                    depth = 0f;
                }

                float3 pose = new(
                    (u - .5f) * CurtainWidth,
                    math.lerp(CurtainHeight - RingDrop, CurtainHem, v),
                    depth
                );
                this._solver.Rest[i] = pose;
                this._solver.Points[i] = pose;
                this._solver.Previous[i] = pose;
            }
        }

        private void BuildTopology()
        {
            var links = new System.Collections.Generic.List<CurtainDistance>(
                VertexCount * 6
            );
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    int index = y * Columns + x;
                    this.AddLink(links, index, x + 1, y, StretchCompliance);
                    this.AddLink(links, index, x, y + 1, StretchCompliance);
                    this.AddLink(links, index, x + 1, y + 1, ShearCompliance);
                    this.AddLink(links, index, x - 1, y + 1, ShearCompliance);
                    // The two-edge chords resist local changes in curvature.
                    this.AddLink(links, index, x + 2, y, BendCompliance);
                    this.AddLink(links, index, x, y + 2, BendCompliance);
                }
            }

            this._solver.Links = Allocate<CurtainDistance>(links.Count);
            this._solver.Lambdas = Allocate<float>(links.Count);
            this._solver.StructuralLinks = Allocate<int>(StructuralCount);
            int structural = 0;
            for (int i = 0; i < links.Count; i++)
            {
                this._solver.Links[i] = links[i];
                if (links[i].Structural)
                {
                    this._solver.StructuralLinks[structural++] = i;
                }
            }

            this._mesh.SetVertexBufferParams(
                ShellVertexCount,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),
                new VertexAttributeDescriptor(
                    VertexAttribute.Tangent,
                    dimension: 4
                ),
                new VertexAttributeDescriptor(
                    VertexAttribute.TexCoord0,
                    dimension: 2
                )
            );
            this._mesh.subMeshCount = 1;
            this._mesh.SetIndices(
                BuildIndices(),
                MeshTopology.Triangles,
                0,
                calculateBounds: false
            );
        }

        private void AddLink(
            System.Collections.Generic.List<CurtainDistance> links,
            int a,
            int x,
            int y,
            float compliance
        )
        {
            if (x < 0 || x >= Columns || y >= Rows)
            {
                return;
            }

            int b = y * Columns + x;
            links.Add(
                new CurtainDistance
                {
                    A = a,
                    B = b,
                    Rest = math.distance(
                        this._solver.Rest[a],
                        this._solver.Rest[b]
                    ),
                    Compliance = compliance,
                    Structural = compliance == StretchCompliance,
                }
            );
        }

        private static int[] BuildIndices()
        {
            const int IndicesPerQuad = 6;
            int faceQuads = (Columns - 1) * (Rows - 1);
            int[] indices = new int[
                (2 * faceQuads + RimCount) * IndicesPerQuad
            ];
            int i = 0;
            for (int y = 0; y < Rows - 1; y++)
            {
                for (int x = 0; x < Columns - 1; x++)
                {
                    int a = y * Columns + x;
                    int b = a + 1;
                    int c = a + Columns;
                    int d = c + 1;
                    indices[i++] = a;
                    indices[i++] = c;
                    indices[i++] = b;
                    indices[i++] = b;
                    indices[i++] = c;
                    indices[i++] = d;
                    indices[i++] = a + VertexCount;
                    indices[i++] = b + VertexCount;
                    indices[i++] = c + VertexCount;
                    indices[i++] = b + VertexCount;
                    indices[i++] = d + VertexCount;
                    indices[i++] = c + VertexCount;
                }
            }

            for (int rim = 0; rim < RimCount; rim++)
            {
                int a = 2 * (VertexCount + rim);
                int b = 2 * (VertexCount + (rim + 1) % RimCount);
                indices[i++] = a;
                indices[i++] = b;
                indices[i++] = a + 1;
                indices[i++] = b;
                indices[i++] = b + 1;
                indices[i++] = a + 1;
            }

            return indices;
        }

        internal void Step(
            float amount,
            float dt,
            System.ReadOnlySpan<(Vector3 a, Vector3 b, float radius)> contacts
        )
        {
            this._running.Complete();
            bool near = false;
            for (int i = 0; i < contacts.Length; i++)
            {
                var contact = contacts[i];
                float3 a = contact.a;
                float3 b = contact.b;
                float3 axis = b - a;
                float radius = contact.radius + ContactSkin + HalfFabricDepth;
                this._solver.Capsules[i] = new CurtainCapsule
                {
                    A = a,
                    Axis = axis,
                    Lower = math.min(a, b) - radius,
                    Upper = math.max(a, b) + radius,
                    InvLengthSquared = math.rcp(
                        math.max(Epsilon, math.lengthsq(axis))
                    ),
                    Radius = radius,
                };
                CurtainCapsule capsule = this._solver.Capsules[i];
                near |=
                    capsule.Lower.z <= RestingContactDepth
                    && capsule.Upper.z >= -RestingContactDepth
                    && capsule.Lower.x <= CurtainWidth * .5f
                    && capsule.Upper.x >= -CurtainWidth * .5f
                    && capsule.Lower.y <= CurtainHeight
                    && capsule.Upper.y >= CurtainHem;
            }

            if (this._solver.HasGrab)
            {
                this._solver.GrabTarget = Vector3.MoveTowards(
                    this._solver.GrabTarget,
                    this._grabGoal,
                    MaxGrabSpeed * dt
                );
            }

            this._solver.HasNearbyContact = near;
            this._solver.ContactCount = contacts.Length;
            this._solver.DeltaTime = dt;
            this._solver.Opening = amount;
            this._solver.Gravity = Physics.gravity;
            this._running = this._solver.Schedule();
            this._dirty = true;
        }

        internal bool Upload()
        {
            if (!this._dirty)
            {
                return false;
            }

            this._running.Complete();
            this._mesh.SetVertexBufferData(
                this._solver.Vertices,
                0,
                0,
                ShellVertexCount,
                flags: UploadFlags
            );
            this._dirty = false;
            return true;
        }

        internal float RingX(int ring) =>
            this._solver.Points[ring * RingStride].x;

        internal Vector3 PointAt(int index) => this._solver.Points[index];

        internal int FindContact(Vector3 point, float radius)
        {
            this._running.Complete();
            int nearest = -1;
            float limit = radius * radius;
            for (int i = 0; i < VertexCount; i++)
            {
                if (CurtainXpbdJob.OnRail(i))
                {
                    continue;
                }

                float distance = math.distancesq(point, this._solver.Points[i]);
                if (distance < limit)
                {
                    limit = distance;
                    nearest = i;
                }
            }

            return nearest;
        }

        internal bool Grab(Vector3 target, float reach)
        {
            int nearest = this.FindContact(target, reach);
            if (nearest < 0)
            {
                return false;
            }

            float3 centre = this._solver.Points[nearest];
            for (int i = 0; i < VertexCount; i++)
            {
                float3 point = this._solver.Points[i];
                bool attach =
                    !CurtainXpbdJob.OnRail(i)
                    && math.distancesq(point, centre) <= GrabRadius * GrabRadius
                    && math.distancesq(
                        this._solver.Rest[i],
                        this._solver.Rest[nearest]
                    )
                        <= GrabRadius * GrabRadius;
                this._solver.GrabMask[i] = attach ? (byte)1 : (byte)0;
                if (attach)
                {
                    this._solver.GrabOffsets[i] = point - (float3)target;
                }
            }

            this.MoveGrab(target);
            this._solver.GrabTarget = target;
            this._solver.HasGrab = true;
            return true;
        }

        internal void MoveGrab(Vector3 point) => this._grabGoal = point;

        internal void Release() => this._solver.HasGrab = false;

        public void Dispose()
        {
            this._running.Complete();
            this._solver.Points.Dispose();
            this._solver.Previous.Dispose();
            this._solver.Rest.Dispose();
            this._solver.TetherLengths.Dispose();
            this._solver.Vertices.Dispose();
            this._solver.Capsules.Dispose();
            this._solver.Links.Dispose();
            this._solver.StructuralLinks.Dispose();
            this._solver.Lambdas.Dispose();
            this._solver.GrabMask.Dispose();
            this._solver.GrabOffsets.Dispose();
            this._solver.GrabLambdas.Dispose();
            Object.Destroy(this._mesh);
        }
    }
}
