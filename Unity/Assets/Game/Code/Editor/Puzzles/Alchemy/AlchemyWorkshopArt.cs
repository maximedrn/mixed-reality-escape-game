namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.Constants.AlchemyWorkshopLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Builds the approved tabletop glass, iron and wax set.</summary>
    internal static class AlchemyWorkshopArt
    {
        /// <summary>
        /// Stable mesh asset names for the six bottle models.
        /// </summary>
        private enum AlchemyGlass
        {
            /// <summary>Model for carmine liquid.</summary>
            Carmine,

            /// <summary>Model for amber liquid.</summary>
            Amber,

            /// <summary>Model for emerald liquid.</summary>
            Emerald,

            /// <summary>Model for cobalt liquid.</summary>
            Cobalt,

            /// <summary>Model for violet liquid.</summary>
            Violet,

            /// <summary>Model for revelation liquid.</summary>
            Revelation,
        }

        /// <summary>
        /// Builds one bottle with its matching liquid boundary.
        /// </summary>
        /// <param name="body">The physical object that holds the glass.</param>
        /// <param name="art">The local frame centered on the object.</param>
        /// <param name="ingredient">
        /// The pigment index or the finished brew.
        /// </param>
        internal static void Bottle(
            Rigidbody body,
            Transform art,
            int ingredient
        )
        {
            int index = ingredient >= 0 ? ingredient : AlchemyPalette.Count;
            Vector3 size = VesselSizes[index];
            Vector2[] inner = new Vector2[RingHeight.Length];
            Vector2[] outer = new Vector2[RingHeight.Length + GlassLipRings];
            for (int ring = 0; ring < RingHeight.Length; ++ring)
            {
                float radius = RingRadius[index][ring];
                inner[ring] = new Vector2(RingHeight[ring], radius);
                outer[ring] = new Vector2(RingHeight[ring], radius + GlassWall);
            }

            outer[0] = Vector2.zero;
            outer[1].x = GlassFoot;
            int lip = RingHeight.Length - 1;
            int collar = lip;
            float radiusAtLip = inner[lip].y;
            outer[collar++] = new Vector2(GlassLipAt, radiusAtLip + GlassLip);
            outer[collar++] = new Vector2(1f, radiusAtLip + GlassWall);
            outer[collar++] = new Vector2(1f, radiusAtLip);
            outer[collar++] = new Vector2(GlassLipAt, radiusAtLip);
            outer[collar] = inner[lip - 1];
            Vector3 basePoint = Vector3.down * (size.y * UnitConstants.Half);
            string identity = ((AlchemyGlass)index).ToString();
            bool amber = index == (int)AlchemyGlass.Amber;
            Mesh shell = Shell(identity, outer, amber);
            Transform glass = Part(art, shell, basePoint, null);
            glass.localScale = size;

            float mouth = RingRadius[index][^1] * CorkInset;
            float diameter =
                size.x * mouth * UnitConstants.DiameterFactor * CorkWidth;
            Transform stopper = Shape(
                glass,
                PrimitiveType.Cylinder,
                Vector3.up,
                new Vector3(
                    diameter / size.x,
                    CorkLength / size.y,
                    diameter / size.z
                ),
                Load<Material>(CorkMaterial)
            );
            VialFixture.Bind(
                body,
                body.GetComponent<CapsuleCollider>(),
                stopper,
                mounted: true
            );
            Color dye =
                ingredient >= 0
                    ? AlchemyLab.Dye(ingredient)
                    : Constants.PropPresentationConstants.DecorativeDye;
            VialPresentation.Apply(
                body,
                glass,
                dye,
                ingredient >= 0,
                inner,
                Mesh(identity + nameof(VialCavity), inner)
            );
        }

        /// <summary>
        /// Creates the open cast pot with three crooked feet.
        /// </summary>
        /// <param name="table">The measured tabletop frame.</param>
        /// <returns>The fixed metal vessel supporting the liquid.</returns>
        internal static Transform Pot(Transform table)
        {
            Transform root = Node(nameof(Pot), table, PotAt);
            Material iron = DoorWorkshop.Iron();
            Mesh vessel = ForgedPot();
            Part(root, vessel, Vector3.zero, iron);
            root.gameObject.AddComponent<MeshCollider>().sharedMesh = vessel;
            Mesh foot = Foot();
            Mesh handle = ChainLinkArt.Mesh();
            for (int i = 0; i < Feet; ++i)
            {
                Transform part = SolidPotPart(root, foot, Vector3.zero, iron);
                part.localRotation = Quaternion.Euler(0f, Turn * i / Feet, 0f);
            }

            foreach (float side in Constants.EscapeSetLayout.Sides)
            {
                Transform ear = SolidPotPart(
                    root,
                    handle,
                    new Vector3(HandleOffset * side, HandleHeight, 0f),
                    iron
                );
                ear.localScale = Vector3.one * HandleScale;
                ear.localRotation = Quaternion.Euler(
                    0f,
                    Constants.SalonEscapeLayout.DialTick,
                    0f
                );
            }

            return root;
        }

        /// <summary>
        /// Arranges a short dripped candle and thin brass saucer.
        /// </summary>
        /// <param name="table">The measured tabletop frame.</param>
        /// <param name="at">The center of the tabletop.</param>
        /// <param name="power">Optional scale of the candle light.</param>
        /// <returns>The complete candle, including its light and flame.</returns>
        internal static Transform Candle(
            Transform table,
            Vector3 at,
            float? power = null
        )
        {
            Transform root = Node(
                Constants.RoomDecorationConstants.Candle,
                table,
                at
            );
            Transform tray = Part(
                root,
                Mesh(nameof(Candle), DishProfile),
                Vector3.zero,
                SalonPropFinish.Apply(Constants.SalonEscapeLayout.Brass, false)
            );
            tray.localScale = DishScale;
            Transform wax = Part(
                root,
                WaxFinish.SculptedMesh(),
                Vector3.up * DishScale.y * UnitConstants.Half,
                WaxFinish.Surface()
            );
            wax.localScale = WaxScale;
            Shape(
                root,
                PrimitiveType.Cylinder,
                wax.localPosition + (Vector3.up * WaxScale.y),
                WickScale,
                WaxFinish.Wick()
            );
            BoxCollider collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center =
                Vector3.up * (CandleContact.y * UnitConstants.Half);
            collider.size = CandleContact;
            RoomDecorationInstaller.BindFixture(
                root.gameObject,
                candle: true,
                powerScale: power ?? CandlePowerScale
            );
            return root;
        }

        /// <summary>Fits a static collider to a cast iron surface.</summary>
        /// <param name="root">The stationary vessel.</param>
        /// <param name="mesh">The molded surface of the part.</param>
        /// <param name="offset">The position on the vessel.</param>
        /// <param name="iron">The metal finish.</param>
        /// <returns>The shape at its authored contact position.</returns>
        private static Transform SolidPotPart(
            Transform root,
            Mesh mesh,
            Vector3 offset,
            Material iron
        )
        {
            Transform part = Part(root, mesh, offset, iron);
            part.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            return part;
        }

        /// <summary>
        /// Bakes the outer glass, with modeled lips and facets.
        /// </summary>
        /// <param name="name">Name inside the reusable mesh asset.</param>
        /// <param name="profile">Outer rim and glass body rings.</param>
        /// <param name="amber">Whether the flask was cut in facets.</param>
        /// <returns>The finished glass envelope.</returns>
        private static Mesh Shell(string name, Vector2[] profile, bool amber)
        {
            Mesh mesh = VialCavity.CreateVolume(profile);
            if (amber)
            {
                Vector3[] points = mesh.vertices;
                float sector =
                    Mathf.PI * UnitConstants.DiameterFactor / AmberFacets;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 p = points[i];
                    float angle = Mathf.Atan2(p.z, p.x) + Mathf.PI;
                    float face =
                        Mathf.Repeat(angle, sector)
                        - (sector * UnitConstants.Half);
                    float strength = Mathf.Max(0f, 1f - (p.y / GlassShoulder));
                    float relief =
                        AmberRelief
                        * strength
                        * Mathf.Abs(face)
                        / (sector * UnitConstants.Half);
                    points[i] = p + (new Vector3(p.x, 0f, p.z) * relief);
                }

                BakeRelief(mesh, points);
            }

            return FixedRoomRenderBudget.StoreMesh(mesh, name, MeshAsset);
        }

        /// <summary>
        /// Forms cast tool marks in the exterior of the iron.
        /// </summary>
        /// <returns>
        /// The iron vessel with physical relief and thick rim.
        /// </returns>
        private static Mesh ForgedPot()
        {
            Mesh mesh = VialCavity.CreateVolume(PotProfile);
            Vector3[] points = mesh.vertices;
            int exterior = points.Length / PotProfile.Length * ForgeOuterRings;
            for (int i = 0; i < exterior; ++i)
            {
                Vector3 p = points[i];
                Vector3 outward = new Vector3(p.x, 0f, p.z).normalized;
                float angle = Mathf.Atan2(p.z, p.x);
                float strike = Mathf.Cos(
                    (angle * ForgeFacets) + (p.y * ForgeHeight)
                );
                float ripple = Mathf.Sin(p.y * ForgeHeight);
                points[i] = p + (outward * (strike * ripple * ForgeRelief));
            }

            BakeRelief(mesh, points);
            return FixedRoomRenderBudget.StoreMesh(
                mesh,
                nameof(Pot),
                MeshAsset
            );
        }

        /// <summary>Updates the displaced silhouette and tangents.</summary>
        /// <param name="mesh">Mesh receiving the authoring relief.</param>
        /// <param name="points">Positions after the hand-shaped finish.</param>
        private static void BakeRelief(Mesh mesh, Vector3[] points)
        {
            mesh.vertices = points;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// Retrieves a persistent mesh or stores a new profile.
        /// </summary>
        /// <param name="name">Name inside the alchemy mesh asset.</param>
        /// <param name="profile">Rings of the surface of revolution.</param>
        /// <returns>The scene-referenced mesh asset.</returns>
        private static Mesh Mesh(string name, Vector2[] profile)
        {
            return FixedRoomRenderBudget.StoreMesh(
                VialCavity.CreateVolume(profile),
                name,
                MeshAsset
            );
        }

        /// <summary>
        /// Bakes one tapering, crooked foot reused under the pot.
        /// </summary>
        /// <returns>Persistent iron geometry.</returns>
        private static Mesh Foot()
        {
            Vector2[] profile = new Vector2[FootRings];
            for (int i = 0; i < profile.Length; i++)
            {
                float t = (float)i / (profile.Length - 1);
                profile[i] = new Vector2(
                    t * FootHeight,
                    Mathf.Lerp(FootTip, FootShoulder, t)
                );
            }

            Mesh mesh = VialCavity.CreateVolume(profile);
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                float amount = Mathf.InverseLerp(0f, FootHeight, vertices[i].y);
                vertices[i].z +=
                    Mathf.Lerp(FootOut, FootIn, amount)
                    - (Mathf.Sin(amount * Mathf.PI) * FootSway);
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return FixedRoomRenderBudget.StoreMesh(
                mesh,
                nameof(Foot),
                MeshAsset
            );
        }

        /// <summary>
        /// Attaches geometry without creating extra colliders.
        /// </summary>
        /// <param name="parent">The physical carrier.</param>
        /// <param name="mesh">Authored geometry.</param>
        /// <param name="at">The local center or base.</param>
        /// <param name="material">Shared material used by the object.</param>
        /// <returns>The attached visible object.</returns>
        private static Transform Part(
            Transform parent,
            Mesh mesh,
            Vector3 at,
            Material material
        )
        {
            Transform part = Node(mesh.name, parent, at);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                material;
            return part;
        }
    }
}
