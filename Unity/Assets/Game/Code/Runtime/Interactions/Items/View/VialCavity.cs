namespace Project.Interactions
{
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Interactions.Constants.VialVisualConstants;

    /// <summary>
    /// Shares the measured flask interior between all instances.
    /// </summary>
    public sealed class VialCavity
    {
        private static readonly VialCavity _default = new(null);
        private readonly (Vector3 At, float Weight)[] _samples;
        private readonly Vector4[] _shaderProfile;

        /// <summary>
        /// Initializes a new instance of the <see cref="VialCavity"/> class.
        /// </summary>
        /// <param name="profile">
        /// Measured height and radius at each ring.
        /// </param>
        public VialCavity(Vector2[] profile)
        {
            this._shaderProfile = BuildShaderProfile(profile);
            this._samples = Sample(this._shaderProfile);
        }

        /// <summary>
        /// Gets the interior of the original decoration bottle.
        /// </summary>
        internal static VialCavity Default => _default;

        /// <summary>
        /// Bakes the inner wall matching the actual glass model.
        /// </summary>
        /// <returns>Shared lightweight mesh for the dyed liquid.</returns>
        public static Mesh CreateVolume() => CreateVolume(null);

        /// <summary>Bakes all the rings of an authored mesh profile.</summary>
        /// <param name="profile">Height and radius at each ring.</param>
        /// <returns>The sized mesh for this vessel.</returns>
        public static Mesh CreateVolume(Vector2[] profile)
        {
            if (
                profile == null
                || profile.Length < UnitConstants.DiameterFactor
            )
            {
                return BuildMesh(BuildShaderProfile(null));
            }

            // Only the liquid shader requires a fixed number of rings.
            Vector4[] rings = new Vector4[profile.Length];
            for (int i = 0; i < rings.Length; ++i)
            {
                rings[i] = new Vector4(profile[i].x, profile[i].y, 0f, 0f);
            }

            return BuildMesh(rings);
        }

        /// <summary>
        /// Sets the shared clipping profile once for a material.
        /// </summary>
        /// <param name="properties">
        /// The instance's surface property block.
        /// </param>
        internal void SetProfile(MaterialPropertyBlock properties) =>
            properties.SetVectorArray(CavityProfile, this._shaderProfile);

        /// <summary>
        /// Finds the world-horizontal level for a volume fraction.
        /// </summary>
        /// <param name="axis">Horizontal plane normal in cavity units.</param>
        /// <param name="amount">Volume fraction to preserve.</param>
        /// <param name="bins">
        /// Preallocated histogram owned by the instance.
        /// </param>
        /// <returns>Normalized plane distance in cavity coordinates.</returns>
        internal float Level(Vector3 axis, float amount, float[] bins)
        {
            System.Array.Clear(bins, 0, bins.Length);
            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            foreach ((Vector3 at, _) in this._samples)
            {
                float projection = Vector3.Dot(axis, at);
                min = Mathf.Min(min, projection);
                max = Mathf.Max(max, projection);
            }

            float range = Mathf.Max(Mathf.Epsilon, max - min);
            float total = 0f;
            foreach ((Vector3 at, float weight) in this._samples)
            {
                float projection = Vector3.Dot(axis, at);
                int bin = Mathf.Min(
                    bins.Length - 1,
                    (int)((projection - min) / range * bins.Length)
                );
                bins[bin] += weight;
                total += weight;
            }

            float wanted = amount * total;
            for (int i = 0; i < bins.Length; ++i)
            {
                float weight = bins[i];
                if (weight > 0f && wanted <= weight)
                {
                    return min
                        + (((i + (wanted / weight)) / bins.Length) * range);
                }

                wanted -= weight;
            }

            return max;
        }

        /// <summary>
        /// Connects the normalized rings into an opaque fill.
        /// </summary>
        /// <param name="profile">
        /// Height and radius measured at each ring.
        /// </param>
        /// <returns>One UV-mapped liquid boundary.</returns>
        private static Mesh BuildMesh(Vector4[] profile)
        {
            int stride = CavitySides + 1;
            Vector3[] vertices = new Vector3[profile.Length * stride];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] indices = new int[
                (profile.Length - 1)
                    * CavitySides
                    * UnitConstants.IndicesPerTriangle
                    * UnitConstants.DiameterFactor
            ];
            int next = 0;
            for (int ring = 0; ring < profile.Length; ++ring)
            {
                for (int side = 0; side <= CavitySides; ++side)
                {
                    float u = (float)side / CavitySides;
                    int at = (ring * stride) + side;
                    vertices[at] = RingPoint(
                        profile[ring].x,
                        profile[ring].y,
                        u
                    );
                    uv[at] = new Vector2(u, profile[ring].x);
                    if (side > 0 && ring > 0)
                    {
                        indices[next++] = at;
                        indices[next++] = at - stride;
                        indices[next++] = at - 1;
                        indices[next++] = at - 1;
                        indices[next++] = at - stride;
                        indices[next++] = at - stride - 1;
                    }
                }
            }

            Mesh mesh = new()
            {
                name = nameof(VialCavity),
                vertices = vertices,
                uv = uv,
                triangles = indices,
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Packs the shared measured profile for the shader.</summary>
        /// <param name="measured">Optional authored inner wall profile.</param>
        /// <returns>Values to upload to the surface shader.</returns>
        private static Vector4[] BuildShaderProfile(Vector2[] measured)
        {
            Vector4[] profile = new Vector4[Rings.Length];
            bool fitted = measured?.Length == profile.Length;
            for (int i = 0; i < profile.Length; ++i)
            {
                (float height, float radius) = fitted
                    ? (measured[i].x, measured[i].y)
                    : Rings[i];
                profile[i] = new Vector4(height, radius, 0f, 0f);
            }

            return profile;
        }

        /// <summary>
        /// _samples the volume with radial and vertical weights.
        /// </summary>
        /// <param name="profile">Measured inner wall.</param>
        /// <returns>
        /// Reusable points and the volume each point represents.
        /// </returns>
        private static (Vector3 At, float Weight)[] Sample(Vector4[] profile)
        {
            (Vector3, float)[] samples = new (Vector3, float)[
                (profile.Length - 1) * CavitySides * CavityStrata
            ];
            int next = 0;
            for (int slice = 1; slice < profile.Length; ++slice)
            {
                Vector4 lower = profile[slice - 1];
                Vector4 upper = profile[slice];
                for (int stratum = 0; stratum < CavityStrata; ++stratum)
                {
                    float mix = (stratum + UnitConstants.Half) / CavityStrata;
                    float height = Mathf.Lerp(lower.x, upper.x, mix);
                    float radius = Mathf.Lerp(lower.y, upper.y, mix);
                    float weight = (upper.x - lower.x) * radius * radius;
                    float radial = radius * Mathf.Sqrt(mix);
                    for (int side = 0; side < CavitySides; ++side)
                    {
                        float angle = (side + mix) / CavitySides;
                        samples[next++] = (
                            RingPoint(height, radial, angle),
                            weight
                        );
                    }
                }
            }

            return samples;
        }

        /// <summary>Computes a point on one normalized glass ring.</summary>
        /// <param name="height">Position along the bottle neck axis.</param>
        /// <param name="radius">Fraction of the body width.</param>
        /// <param name="turn">Angular position in turns.</param>
        /// <returns>Point in normalized bottle coordinates.</returns>
        private static Vector3 RingPoint(float height, float radius, float turn)
        {
            float angle = turn * Mathf.PI * UnitConstants.DiameterFactor;
            return new Vector3(
                Mathf.Cos(angle) * radius,
                height,
                Mathf.Sin(angle) * radius
            );
        }
    }
}
