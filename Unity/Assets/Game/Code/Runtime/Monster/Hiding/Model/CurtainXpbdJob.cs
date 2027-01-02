namespace Project.Monster
{
    using Unity.Burst;
    using Unity.Collections;
    using Unity.Jobs;
    using Unity.Mathematics;
    using static CurtainSimulationProfile;
    using static HidingGeometry;

    internal struct CurtainDistance
    {
        internal int A;
        internal int B;
        internal float Rest;
        internal float Compliance;
        internal bool Structural;
    }

    internal struct CurtainCapsule
    {
        internal float3 A;
        internal float3 Axis;
        internal float3 Lower;
        internal float3 Upper;
        internal float InvLengthSquared;
        internal float Radius;
    }

    /// <summary>Coupled Gauss-Seidel solve for fabric and rail.</summary>
    [BurstCompile]
    internal struct CurtainXpbdJob : IJob
    {
        internal NativeArray<float3> Points;
        internal NativeArray<float3> Previous;
        internal NativeArray<float> Lambdas;
        internal NativeArray<float3> GrabLambdas;

        internal NativeArray<CurtainVertex> Vertices;

        [ReadOnly]
        internal NativeArray<float3> Rest;

        [ReadOnly]
        internal NativeArray<float> TetherLengths;

        [ReadOnly]
        internal NativeArray<CurtainDistance> Links;

        [ReadOnly]
        internal NativeArray<int> StructuralLinks;

        [ReadOnly]
        internal NativeArray<CurtainCapsule> Capsules;

        [ReadOnly]
        internal NativeArray<float3> GrabOffsets;

        [ReadOnly]
        internal NativeArray<byte> GrabMask;
        internal float3 GrabTarget;
        internal float3 Gravity;
        internal int ContactCount;
        internal bool HasGrab;
        internal bool HasNearbyContact;
        internal float DeltaTime;
        internal float Opening;

        private const float RailStart = -CurtainWidth * .5f;
        private const float RailEnd = CurtainWidth * .5f;

        public void Execute()
        {
            float dtSquared = this.DeltaTime * this.DeltaTime;
            float grabAlpha = GrabCompliance / dtSquared;
            this.Integrate(dtSquared);
            for (int i = 0; i < this.Lambdas.Length; i++)
            {
                this.Lambdas[i] = 0f;
            }

            for (int iteration = 0; iteration < Iterations; iteration++)
            {
                this.ProjectRail();
                for (int i = 0; i < this.Links.Length; i++)
                {
                    this.SolveDistance(i, dtSquared);
                }

                this.ProjectContacts(grabAlpha);
                this.LimitTethers();
            }

            // Give the cloth priority over an immovable tracking target.
            for (int pass = 0; pass < StretchPasses; pass++)
            {
                this.ProjectRail();
                this.LimitStretch(pass % 2 == 0);
            }

            this.ProjectRail();
            this.WriteVertices();
        }

        private void Integrate(float dtSquared)
        {
            float maxTravel = MaxParticleSpeed * this.DeltaTime;
            for (int i = 0; i < this.Points.Length; i++)
            {
                float3 point = this.Points[i];
                float3 velocity = point - this.Previous[i];
                if (OnRail(i))
                {
                    float slide = velocity.x * RailDrag;
                    slide =
                        math.sign(slide)
                        * math.max(0f, math.abs(slide) - RailStaticFriction);
                    this.Points[i] = point + new float3(slide, 0f, 0f);
                }
                else
                {
                    // Teleported tracking samples and the motor can create a
                    // large correction. Do not retain it as free momentum.
                    float travel = math.lengthsq(velocity);
                    if (travel > maxTravel * maxTravel)
                    {
                        velocity *= maxTravel * math.rsqrt(travel);
                    }

                    float3 wrinkle = new float3(
                        0f,
                        0f,
                        (this.Rest[i].z - point.z) * FoldBias
                    );
                    this.Points[i] =
                        point
                        + velocity * ClothDrag
                        + this.Gravity * dtSquared
                        + wrinkle;
                    if (
                        math.abs(this.Opening) < Epsilon
                        && !this.HasNearbyContact
                        && !this.HasGrab
                    )
                    {
                        this.Points[i] = this.Settle(
                            this.Points[i],
                            this.Rest[i]
                        );
                        point = this.Settle(point, this.Rest[i]);
                    }
                }

                this.Previous[i] = point;
                if (this.HasGrab && this.GrabMask[i] != 0)
                {
                    this.GrabLambdas[i] = float3.zero;
                }
            }
        }

        private float3 Settle(float3 point, float3 rest)
        {
            if (math.distancesq(point, rest) <= SettledDistanceSquared)
            {
                return rest;
            }

            return math.lerp(
                point,
                rest,
                math.saturate(this.DeltaTime * SettlingRate)
            );
        }

        private void ProjectRail()
        {
            // End rings define the travel. Intermediate rings slide freely
            // and keep their order even when the curtain is fully gathered.
            float start =
                RailStart + CurtainTravel * math.max(0f, -this.Opening);
            float end = RailEnd - CurtainTravel * math.max(0f, this.Opening);
            float previous = start;
            this.Points[0] = RingPoint(start);
            for (int ring = 1; ring < RingCount - 1; ring++)
            {
                int index = ring * RingStride;
                float latest = end - (RingCount - 1 - ring) * RingSpacing;
                float x = math.clamp(
                    this.Points[index].x,
                    previous + RingSpacing,
                    latest
                );
                this.Points[index] = RingPoint(x);
                previous = x;
            }

            this.Points[Columns - 1] = RingPoint(end);
        }

        private void LimitStretch(bool backwards)
        {
            int count = this.StructuralLinks.Length;
            for (int step = 0; step < count; step++)
            {
                int i = backwards ? count - step - 1 : step;
                CurtainDistance thread = this.Links[this.StructuralLinks[i]];
                float3 delta = this.Points[thread.B] - this.Points[thread.A];
                float distanceSquared = math.lengthsq(delta);
                float allowed = thread.Rest * MaxThreadStretch;
                if (distanceSquared <= allowed * allowed)
                {
                    continue;
                }

                float length = math.sqrt(distanceSquared);
                float3 tangent = delta / length;
                float3 a = Gradient(thread.A, tangent);
                float3 b = Gradient(thread.B, tangent);
                float weight = math.lengthsq(a) + math.lengthsq(b);
                float amount = (length - allowed) / math.max(Epsilon, weight);
                this.Points[thread.A] += a * amount;
                this.Points[thread.B] -= b * amount;
            }
        }

        private void LimitTethers()
        {
            for (int i = Columns; i < this.Points.Length; i++)
            {
                int column = i % Columns;
                int left = column - column % RingStride;
                int right = math.min(left + RingStride, Columns - 1);
                float u = (float)(column - left) / RingStride;
                float3 anchor = math.lerp(
                    this.Points[left],
                    this.Points[right],
                    u
                );
                float allowed = this.TetherLengths[i];
                float3 delta = this.Points[i] - anchor;
                float distanceSquared = math.lengthsq(delta);
                if (distanceSquared > allowed * allowed)
                {
                    this.Points[i] =
                        anchor
                        + delta * (allowed * math.rsqrt(distanceSquared));
                }
            }
        }

        private void SolveDistance(int index, float dtSquared)
        {
            CurtainDistance link = this.Links[index];
            float3 a = this.Points[link.A];
            float3 b = this.Points[link.B];
            float3 offset = b - a;
            float length = math.length(offset);
            if (length <= Epsilon)
            {
                return;
            }

            float3 normal = offset / length;
            float3 da = Gradient(link.A, normal);
            float3 db = Gradient(link.B, normal);
            float alpha = link.Compliance / dtSquared;
            float lambda = this.Lambdas[index];
            float deltaLambda =
                -(length - link.Rest + alpha * lambda)
                / (math.lengthsq(da) + math.lengthsq(db) + alpha);
            this.Lambdas[index] = lambda + deltaLambda;
            this.Points[link.A] = a - da * deltaLambda;
            this.Points[link.B] = b + db * deltaLambda;
        }

        private void ProjectContacts(float grabAlpha)
        {
            for (int i = 0; i < this.Points.Length; i++)
            {
                if (OnRail(i))
                {
                    continue;
                }

                float3 point = this.Points[i];
                if (this.HasGrab && this.GrabMask[i] != 0)
                {
                    float3 lambda = this.GrabLambdas[i];
                    float3 correction =
                        (
                            this.GrabTarget
                            + this.GrabOffsets[i]
                            - point
                            - grabAlpha * lambda
                        ) / (1f + grabAlpha);
                    float travel = math.length(correction);
                    if (travel > MaxGrabTravel)
                    {
                        correction *= MaxGrabTravel / travel;
                    }

                    this.GrabLambdas[i] = lambda + correction;
                    point += correction;
                }
                else
                {
                    for (
                        int contact = 0;
                        contact < this.ContactCount;
                        contact++
                    )
                    {
                        point = Collide(
                            point,
                            this.Previous[i],
                            this.Capsules[contact]
                        );
                    }
                }

                point.y = math.max(FloorClearance, point.y);
                this.Points[i] = point;
            }
        }

        private static float3 Collide(
            float3 point,
            float3 previous,
            CurtainCapsule capsule
        )
        {
            if (math.any(point < capsule.Lower | point > capsule.Upper))
            {
                return point;
            }

            float t = math.saturate(
                math.dot(point - capsule.A, capsule.Axis)
                    * capsule.InvLengthSquared
            );
            float3 centre = capsule.A + t * capsule.Axis;
            float3 delta = point - centre;
            float distance = math.lengthsq(delta);
            if (distance >= capsule.Radius * capsule.Radius)
            {
                return point;
            }

            // At the capsule axis, preserve the side from the last step.
            float3 direction =
                distance > Epsilon
                    ? delta * math.rsqrt(distance)
                    : math.normalizesafe(
                        previous - centre,
                        new float3(0f, 0f, 1f)
                    );
            return centre + direction * capsule.Radius;
        }

        private static float3 Gradient(int index, float3 direction)
        {
            if (!OnRail(index))
            {
                return direction;
            }

            return index is 0 or Columns - 1
                ? float3.zero
                : new float3(direction.x, 0f, 0f);
        }

        internal static bool OnRail(int index) =>
            index < Columns && index % RingStride == 0;

        private static float3 RingPoint(float x) =>
            new(x, CurtainHeight - RingDrop, 0f);

        private void WriteVertices()
        {
            for (int i = 0; i < this.Points.Length; i++)
            {
                int x = i % Columns;
                int y = i / Columns;
                float3 width =
                    this.Points[i + (x < Columns - 1 ? 1 : 0)]
                    - this.Points[i - (x > 0 ? 1 : 0)];
                float3 down =
                    this.Points[i + (y < Rows - 1 ? Columns : 0)]
                    - this.Points[i - (y > 0 ? Columns : 0)];
                float3 normal = math.normalizesafe(
                    math.cross(down, width),
                    new float3(0f, 0f, 1f)
                );
                float3 tangent = math.normalizesafe(
                    width,
                    new float3(1f, 0f, 0f)
                );
                float2 uv = new(
                    (float)x / (Columns - 1),
                    1f - (float)y / (Rows - 1)
                );
                bool hem = x is 0 or Columns - 1 || y is 0 or Rows - 1;
                float3 offset = normal * (hem ? HalfHemDepth : HalfFabricDepth);
                this.Vertices[i] = new CurtainVertex
                {
                    Position = this.Points[i] + offset,
                    Normal = normal,
                    Tangent = new float4(tangent, 1f),
                    Uv = uv,
                };
                this.Vertices[i + VertexCount] = new CurtainVertex
                {
                    Position = this.Points[i] - offset,
                    Normal = -normal,
                    Tangent = new float4(tangent, -1f),
                    Uv = uv,
                };
            }

            this.WriteHem();
        }

        private void WriteHem()
        {
            for (int i = 0; i < RimCount; i++)
            {
                int particle = RimParticle(i);
                int previous = RimParticle((i + RimCount - 1) % RimCount);
                int next = RimParticle((i + 1) % RimCount);
                CurtainVertex front = this.Vertices[particle];
                CurtainVertex back = this.Vertices[particle + VertexCount];
                float3 along = math.normalizesafe(
                    this.Points[next] - this.Points[previous]
                );
                float3 outward = math.normalizesafe(
                    math.cross(front.Normal, along)
                );
                front.Normal = back.Normal = outward;
                front.Tangent = back.Tangent = new float4(along, 1f);
                back.Uv = math.lerp(front.Uv, new float2(.5f), HemUvInset);
                int index = 2 * (VertexCount + i);
                this.Vertices[index] = front;
                this.Vertices[index + 1] = back;
            }
        }
    }
}
