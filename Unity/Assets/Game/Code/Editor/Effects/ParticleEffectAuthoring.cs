namespace Project.Editor
{
    using System;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Spatial;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Spatial.ParticleEffectKind;

    /// <summary>Builds and attaches the shared particle prefabs.</summary>
    internal static class ParticleEffectAuthoring
    {
        private const string Root = "Assets/Game/Content/Resources/";
        private const string Materials = Root + "Effects/Particles/Materials/";
        private const string MotesShader = "Tohannic/GUI/Magic Motes";
        private const string SoftShader = "Tohannic/Effects/Soft Particle";
        private const string SmokeShader = "Tohannic/Props/Alchemy Smoke";

        private static readonly Color Amber = new(1f, .59f, .26f, .8f);
        private static readonly Color Honey = new(1f, .76f, .42f, .75f);
        private static readonly Color Vapor = new(.8f, .83f, .75f, .7f);

        /// <summary>Writes the templates before rebaking the room.</summary>
        internal static void Bake()
        {
            foreach (
                ParticleEffectKind effect in Enum.GetValues(
                    typeof(ParticleEffectKind)
                )
            )
            {
                Save(effect);
            }

            UpdateGrimoire();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Instantiates a nested prefab for an authored scene.</summary>
        internal static ParticleSystem Attach(
            ParticleEffectKind effect,
            Transform parent
        )
        {
            string path = AssetPath(effect);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                Save(effect);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }

            return (
                (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
            ).GetComponent<ParticleSystem>();
        }

        /// <summary>Identifies an instance of the expected template.</summary>
        internal static bool Uses(Transform node, ParticleEffectKind effect) =>
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                node.gameObject
            ) == AssetPath(effect);

        private static void UpdateGrimoire()
        {
            string path = ArtAssetPathsConstants.GrimoirePrefab;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                using SerializedObject prop = new(
                    root.GetComponentInChildren<GrimoireProp>(true)
                );
                bool changed = Replace(prop, "_motes", GrimoireMotes);
                changed |= Replace(prop, "_dust", GrimoireDust);
                changed |= Replace(prop, "_standDust", LecternDust);
                foreach (
                    ParticleSystem effect in root.GetComponentsInChildren<ParticleSystem>(
                        true
                    )
                )
                {
                    if (
                        effect.name == RoomDecorationConstants.CandleEmbers
                        && !Uses(effect.transform, CandleEmbers)
                    )
                    {
                        RoomDecorationInstaller.AddFireEmbers(
                            effect.transform.parent,
                            true
                        );
                        changed = true;
                    }
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool Replace(
            SerializedObject prop,
            string field,
            ParticleEffectKind effect
        )
        {
            SerializedProperty slot = prop.FindProperty(field);
            ParticleSystem old = slot.objectReferenceValue as ParticleSystem;
            if (!old || Uses(old.transform, effect))
            {
                return false;
            }

            ParticleSystem next = Attach(effect, old.transform.parent);
            next.transform.SetLocalPositionAndRotation(
                old.transform.localPosition,
                old.transform.localRotation
            );
            next.transform.localScale = old.transform.localScale;
            slot.objectReferenceValue = next;
            prop.ApplyModifiedPropertiesWithoutUndo();
            UnityEngine.Object.DestroyImmediate(old.gameObject);
            return true;
        }

        private static string AssetPath(ParticleEffectKind effect) =>
            Root + ParticleEffects.Path(effect) + ".prefab";

        private static void Save(ParticleEffectKind effect)
        {
            string path = AssetPath(effect);
            ArtAssetPaths.EnsureParent(path);
            GameObject root = new(effect.ToString());
            try
            {
                ParticleSystem emitter = root.AddComponent<ParticleSystem>();
                emitter.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmittingAndClear
                );
                Configure(emitter, effect);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void Configure(
            ParticleSystem emitter,
            ParticleEffectKind effect
        )
        {
            Profile profile = Style(effect);
            bool fire = effect is TorchEmbers or CandleEmbers;
            bool room = effect is RoomMist or RoomDust;
            bool wide = effect is GrimoireMotes or GrimoireDust or LecternDust;
            ParticleSystem.MainModule main = emitter.main;
            main.loop =
                fire || room || effect is GrimoireMotes or AlchemyBubbles;
            main.playOnAwake = fire;
            main.useUnscaledTime = wide;
            main.maxParticles = profile.Budget;
            main.duration = 2f;
            main.startColor = profile.Color;
            main.startSize = new ParticleSystem.MinMaxCurve(
                profile.Size * .55f,
                profile.Size
            );
            main.startLifetime = new ParticleSystem.MinMaxCurve(
                profile.Life * .7f,
                profile.Life
            );
            main.startSpeed = new ParticleSystem.MinMaxCurve(
                profile.Speed * .35f,
                profile.Speed
            );
            main.startRotation = new ParticleSystem.MinMaxCurve(
                -Mathf.PI,
                Mathf.PI
            );
            main.gravityModifier = profile.Gravity;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.simulationSpace = room
                ? ParticleSystemSimulationSpace.Local
                : ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = emitter.emission;
            emission.enabled = profile.Rate > 0f || profile.Burst > 0;
            emission.rateOverTime = profile.Rate;
            if (profile.Burst > 0)
            {
                short half = (short)(profile.Burst / 2);
                emission.SetBursts(
                    new[]
                    {
                        new ParticleSystem.Burst(0f, half),
                        new ParticleSystem.Burst(.11f, half),
                    }
                );
            }

            ParticleSystem.ShapeModule shape = emitter.shape;
            shape.enabled = !room;
            shape.shapeType = wide
                ? ParticleSystemShapeType.Box
                : ParticleSystemShapeType.Cone;
            shape.radius = profile.Radius;
            shape.angle = profile.Angle;
            shape.rotation = wide ? Vector3.zero : new Vector3(-90f, 0f, 0f);
            if (wide)
            {
                shape.scale =
                    effect == LecternDust
                        ? new Vector3(.54f, .73f, .45f)
                        : new Vector3(.49f, .16f, .36f);
            }
            if (effect is GlassShards or BookMagic)
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
            }

            ParticleSystem.NoiseModule noise = emitter.noise;
            noise.enabled = profile.Noise > 0f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            noise.strength = profile.Noise;
            noise.frequency = 1.3f;
            noise.scrollSpeed = .22f;
            noise.octaveCount = 1;

            ParticleSystem.SizeOverLifetimeModule size =
                emitter.sizeOverLifetime;
            size.enabled = effect != GlassShards;
            size.size = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, .55f),
                    new Keyframe(.42f, 1f),
                    new Keyframe(
                        1f,
                        effect is AlchemySmoke or RoomMist ? 1.8f : .45f
                    )
                )
            );
            Fade(emitter, fire);

            ParticleSystemRenderer renderer =
                emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = profile.Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.maxParticleSize = profile.Screen;
            if (effect == GlassShards)
            {
                AlchemyFailureArt.ShapeShards(emitter);
            }
        }

        private static void Fade(ParticleSystem emitter, bool fire)
        {
            Gradient color = new();
            color.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(
                        fire ? new Color(.83f, .26f, .12f) : Color.white,
                        1f
                    ),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, .13f),
                    new GradientAlphaKey(.54f, .62f),
                    new GradientAlphaKey(0f, 1f),
                }
            );
            ParticleSystem.ColorOverLifetimeModule module =
                emitter.colorOverLifetime;
            module.enabled = true;
            module.color = color;
        }

        private static Profile Style(ParticleEffectKind effect)
        {
            Material soft = MaterialAsset("Soft", SoftShader);
            Material magic = MaterialAsset("Magic", MotesShader);
            return effect switch
            {
                RoomMist => new(
                    48,
                    .72f,
                    11f,
                    0f,
                    0f,
                    0,
                    0f,
                    .09f,
                    .16f,
                    .08f,
                    0f,
                    Vapor,
                    soft
                ),
                RoomDust => new(
                    160,
                    .013f,
                    9f,
                    0f,
                    0f,
                    0,
                    0f,
                    .024f,
                    .023f,
                    .1f,
                    0f,
                    Vapor,
                    soft
                ),
                TorchEmbers => new(
                    20,
                    .013f,
                    .95f,
                    .37f,
                    6f,
                    0,
                    -.05f,
                    .028f,
                    .025f,
                    .023f,
                    24f,
                    Amber,
                    magic
                ),
                CandleEmbers => new(
                    8,
                    .006f,
                    .65f,
                    .19f,
                    1.6f,
                    0,
                    -.025f,
                    .017f,
                    .016f,
                    .007f,
                    17f,
                    Honey,
                    magic
                ),
                GrimoireMotes => new(
                    28,
                    .021f,
                    1.75f,
                    .19f,
                    10f,
                    0,
                    -.035f,
                    .18f,
                    .038f,
                    .06f,
                    32f,
                    Honey,
                    magic
                ),
                GrimoireDust => new(
                    64,
                    .022f,
                    1.55f,
                    .48f,
                    0f,
                    48,
                    -.045f,
                    .22f,
                    .042f,
                    .06f,
                    37f,
                    Honey,
                    magic
                ),
                LecternDust => new(
                    48,
                    .026f,
                    1.45f,
                    .43f,
                    0f,
                    38,
                    -.04f,
                    .22f,
                    .052f,
                    .06f,
                    35f,
                    Amber,
                    magic
                ),
                BookMagic => new(
                    112,
                    .020f,
                    .65f,
                    .33f,
                    0f,
                    0,
                    -.035f,
                    .11f,
                    .035f,
                    .042f,
                    38f,
                    Honey,
                    magic
                ),
                AlchemyBubbles => new(
                    24,
                    .036f,
                    .7f,
                    .26f,
                    0f,
                    0,
                    -.025f,
                    .05f,
                    .062f,
                    .085f,
                    18f,
                    Vapor,
                    MaterialAsset("Bubble", SoftShader, true)
                ),
                AlchemySplash => new(
                    32,
                    .026f,
                    .65f,
                    1.5f,
                    0f,
                    0,
                    .35f,
                    .06f,
                    .048f,
                    .07f,
                    31f,
                    Vapor,
                    soft
                ),
                AlchemySmoke => new(
                    28,
                    .23f,
                    1.8f,
                    .32f,
                    0f,
                    0,
                    -.007f,
                    .16f,
                    .15f,
                    .065f,
                    32f,
                    AlchemyWorkshopLayout.Soot,
                    MaterialAsset("Cloud", SmokeShader)
                ),
                _ => new(
                    30,
                    .024f,
                    .69f,
                    1.2f,
                    0f,
                    0,
                    .49f,
                    0f,
                    .04f,
                    .035f,
                    70f,
                    Vapor,
                    soft
                ),
            };
        }

        private static Material MaterialAsset(
            string name,
            string shader,
            bool ring = false
        )
        {
            string path = Materials + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                return material;
            }

            ArtAssetPaths.EnsureParent(path);
            material = new Material(Shader.Find(shader));
            if (ring)
            {
                material.SetFloat("_Ring", 1f);
            }

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private readonly struct Profile
        {
            internal Profile(
                int budget,
                float size,
                float life,
                float speed,
                float rate,
                short burst,
                float gravity,
                float noise,
                float screen,
                float radius,
                float angle,
                Color color,
                Material material
            )
            {
                this.Budget = budget;
                this.Size = size;
                this.Life = life;
                this.Speed = speed;
                this.Rate = rate;
                this.Burst = burst;
                this.Gravity = gravity;
                this.Noise = noise;
                this.Screen = screen;
                this.Radius = radius;
                this.Angle = angle;
                this.Color = color;
                this.Material = material;
            }

            internal int Budget { get; }
            internal float Size { get; }
            internal float Life { get; }
            internal float Speed { get; }
            internal float Rate { get; }
            internal short Burst { get; }
            internal float Gravity { get; }
            internal float Noise { get; }
            internal float Screen { get; }
            internal float Radius { get; }
            internal float Angle { get; }
            internal Color Color { get; }
            internal Material Material { get; }
        }
    }
}
