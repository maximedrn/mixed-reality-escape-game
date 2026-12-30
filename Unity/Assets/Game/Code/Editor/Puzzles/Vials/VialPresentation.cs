namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Interactions;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.PropPresentationConstants;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Keeps the original bottle mesh around a visible liquid.
    /// </summary>
    internal static class VialPresentation
    {
        /// <summary>
        /// Installs the glass, fill and mouth on one physical vial.
        /// </summary>
        /// <param name="body">
        /// The object grabbed by the hand controller.
        /// </param>
        /// <param name="bottle">
        /// Original render model including its cork.
        /// </param>
        /// <param name="dye">Color carried by its liquid.</param>
        /// <param name="ingredient">Whether the puzzle can restock it.</param>
        /// <param name="profile">Optional custom liquid boundary.</param>
        /// <param name="cavity">Baked mesh of the custom interior.</param>
        internal static void Apply(
            Rigidbody body,
            Transform bottle,
            Color dye,
            bool ingredient,
            Vector2[] profile = null,
            Mesh cavity = null
        )
        {
            MeshRenderer glass = bottle.GetComponentInChildren<MeshRenderer>();
            if (!glass || !glass.TryGetComponent(out MeshFilter mesh))
            {
                return;
            }

            bottle = glass.transform;
            Bounds envelope = mesh.sharedMesh.bounds;
            Material liquid = Liquid();
            glass.sharedMaterial = GetMaterial(GlassMaterial, GlassShader);
            glass.shadowCastingMode = ShadowCastingMode.Off;

            Vector3 lip = envelope.center;
            lip.y = Mathf.Lerp(envelope.min.y, envelope.max.y, LipInset);
            float rim =
                MeasureLip(mesh.sharedMesh, ref lip, envelope) * GlassBore;
            Material strand = GetMaterial(StreamMaterial, StreamShader);
            RefineCollision(body, bottle, envelope, rim);
            if (body.TryGetComponent(out VialLiquid installed))
            {
                installed.RebindLip(lip, rim, strand);
                SetCavity(installed.Cavity, envelope, cavity);
                EditorUtility.SetDirty(installed);
                return;
            }

            Vector3 center = envelope.center;
            Transform volume = Shape(
                bottle,
                PrimitiveType.Sphere,
                center,
                envelope.size,
                liquid
            );
            SetCavity(volume, envelope, cavity);
            Transform surface = Shape(
                volume,
                PrimitiveType.Quad,
                Vector3.zero,
                Vector3.one,
                liquid
            );
            Renderer fill = volume.GetComponent<Renderer>();
            Renderer top = surface.GetComponent<Renderer>();
            fill.shadowCastingMode = ShadowCastingMode.On;
            top.shadowCastingMode = ShadowCastingMode.On;

            Transform outlet = Node(nameof(VialLiquid), bottle, lip);
            LineRenderer stream =
                outlet.gameObject.AddComponent<LineRenderer>();
            stream.useWorldSpace = true;
            stream.enabled = false;
            stream.startWidth = StreamWidth;
            stream.endWidth = StreamWidth * UnitConstants.Half;
            stream.sharedMaterial = strand;
            stream.numCapVertices = Project
                .Core
                .Constants
                .UnitConstants
                .DiameterFactor;
            stream.shadowCastingMode = ShadowCastingMode.Off;
            body.gameObject.AddComponent<VialLiquid>()
                .Bind(
                    fill,
                    top,
                    stream,
                    outlet,
                    dye,
                    ingredient,
                    (rim, profile)
                );
        }

        /// <summary>
        /// Returns the material shared by bottles and cauldron.
        /// </summary>
        /// <returns>The persistent opaque wet surface material.</returns>
        internal static Material Liquid() =>
            GetMaterial(LiquidMaterial, LiquidShader);

        /// <summary>
        /// Installs the same fitted interior on every bottle.
        /// </summary>
        /// <param name="volume">Frame containing the liquid's geometry.</param>
        /// <param name="glass">Measured bounds of the imported shell.</param>
        /// <param name="cavity">Optional authored interior mesh.</param>
        private static void SetCavity(
            Transform volume,
            Bounds glass,
            Mesh cavity
        )
        {
            Mesh mesh = cavity
                ? cavity
                : AssetDatabase.LoadAssetAtPath<Mesh>(VialCavityMesh);
            if (!mesh)
            {
                mesh = VialCavity.CreateVolume();
                AssetDatabase.CreateAsset(mesh, VialCavityMesh);
            }

            Vector3 basePoint = glass.center;
            basePoint.y = glass.min.y;
            volume.localPosition = basePoint;
            volume.localScale = glass.size;
            MeshFilter filter = volume.GetComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            EditorUtility.SetDirty(filter);
        }

        /// <summary>
        /// Locates the rim from vertices at the top of the mesh.
        /// </summary>
        /// <param name="mesh">The local glass shell.</param>
        /// <param name="lip">The opening center to align.</param>
        /// <param name="bounds">Outer dimensions of the bottle.</param>
        /// <returns>Radius of the opening in mesh units.</returns>
        private static float MeasureLip(
            Mesh mesh,
            ref Vector3 lip,
            Bounds bounds
        )
        {
            float fallback =
                Mathf.Min(bounds.extents.x, bounds.extents.z) * LipWidth;
            if (!mesh.isReadable)
            {
                return fallback;
            }

            float top = Mathf.Lerp(bounds.min.y, bounds.max.y, LipSampleHeight);
            Vector3 low = Vector3.positiveInfinity;
            Vector3 high = Vector3.negativeInfinity;
            foreach (Vector3 vertex in mesh.vertices)
            {
                if (vertex.y >= top)
                {
                    low = Vector3.Min(low, vertex);
                    high = Vector3.Max(high, vertex);
                }
            }

            if (low.x >= high.x || low.z >= high.z)
            {
                return fallback;
            }

            Vector3 midpoint = (low + high) * UnitConstants.Half;
            lip.x = midpoint.x;
            lip.z = midpoint.z;
            return Mathf.Min(high.x - low.x, high.z - low.z)
                * UnitConstants.Half;
        }

        /// <summary>
        /// Fits separate collision to the bulb and the glass neck.
        /// </summary>
        /// <param name="body">The physical flask.</param>
        /// <param name="bottle">Frame of the original glass mesh.</param>
        /// <param name="bounds">Aligned glass dimensions.</param>
        /// <param name="lip">Size of the opening.</param>
        private static void RefineCollision(
            Rigidbody body,
            Transform bottle,
            Bounds bounds,
            float lip
        )
        {
            if (!body.TryGetComponent(out CapsuleCollider bulb))
            {
                return;
            }

            Vector3 bottom = bounds.center;
            bottom.y = bounds.min.y;
            Vector3 foot = body.transform.InverseTransformPoint(
                bottle.TransformPoint(bottom)
            );
            Vector3 cross = body.transform.InverseTransformVector(
                bottle.TransformVector(Vector3.right)
            );
            Vector3 up = body.transform.InverseTransformVector(
                bottle.TransformVector(Vector3.up)
            );
            float height = up.magnitude * bounds.size.y;
            bulb.radius = cross.magnitude * bounds.extents.x;
            bulb.height = Mathf.Max(
                bulb.radius * UnitConstants.DiameterFactor,
                height * BulbHeight
            );
            bulb.center =
                foot + (up.normalized * (bulb.height * UnitConstants.Half));

            Transform neckFrame = body.transform.Find(BottleNeck);
            if (!neckFrame)
            {
                neckFrame = Node(BottleNeck, body.transform, Vector3.zero);
            }

            if (!neckFrame.TryGetComponent(out CapsuleCollider neck))
            {
                neck = neckFrame.gameObject.AddComponent<CapsuleCollider>();
            }

            neck.radius = lip * cross.magnitude;
            neck.height = height * (1f - BulbHeight);
            neck.center =
                foot
                + (
                    up.normalized
                    * (height - (neck.height * UnitConstants.Half))
                );
            ObjectGrip grip = body.GetComponent<ObjectGrip>();
            grip.Refine(bulb, neck);
            EditorUtility.SetDirty(grip);
            EditorUtility.SetDirty(bulb);
            EditorUtility.SetDirty(neck);
        }

        /// <summary>
        /// Creates a shared material referenced by the room scene.
        /// </summary>
        /// <param name="path">Material asset location.</param>
        /// <param name="shader">The matching mobile shader.</param>
        /// <returns>The persistent shared material.</returns>
        private static Material GetMaterial(string path, string shader)
        {
            Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!result)
            {
                result = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(result, path);
            }

            return result;
        }
    }
}
