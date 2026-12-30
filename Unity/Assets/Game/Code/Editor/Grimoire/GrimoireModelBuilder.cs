namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Project.Editor.Constants;
    using Project.Interface;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.GrimoireModelBuilderConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Builds reusable mesh and material assets for the physical grimoire and
    /// lectern.
    /// </summary>
    internal static class GrimoireModelBuilder
    {
        private static readonly Color _brassColor = new(
            BrassBrass,
            BrassBrass2,
            BrassBrass3
        );

        private static Mesh _bevel;
        private static Material _wood;
        private static Material _leather;
        private static Material _brass;
        private static Material _paper;
        private static Material _foreEdge;
        private static Material _rune;
        private static Material _magic;

        /// <summary>Gets the button mesh.</summary>
        public static Mesh ButtonMesh => _bevel;

        /// <summary>Gets the button metal.</summary>
        public static Material ButtonMetal { get; private set; }

        /// <summary>Gets the button primary.</summary>
        public static Material ButtonPrimary { get; private set; }

        /// <summary>Creates.</summary>
        /// <returns>The resulting grimoire prop.</returns>
        public static GrimoireProp Create()
        {
            _bevel = SaveMesh(ChamferedRelief, CreateBevel());
            Mesh sheet = SaveMesh(CurvedParchmentLeaf, CreateLeaf());
            Mesh column = CreateColumn();
            Mesh tracery = CreateTracery();
            _wood = CopyMaterial(
                DarkCarvedOak,
                ArtAssetPaths.RoomMaterial(CarvedWood),
                new Color(CreateWood, CreateWood2, CreateWood3)
            );
            _leather = Lit(
                OxLeather,
                new Color(CreateLeather, CreateLeather2, CreateLeather3),
                CreateLeather4,
                CreateLeather5
            );
            _brass = Lit(
                TarnishedBrass,
                _brassColor,
                CreateBrass,
                CreateBrass2
            );
            _paper = Lit(
                IvoryVellum,
                new Color(CreatePaper, CreateWood, CreatePaper2),
                0,
                CreatePaper3
            );
            _leather.SetTexture(BaseMap, Grain(LeatherPoresDissolve, false));
            _paper.SetTexture(BaseMap, Grain(AgedVellumFibers, true));
            _paper.EnableKeyword(EMISSION);
            _paper.SetColor(
                EmissionColor,
                new Color(
                    CreateLeather,
                    CreateSetColorArgument2,
                    CreateLeather4
                )
            );
            _foreEdge = Lit(
                GildedPageEdges,
                new Color(CreateForeEdge, CreateForeEdge2, CreatePaper3),
                CreateForeEdge3,
                BrassBrass
            );
            _rune = Lit(
                EnchantedVerdigris,
                new Color(BrassBrass2, CreateRune, CreateRune2),
                CreateForeEdge2,
                CreateRune3
            );
            _rune.EnableKeyword(EMISSION);
            _rune.SetColor(
                EmissionColor,
                new Color(
                    CreateSetColorArgument1,
                    CreateSetColorArgument22,
                    CreateSetColorArgument3
                )
            );
            EditorUtility.SetDirty(_rune);
            Texture2D dissolve = Grain(MetalDissolveGrain, false, true);
            _wood.SetTexture(BaseMap, Grain(CarvedOakDissolveGrain, false));
            foreach (
                Material material in new[]
                {
                    _leather,
                    _paper,
                    _brass,
                    _foreEdge,
                    _rune,
                    _wood,
                }
            )
            {
                if (
                    material != _leather
                    && material != _paper
                    && material != _wood
                )
                {
                    material.SetTexture(BaseMap, dissolve);
                }

                material.SetFloat(AlphaClip, 1f);
                material.SetFloat(AlphaToMask, 0f);
                material.SetFloat(Cutoff, 0f);
                material.EnableKeyword(ALPHATESTON);
                material.SetOverrideTag(RenderType, TransparentCutout);
                material.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(material);
            }

            ButtonMetal = Lit(
                EngravedBronzeKeys,
                new Color(
                    CreateButtonMetal,
                    CreateButtonMetal2,
                    CreateButtonMetal3
                ),
                CreateButtonMetal4,
                CreateRune2
            );
            ButtonPrimary = Lit(
                OxbloodEnamelKeys,
                new Color(
                    CreateButtonPrimary,
                    CreateSetColorArgument2,
                    CreateButtonPrimary2
                ),
                CreateButtonPrimary3,
                CreateButtonPrimary4
            );

            // Keep the hover variant in the player with black idle emission.
            ButtonMetal.EnableKeyword(EMISSION);
            ButtonPrimary.EnableKeyword(EMISSION);
            _magic = MaterialAsset(
                MagicDust,
                Shader.Find(TohannicGUIMagicMotes)
            );

            GameObject root = new GameObject(EnchantedGrimoireLectern);
            root.transform.localScale = Vector3.one * CreateLocalScale;
            Transform stand = Node(
                root.transform,
                CarvedOakLectern,
                Vector3.zero
            );
            Block(
                stand,
                Plinth,
                new Vector3(0, CreateBlockArgument2, 0),
                new Vector3(
                    CreateBlockArgument1,
                    CreateBlockArgument22,
                    CreateButtonPrimary4
                ),
                _wood
            );
            Block(
                stand,
                PlinthMoulding,
                new Vector3(0, BrassBrass3, 0),
                new Vector3(
                    CreateBlockArgument12,
                    CreateBlockArgument2,
                    CreateForeEdge2
                ),
                _brass
            );
            MeshObject(
                stand,
                TurnedOakShaft,
                column,
                _wood,
                Vector3.up * CreateMeshObjectArgument5,
                Vector3.one
            );
            MeshObject(
                stand,
                GothicBrassTracery,
                tracery,
                _brass,
                new Vector3(0, CreateForeEdge2, -CreateMeshObjectArgument3),
                Vector3.one
            );
            for (int i = 0; i < CreateValue; i++)
            {
                float angle = CreateAngle + (i * CreateAngle2);
                Vector3 radial =
                    Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Vector3 p2 =
                    (radial * CreateRib) + (Vector3.up * CreateForeEdge);
                Transform rib = Block(
                    stand,
                    CarvedRib,
                    p2,
                    new Vector3(CreateRib2, CreateRib3, CreateRib2),
                    _wood
                );
                rib.localRotation = Quaternion.Euler(0, angle, 0);
                Vector3 p3 =
                    (radial * CreateBlockArgument3)
                    + (Vector3.up * CreateBlockArgument32);
                Block(
                    stand,
                    BronzeFoot,
                    p3,
                    new Vector3(
                        CreateBlockArgument22,
                        CreateBlockArgument22,
                        CreateBlockArgument22
                    ),
                    _brass
                );
            }

            for (int i = 0; i < CreateValue2; i++)
            {
                Vector3 p4 = Vector3.up * (BrassBrass2 + (i * CreateLeather5));
                Block(
                    stand,
                    PedestalCollar,
                    p4,
                    new Vector3(
                        CreateBlockArgument13,
                        CreateBlockArgument2,
                        CreateButtonPrimary3
                    ),
                    _brass
                );
            }

            Transform support = Node(
                stand,
                AngledReadingRest,
                new Vector3(0, CreateSupport, 0)
            );
            support.localRotation = Quaternion.Euler(CreateLocalRotation, 0, 0);
            Block(
                support,
                ReadingRest,
                new Vector3(0, -CreateBlockArgument23, CreateBlockArgument33),
                new Vector3(
                    CreateBlockArgument14,
                    CreateBlockArgument24,
                    CreateBlockArgument33
                ),
                _wood
            );
            Block(
                support,
                RetainingLip,
                new Vector3(0, -CreateLeather5, CreateBlockArgument23),
                new Vector3(
                    CreateBlockArgument15,
                    CreateBlockArgument25,
                    CreateBlockArgument22
                ),
                _brass
            );
            for (int i = -1; i <= 1; i += CreateI)
            {
                Block(
                    support,
                    RestEdgeInlay,
                    new Vector3(
                        i * CreateBlockArgument16,
                        0,
                        CreateBlockArgument34
                    ),
                    new Vector3(
                        CreateBlockArgument17,
                        CreateBlockArgument26,
                        CreateBlockArgument35
                    ),
                    _brass
                );
            }

            Transform book = Node(
                root.transform,
                OpenGrimoire,
                new Vector3(0, CreateSupport, 0)
            );
            book.localRotation = support.localRotation;
            Block(
                book,
                ThickLeatherBinding,
                new Vector3(0, 0, CreateBlockArgument25),
                new Vector3(
                    CreateBlockArgument18,
                    CreateBlockArgument27,
                    CreateButtonPrimary2
                ),
                _leather
            );
            Block(
                book,
                BrassSpine,
                new Vector3(0, 0, CreateBlockArgument36),
                new Vector3(
                    CreateBlockArgument19,
                    CreateBlockArgument28,
                    CreateBlockArgument37
                ),
                _brass
            );
            List<Renderer> sigils = new List<Renderer>();
            BuildBookPages(sheet, book, sigils);

            _paper.SetFloat(Cull, 0);
            _paper.SetFloat(ReceiveShadows, 0);
            _paper.EnableKeyword(RECEIVESHADOWSOFF);
            EditorUtility.SetDirty(_paper);
            for (int i = -CreateI; i <= CreateI; i++)
            {
                Block(
                    book,
                    RaisedSpineBand,
                    new Vector3(
                        0,
                        i * CreateBlockArgument215,
                        CreateBlockArgument316
                    ),
                    new Vector3(
                        CreateBlockArgument117,
                        CreateBlockArgument116,
                        CreateStamp2
                    ),
                    _brass
                );
                Transform diamond = Block(
                    book,
                    SpineCrystal,
                    new Vector3(
                        0,
                        i * CreateBlockArgument215,
                        -CreateEdgeGlow2
                    ),
                    new Vector3(CreateZ, CreateZ, CreateBlockArgument314),
                    _rune
                );
                diamond.localRotation = Quaternion.Euler(0, 0, CreateAngle);
                sigils.Add(diamond.GetComponent<Renderer>());
            }

            Transform turning = Node(
                book,
                AnimatedTurningLeaf,
                new Vector3(0, 0, -CreateTurning)
            );
            Material turningPaper = MaterialAsset(
                DoubleSidedTurningVellum,
                Shader.Find(TohannicGUITurningVellum)
            );
            turningPaper.SetTexture(Paper, _paper.GetTexture(BaseMap));
            turningPaper.SetColor(PaperColor, _paper.GetColor(BaseColor));
            EditorUtility.SetDirty(turningPaper);
            MeshObject(
                turning,
                FlexibleParchment,
                sheet,
                turningPaper,
                Vector3.zero,
                Vector3.one
            );
            turning.gameObject.SetActive(false);
            Transform anchor = Node(
                book,
                PageUIAnchor,
                new Vector3(0, 0, -CreateStamp2)
            );
            Transform lightGo = Node(
                root.transform,
                MagicReadingLight,
                new Vector3(0, CreateLightGo, -CreateLightGo2)
            );
            Light light = lightGo.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(
                CreateBlockArgument1,
                CreateColor,
                CreateColor2
            );
            light.intensity = CreateIntensity;
            light.range = CreateRange;
            light.shadows = LightShadows.None;
            ParticleSystem motes = Particles(root.transform, FairyWisps, false);
            ParticleSystem dust = Particles(
                root.transform,
                DispersingGoldenDust,
                true
            );
            ParticleSystem standDust = Particles(
                root.transform,
                DispersingLecternDust,
                true
            );
            standDust.transform.localPosition = Vector3.up * CreateForeEdge;
            ParticleSystem.ShapeModule standShape = standDust.shape;
            standShape.scale = new Vector3(
                CreateButtonPrimary4,
                CreateScale,
                CreatePaper2
            );
            standShape.rotation = Vector3.zero;
            ParticleSystem.EmissionModule standEmission = standDust.emission;
            standEmission.SetBursts(
                new[]
                {
                    new ParticleSystem.Burst(0, (short)CreateAngle),
                    new ParticleSystem.Burst(
                        CreateBlockArgument13,
                        (short)CreateSetBurstsArgument2
                    ),
                    new ParticleSystem.Burst(
                        CreateBlockArgument24,
                        (short)CreateSetBurstsArgument22
                    ),
                }
            );
            ParticleSystem.MainModule standMain = standDust.main;
            standMain.maxParticles = CreateMaxParticles;
            Combine(stand, Lectern, Array.Empty<Renderer>());
            Object.DestroyImmediate(column);
            Object.DestroyImmediate(tracery);
            Combine(
                book,
                Binding,
                sigils
                    .Concat(turning.GetComponentsInChildren<Renderer>(true))
                    .ToArray()
            );
            EditorUtility.SetDirty(_leather);
            EditorUtility.SetDirty(_paper);
            GrimoireProp prop = root.AddComponent<GrimoireProp>();
            prop.Configure(
                (book, stand, turning, anchor),
                (motes, dust, standDust),
                light,
                sigils.ToArray(),
                MaterialAsset(
                    PausePerimeter,
                    Shader.Find(TohannicGUIPauseBoundary)
                )
            );
            string prefabPath = ArtAssetPathsConstants.GrimoirePrefab;
            ArtAssetPaths.EnsureParent(prefabPath);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                prefabPath
            );
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return (
                (GameObject)PrefabUtility.InstantiatePrefab(prefab)
            ).GetComponent<GrimoireProp>();
        }

        /// <summary>Creates bevel.</summary>
        /// <returns>The resulting mesh.</returns>
        internal static Mesh CreateBevel()
        {
            // Four octagonal rings form the bevels, with a planar top and
            // underside.
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> triangles = new List<int>();
            float[] ringDepths = new[]
            {
                -GrainAlpha2,
                -CreateRune2,
                CreateRune2,
                GrainAlpha2,
            };
            for (int ring = 0; ring < CreateValue; ring++)
            {
                float z = ringDepths[ring];
                float h =
                    ring == 0 || ring == CreateValue2
                        ? ParticlesStartColor
                        : GrainAlpha2;
                float b = CreateBevelB;
                Vector2[] outline =
                {
                    new(-h + b, -h),
                    new(h - b, -h),
                    new(h, -h + b),
                    new(h, h - b),
                    new(h - b, h),
                    new(-h + b, h),
                    new(-h, h - b),
                    new(-h, -h + b),
                };
                foreach (Vector2 p in outline)
                {
                    vertices.Add(new Vector3(p.x, p.y, z));
                    uv.Add(p + (Vector2.one * GrainAlpha2));
                }
            }

            for (int r = 0; r < CreateValue2; r++)
            {
                for (int i = 0; i < CreateBevelValue; i++)
                {
                    int a = (r * CreateBevelValue) + i,
                        b =
                            (r * CreateBevelValue)
                            + ((i + 1) % CreateBevelValue),
                        c = b + CreateBevelValue,
                        d = a + CreateBevelValue;
                    triangles.AddRange(new[] { a, b, c, a, c, d });
                }
            }

            for (int i = 1; i < CreateBevelValue2; i++)
            {
                triangles.AddRange(
                    new[]
                    {
                        0,
                        i + 1,
                        i,
                        ParticlesRateOverTime,
                        ParticlesRateOverTime + i,
                        CreateBevelAddRangeArgument1 + i,
                    }
                );
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Computes particles.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="burst">Whether to use burst.</param>
        /// <returns>The resulting particle system.</returns>
        private static ParticleSystem Particles(
            Transform parent,
            string name,
            bool burst
        )
        {
            Transform node = Node(
                parent,
                name,
                new Vector3(0, ParticlesNode, -ParticlesNode2)
            );
            ParticleSystem ps = node.gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = !burst;
            main.duration = burst ? ParticlesDuration : ParticlesDuration2;
            main.startLifetime = burst switch
            {
                true => new ParticleSystem.MinMaxCurve(
                    ParticlesStartLifetime,
                    ParticlesStartLifetime2
                ),
                false => new ParticleSystem.MinMaxCurve(
                    ParticlesStartLifetime3,
                    ParticlesStartLifetime4
                ),
            };
            main.startSpeed = burst switch
            {
                true => new ParticleSystem.MinMaxCurve(
                    CreateSetColorArgument1,
                    ParticlesStartSpeed
                ),
                false => new ParticleSystem.MinMaxCurve(
                    ParticlesStartSpeed2,
                    CreateButtonMetal2
                ),
            };
            main.startSize = burst switch
            {
                true => new ParticleSystem.MinMaxCurve(
                    ParticlesStartSize,
                    CreateStamp2
                ),
                false => new ParticleSystem.MinMaxCurve(
                    CreateLeaf2,
                    ParticlesStartSize2
                ),
            };
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(
                    ParticlesStartColor,
                    1f,
                    CreateSetColorArgument22,
                    ParticlesStartColor2
                ),
                new Color(
                    1f,
                    CreateSetColorArgument22,
                    CreateForeEdge3,
                    ParticlesStartColor3
                )
            );
            main.maxParticles = burst
                ? ParticlesMaxParticles
                : ParticlesMaxParticles2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = burst ? 0 : ParticlesRateOverTime;
            if (burst)
            {
                emission.SetBursts(
                    new[]
                    {
                        new ParticleSystem.Burst(
                            0,
                            (short)ParticlesSetBurstsArgument2
                        ),
                        new ParticleSystem.Burst(
                            CreateBlockArgument13,
                            (short)ParticlesSetBurstsArgument22
                        ),
                        new ParticleSystem.Burst(
                            CreateBlockArgument24,
                            (short)ParticlesSetBurstsArgument23
                        ),
                    }
                );
            }

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(
                CreateSetColorArgument22,
                CreateBlockArgument214,
                ParticlesScale
            );
            shape.rotation = new Vector3(CreateLocalRotation, 0, 0);
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = burst ? CreateButtonMetal : CreateBlockArgument3;
            noise.frequency = ParticlesStartColor2;
            noise.scrollSpeed = ParticlesScrollSpeed;
            ParticleSystem.VelocityOverLifetimeModule velocity =
                ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(CreateButtonMetal2);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(
                1,
                new AnimationCurve(
                    new Keyframe(0, 0),
                    new Keyframe(CreateBlockArgument3, 1),
                    new Keyframe(CreateIntensity, ParticlesStartLifetime),
                    new Keyframe(1, 0)
                )
            );
            ParticleSystemRenderer renderer =
                ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _magic;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        /// <summary>Computes node.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="position">The position used by the operation.</param>
        /// <returns>The resulting transform.</returns>
        private static Transform Node(
            Transform parent,
            string name,
            Vector3 position
        )
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        /// <summary>Computes block.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="p">The p.</param>
        /// <param name="size">The size.</param>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        /// <returns>The resulting transform.</returns>
        private static Transform Block(
            Transform parent,
            string name,
            Vector3 p,
            Vector3 size,
            Material material
        ) => MeshObject(parent, name, _bevel, material, p, size);

        /// <summary>Computes mesh object.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="mat">The mat.</param>
        /// <param name="p">The p.</param>
        /// <param name="size">The size.</param>
        /// <returns>The resulting transform.</returns>
        private static Transform MeshObject(
            Transform parent,
            string name,
            Mesh mesh,
            Material mat,
            Vector3 p,
            Vector3 size
        )
        {
            Transform t = Node(parent, name, p);
            t.localScale = size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return t;
        }

        /// <summary>Computes combine.</summary>
        /// <param name="root">The root of the object hierarchy.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="excluded">The excluded.</param>
        private static void Combine(
            Transform root,
            string name,
            Renderer[] excluded
        )
        {
            IGrouping<Material, MeshRenderer>[] groups =
                root.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(renderer => !excluded.Contains(renderer))
                    .GroupBy(renderer => renderer.sharedMaterial)
                    .ToArray();
            foreach (IGrouping<Material, MeshRenderer> group in groups)
            {
                MeshRenderer[] renderers = group.ToArray();
                CombineInstance[] instances = renderers
                    .Select(renderer => new CombineInstance
                    {
                        mesh = renderer.GetComponent<MeshFilter>().sharedMesh,
                        transform =
                            root.worldToLocalMatrix
                            * renderer.transform.localToWorldMatrix,
                    })
                    .ToArray();
                Mesh mesh = new Mesh();
                mesh.CombineMeshes(instances, true, true);
                mesh.RecalculateBounds();
                Mesh saved = SaveMesh(name + Value + group.Key.name, mesh);
                Transform merged = MeshObject(
                    root,
                    group.Key.name,
                    saved,
                    group.Key,
                    Vector3.zero,
                    Vector3.one
                );
                if (group.Key == _paper)
                {
                    MeshRenderer renderer = merged.GetComponent<MeshRenderer>();
                    renderer.receiveShadows = false;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                foreach (MeshRenderer renderer in renderers)
                {
                    Object.DestroyImmediate(renderer.gameObject);
                }
            }
        }

        /// <summary>Computes grain.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="parchment">Whether to use parchment.</param>
        /// <param name="neutral">Whether to use neutral.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D Grain(
            string name,
            bool parchment,
            bool neutral = false
        )
        {
            string path = ArtAssetPaths.GrimoireTexture(name);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture)
            {
                return texture;
            }

            const int size = GrainSize;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float broad = Mathf.PerlinNoise(
                        x * GrainBroad,
                        y * GrainBroad
                    );
                    float pores = Mathf.PerlinNoise(
                        x * GrainPores,
                        y * GrainPores
                    );
                    float fibers = Mathf.PerlinNoise(
                        x * GrainFibers,
                        y * GrainFibers2
                    );
                    float edge =
                        Mathf.Min(
                            Mathf.Min(x, size - 1 - x),
                            Mathf.Min(y, size - 1 - y)
                        ) / (float)size;
                    float age = Mathf.SmoothStep(
                        GrainAge,
                        1f,
                        Mathf.Clamp01(edge * GrainAge2)
                    );
                    float value = parchment switch
                    {
                        true => (
                            GrainValue
                            + (broad * GrainValue2)
                            + (fibers * CreateMeshObjectArgument5)
                        ) * age,
                        false => GrainValue3
                            + (broad * GrainValue4)
                            + (pores * BrassBrass2),
                    };
                    if (neutral)
                    {
                        value = 1f;
                    }

                    float alpha = Mathf.Clamp01(
                        (
                            (
                                Mathf.PerlinNoise(
                                    x * CreateBlockArgument25,
                                    y * CreateBlockArgument25
                                ) - CreateBlockArgument3
                            ) * GrainAlpha
                        ) + ((pores - GrainAlpha2) * ParticlesScale)
                    );
                    pixels[(y * size) + x] = new Color(
                        value,
                        value,
                        value,
                        alpha
                    );
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            ArtAssetPaths.EnsureParent(path);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        /// <summary>Computes material asset.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="shader">The shader.</param>
        /// <returns>The resulting material.</returns>
        private static Material MaterialAsset(string name, Shader shader)
        {
            string path = ArtAssetPaths.GrimoireMaterial(name);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                ArtAssetPaths.EnsureParent(path);
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>Computes lit.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="color">The color.</param>
        /// <param name="metallic">The metallic.</param>
        /// <param name="smoothness">The smoothness.</param>
        /// <returns>The resulting material.</returns>
        private static Material Lit(
            string name,
            Color color,
            float metallic,
            float smoothness
        )
        {
            Material m = MaterialAsset(
                name,
                Shader.Find(UniversalRenderPipelineLit)
            );
            m.SetColor(BaseColor, color);
            m.SetFloat(Metallic, metallic);
            m.SetFloat(Smoothness, smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Copies material.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="tint">The tint.</param>
        /// <returns>The resulting material.</returns>
        private static Material CopyMaterial(
            string name,
            string source,
            Color tint
        )
        {
            Material sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                source
            );
            Material m = MaterialAsset(name, sourceMaterial.shader);
            m.CopyPropertiesFromMaterial(sourceMaterial);
            m.SetColor(BaseColor, tint);
            m.SetTextureScale(BaseMap, Vector2.one);
            m.SetTextureScale(BumpMap, Vector2.one);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Saves mesh.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <returns>The resulting mesh.</returns>
        private static Mesh SaveMesh(string name, Mesh mesh)
        {
            string path = ArtAssetPaths.GrimoireMesh(name);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (!existing)
            {
                ArtAssetPaths.EnsureParent(path);
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Creates column.</summary>
        /// <returns>The resulting mesh.</returns>
        private static Mesh CreateColumn()
        {
            Vector2[] profile =
            {
                new(CreateBlockArgument3, 0),
                new(CreateBlockArgument3, CreateLeather2),
                new(CreateColumnProfile, CreateColumnProfile2),
                new(CreateColumnProfile3, CreateColumnProfile4),
                new(CreateButtonMetal2, CreateButtonMetal2),
                new(CreateColumnProfile5, CreateSetColorArgument1),
                new(CreateColumnProfile6, CreateWood3),
                new(BrassBrass3, CreateColumnProfile7),
                new(BrassBrass3, CreateColumnProfile8),
                new(CreateColumnProfile9, CreateColumnProfile10),
                new(CreateColumnProfile11, GrainValue),
                new(CreateButtonMetal2, CreateColumnProfile12),
                new(CreateColumnProfile13, CreateRib3),
                new(CreateBlockArgument3, CreateColumnProfile14),
                new(CreateBlockArgument3, CreateColumnProfile15),
            };
            const int sides = CreateColumnSides;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> indices = new List<int>();
            for (int ring = 0; ring < profile.Length; ring++)
            {
                for (int side = 0; side <= sides; side++)
                {
                    float a = side * Mathf.PI * CreateI / sides;
                    vertices.Add(
                        new Vector3(
                            Mathf.Sin(a) * profile[ring].x,
                            profile[ring].y,
                            Mathf.Cos(a) * profile[ring].x
                        )
                    );
                    uv.Add(new Vector2((float)side / sides, profile[ring].y));
                    if (ring < profile.Length - 1 && side < sides)
                    {
                        int i = (ring * (sides + 1)) + side;
                        indices.AddRange(
                            new[]
                            {
                                i,
                                i + 1,
                                i + sides + 1,
                                i + 1,
                                i + sides + CreateI,
                                i + sides + 1,
                            }
                        );
                    }
                }
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Creates tracery.</summary>
        /// <returns>The resulting mesh.</returns>
        private static Mesh CreateTracery()
        {
            List<Vector3> vertices = new List<Vector3>();
            List<int> indices = new List<int>();
            for (int side = -1; side <= 1; side += CreateI)
            {
                const int segments = ParticlesRateOverTime;
                int start = vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float t = (float)i / segments;
                    float x = side * CreateTraceryX * Mathf.Sin(t * Mathf.PI);
                    float y = CreateLeather5 * t;
                    AddTraceryRing(i, segments, start, x, y);
                }
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;

            void AddTraceryRing(
                int i,
                int segments,
                int start,
                float x,
                float y
            )
            {
                for (int j = 0; j < CreateTraceryValue; j++)
                {
                    float a = j * Mathf.PI / CreateValue2;
                    float pointZ =
                        -CreateEdgeGlow3
                        - (
                            GrimoireModelBuilderConstants.CreateLeaf
                            * Mathf.Sin(a)
                        );
                    vertices.Add(
                        new Vector3(
                            x
                                + (
                                    GrimoireModelBuilderConstants.CreateLeaf
                                    * Mathf.Cos(a)
                                ),
                            y,
                            pointZ
                        )
                    );
                    if (i < segments)
                    {
                        int k = start + (i * CreateTraceryValue) + j,
                            l =
                                start
                                + (i * CreateTraceryValue)
                                + ((j + 1) % CreateTraceryValue);
                        indices.AddRange(
                            new[]
                            {
                                k,
                                l,
                                l + CreateTraceryValue,
                                k,
                                l + CreateTraceryValue,
                                k + CreateTraceryValue,
                            }
                        );
                    }
                }
            }
        }

        /// <summary>Creates leaf.</summary>
        /// <returns>The resulting mesh.</returns>
        private static Mesh CreateLeaf()
        {
            const int columns = ParticlesRateOverTime,
                rows = CreateLeafRows;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    float u = (float)column / columns,
                        v = (float)row / rows;
                    float x = CreateBlockArgument110 * u;
                    float y = (v - GrainAlpha2) * CreateLeafY;
                    float z =
                        (CreateStamp4 * Mathf.Exp(-u * CreateLeafZ))
                        - (CreateStamp4 * Mathf.Sin(u * Mathf.PI));
                    vertices.Add(new Vector3(x, y, z));
                    uv.Add(new Vector2(u, v));
                    if (row < rows && column < columns)
                    {
                        int a = (row * (columns + 1)) + column;
                        triangles.AddRange(
                            new[]
                            {
                                a,
                                a + columns + 1,
                                a + 1,
                                a + 1,
                                a + columns + 1,
                                a + columns + CreateI,
                            }
                        );
                    }
                }
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Creates the two visible vellum page stacks and their ornaments.
        /// </summary>
        /// <param name="sheet">The sheet.</param>
        /// <param name="book">The book.</param>
        /// <param name="sigils">The sigils.</param>
        private static void BuildBookPages(
            Mesh sheet,
            Transform book,
            List<Renderer> sigils
        )
        {
            for (int side = -1; side <= 1; side += CreateI)
            {
                float cx = side * CreateCx;
                Block(
                    book,
                    BoundVellumBlock,
                    new Vector3(cx, 0, CreateBlockArgument38),
                    new Vector3(
                        CreateBlockArgument110,
                        CreateBlockArgument29,
                        CreateBlockArgument39
                    ),
                    _foreEdge
                );
                for (int line = 0; line < CreateValue3; line++)
                {
                    float z = CreateZ + (line * CreateZ2);
                    Block(
                        book,
                        IndividualGiltLeafEdge,
                        new Vector3(cx, side * CreateBlockArgument210, z),
                        new Vector3(
                            CreateBlockArgument111,
                            CreateBlockArgument211,
                            CreateBlockArgument310
                        ),
                        _paper
                    );
                    Block(
                        book,
                        IndividualGiltForeEdge,
                        new Vector3(side * CreateBlockArgument112, 0, z),
                        new Vector3(
                            CreateBlockArgument211,
                            CreateBlockArgument212,
                            CreateBlockArgument310
                        ),
                        _paper
                    );
                    Block(
                        book,
                        IndividualGiltHeadEdge,
                        new Vector3(cx, -side * CreateBlockArgument210, z),
                        new Vector3(
                            CreateBlockArgument111,
                            CreateBlockArgument211,
                            CreateBlockArgument310
                        ),
                        _paper
                    );
                }

                Transform leaf = MeshObject(
                    book,
                    CurvedWritingSurface,
                    sheet,
                    _paper,
                    new Vector3(
                        side * GrimoireModelBuilderConstants.CreateLeaf,
                        0,
                        -CreateLeaf2
                    ),
                    new Vector3(side, 1, 1)
                );

                // The left leaf uses mirrored geometry; keep the material
                // double sided.
                leaf.GetComponent<MeshRenderer>().shadowCastingMode =
                    ShadowCastingMode.TwoSided;
                for (int end = -1; end <= 1; end += CreateI)
                {
                    Block(
                        book,
                        ForgedProtectiveCorner,
                        new Vector3(
                            side * CreateBlockArgument113,
                            end * CreateBlockArgument213,
                            CreateBlockArgument311
                        ),
                        new Vector3(
                            CreateBlockArgument114,
                            CreateButtonPrimary2,
                            CreateBlockArgument312
                        ),
                        _brass
                    );
                    Block(
                        book,
                        EngravedCornerInlay,
                        new Vector3(
                            side * CreateBlockArgument113,
                            end * CreateBlockArgument213,
                            -CreateBlockArgument313
                        ),
                        new Vector3(
                            CreateBlockArgument35,
                            CreateBlockArgument35,
                            CreateBlockArgument314
                        ),
                        _rune
                    );
                    sigils.Add(
                        book.GetChild(book.childCount - 1)
                            .GetComponent<Renderer>()
                    );
                    for (int j = 0; j < CreateValue2; j++)
                    {
                        Transform stamp = Block(
                            book,
                            BindingStud,
                            new Vector3(
                                side * (CreateStamp - (j * CreateStamp2)),
                                end * CreateStamp3,
                                CreateStamp4
                            ),
                            new Vector3(CreateLeaf2, CreateLeaf2, CreateLeaf2),
                            _brass
                        );
                        stamp.localRotation = Quaternion.Euler(
                            0,
                            0,
                            CreateAngle
                        );
                    }
                }

                Block(
                    book,
                    GildedLongBorder,
                    new Vector3(
                        side * CreateBlockArgument115,
                        0,
                        CreateBlockArgument315
                    ),
                    new Vector3(
                        CreateBlockArgument116,
                        CreateBlockArgument214,
                        CreateStamp2
                    ),
                    _brass
                );
                Transform edgeGlow = Block(
                    book,
                    EnchantedEdgeInlay,
                    new Vector3(side * CreateEdgeGlow, 0, CreateEdgeGlow2),
                    new Vector3(
                        CreateEdgeGlow3,
                        CreateEdgeGlow4,
                        CreateEdgeGlow3
                    ),
                    _rune
                );
                sigils.Add(edgeGlow.GetComponent<Renderer>());
                for (int end = -1; end <= 1; end += CreateI)
                {
                    Transform topGlow = Block(
                        book,
                        EnchantedHeadInlay,
                        new Vector3(
                            side * CreateSetColorArgument1,
                            end * CreateTopGlow,
                            CreateEdgeGlow2
                        ),
                        new Vector3(
                            CreateLeather5,
                            CreateEdgeGlow3,
                            CreateEdgeGlow3
                        ),
                        _rune
                    );
                    sigils.Add(topGlow.GetComponent<Renderer>());
                }
            }
        }
    }
}
