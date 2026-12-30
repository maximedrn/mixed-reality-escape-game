namespace Project.Editor
{
    using System.Collections.Generic;
    using Project.Core.Constants;
    using Project.Interactions;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.CandleArtConstants;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Fits sculpted wax, an iron dish and a charred wick.</summary>
    internal static class WaxFinish
    {
        /// <summary>
        /// Replaces the imported candle body with hand-shaped wax.
        /// </summary>
        /// <param name="candle">The existing physical candle frame.</param>
        internal static void Apply(GameObject candle)
        {
            if (
                candle.transform.Find(ShapeName)
                || !candle.TryGetComponent(out MeshFilter original)
                || !candle.TryGetComponent(out MeshRenderer body)
            )
            {
                return;
            }

            Bounds bounds = original.sharedMesh.bounds;
            Vector3 basePoint = bounds.center;
            basePoint.y = bounds.min.y;
            float height = bounds.size.y;
            float width = Mathf.Min(bounds.size.x, bounds.size.z);
            Transform wax = Node(ShapeName, candle.transform, basePoint);
            wax.localPosition += Vector3.up * (height * HolderInset);
            wax.localScale = new Vector3(width, height * WaxFraction, width);
            wax.gameObject.AddComponent<MeshFilter>().sharedMesh =
                SculptedMesh();
            wax.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                Surface();

            Material iron = SalonPropFinish.Apply(
                Constants.SalonEscapeLayout.Brass,
                false
            );
            Shape(
                candle.transform,
                PrimitiveType.Cylinder,
                basePoint + (Vector3.up * (height * HolderFraction)),
                new Vector3(width, height * HolderFraction, width),
                iron
            );
            Shape(
                wax,
                PrimitiveType.Cylinder,
                Vector3.up,
                new Vector3(WickWidth, WickHeight, WickWidth),
                Wick()
            );
            body.enabled = false;
        }

        /// <summary>Uses the rounded holder and wax for the grip.</summary>
        /// <param name="candle">The body containing the sculpted wax.</param>
        /// <param name="volume">Original measured bounds of the candle.</param>
        internal static void RefineGrip(GameObject candle, BoxCollider volume)
        {
            if (
                !candle.transform.Find(ShapeName)
                || !candle.TryGetComponent(out ObjectGrip grip)
            )
            {
                return;
            }

            if (!candle.TryGetComponent(out CapsuleCollider shape))
            {
                shape = candle.AddComponent<CapsuleCollider>();
            }

            shape.radius =
                Mathf.Min(volume.size.x, volume.size.z) * UnitConstants.Half;
            shape.height = volume.size.y;
            shape.center = volume.center;
            volume.isTrigger = true;
            grip.Refine(shape);
            EditorUtility.SetDirty(grip);
        }

        /// <summary>
        /// Builds a shared mesh with a melted well and solid drips.
        /// </summary>
        /// <returns>The persistent candle mesh.</returns>
        internal static Mesh SculptedMesh()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh)
            {
                return mesh;
            }

            int stride = Segments + 1;
            List<Vector3> vertices = new(stride * Rings.Length);
            List<Vector2> uv = new(vertices.Capacity);
            List<int> indices = new();
            for (int ring = 0; ring < Rings.Length; ++ring)
            {
                (float y, float radius) = Rings[ring];
                for (int side = 0; side <= Segments; ++side)
                {
                    float u = (float)side / Segments;
                    float angle = u * Mathf.PI * UnitConstants.DiameterFactor;
                    vertices.Add(Profile(y, radius, angle));
                    uv.Add(new Vector2(u, (float)ring / (Rings.Length - 1)));
                    if (side > 0 && ring > 0)
                    {
                        Join(indices, vertices.Count - 1, stride);
                    }
                }
            }

            mesh = new Mesh { name = ShapeName };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, MeshPath);
            return mesh;
        }

        /// <summary>Creates the shared matte wax surface.</summary>
        /// <returns>Warm wax with a distinct darkened well.</returns>
        internal static Material Surface()
        {
            Material result = AssetDatabase.LoadAssetAtPath<Material>(
                SurfacePath
            );
            if (!result)
            {
                result = new Material(Shader.Find(LitShader));
                result.SetColor(Diffuse, Ivory);
                result.SetFloat(Roughness, Matte);
                result.SetTexture(Albedo, Load<Texture2D>(WaxGrain));
                AssetDatabase.CreateAsset(result, SurfacePath);
            }

            return result;
        }

        /// <summary>Creates the material used by the thin wick.</summary>
        /// <returns>The persistent charcoal surface.</returns>
        internal static Material Wick()
        {
            Material result = AssetDatabase.LoadAssetAtPath<Material>(WickPath);
            if (!result)
            {
                result = new Material(Shader.Find(LitShader));
                result.SetColor(Diffuse, Char);
                result.SetFloat(Roughness, Matte);
                AssetDatabase.CreateAsset(result, WickPath);
            }

            return result;
        }

        /// <summary>
        /// Rounds molded wax and shapes individual wax rivulets.
        /// </summary>
        /// <param name="y">Normalized height of the profile ring.</param>
        /// <param name="radius">Authored ring radius.</param>
        /// <param name="angle">Angle around the candle.</param>
        /// <returns>The new point on the wax.</returns>
        private static Vector3 Profile(float y, float radius, float angle)
        {
            float drips = 0f;
            foreach ((float direction, float center, float reach) in Drips)
            {
                float vertical = (y - center) / reach;
                float alignment = Mathf.Cos(angle - direction);
                drips +=
                    Mathf.Pow(Mathf.Max(0f, alignment), DripSharpness)
                    * Mathf.Max(0f, 1f - (vertical * vertical));
            }

            float wave = Mathf.Sin((angle * Rings.Length) + y);
            float width =
                radius * (1f + (wave * WaxRipple) + (drips * DripStrength));
            float height = y - (drips * MeltRipple * y);
            return new Vector3(
                Mathf.Cos(angle) * width,
                height,
                Mathf.Sin(angle) * width
            );
        }

        /// <summary>Stitches the current ring to the preceding ring.</summary>
        /// <param name="indices">Destination triangle index list.</param>
        /// <param name="end">Current ring vertex.</param>
        /// <param name="stride">Total vertices in one ring.</param>
        private static void Join(List<int> indices, int end, int stride)
        {
            indices.Add(end);
            indices.Add(end - stride);
            indices.Add(end - 1);
            indices.Add(end - 1);
            indices.Add(end - stride);
            indices.Add(end - stride - 1);
        }
    }
}
