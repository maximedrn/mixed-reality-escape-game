namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.AlchemyWorkshopLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Authors the restrained localized reaction in the approved set.
    /// </summary>
    internal static class AlchemyFailureArt
    {
        /// <summary>Attaches reusable splash and smoke emitters.</summary>
        /// <param name="rim">The opening of the cauldron.</param>
        /// <param name="lab">The owner of mixture state.</param>
        internal static void Bind(Transform rim, AlchemyLab lab)
        {
            ParticleSystem splash = Emitter(rim, false);
            ParticleSystem smoke = Emitter(rim, true);
            lab.BindReaction(splash, smoke, CreateGlassBurst(rim));
        }

        /// <summary>Builds the shared glass break effect.</summary>
        /// <param name="parent">The attachment in the calibrated room.</param>
        /// <returns>The dormant world-space fragment emitter.</returns>
        internal static ParticleSystem CreateGlassBurst(Transform parent)
        {
            ParticleSystem shards = Emitter(parent, false);
            ParticleSystem.MainModule fragments = shards.main;
            fragments.startSpeed = ShardSpeed;
            fragments.startColor = ShardTint;
            ParticleSystem.ShapeModule scatter = shards.shape;
            scatter.shapeType = ParticleSystemShapeType.Sphere;
            scatter.radius = SplashSize;
            ShapeShards(shards);
            return shards;
        }

        /// <summary>
        /// Builds a world-space emitter without idle emission.
        /// </summary>
        /// <param name="rim">Attachment on the pot lip.</param>
        /// <param name="smoke">Whether the particles expand and fade.</param>
        /// <returns>The dormant short burst effect.</returns>
        private static ParticleSystem Emitter(Transform rim, bool smoke)
        {
            Transform source = Node(
                smoke ? nameof(Soot) : nameof(SplashSize),
                rim,
                Vector3.zero
            );
            source.localRotation = Quaternion.LookRotation(
                Vector3.up,
                Vector3.forward
            );
            ParticleSystem particles =
                source.gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = ReactionBudget;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = smoke ? SmokeSize : SplashSize;
            main.startLifetime = smoke ? SmokeLife : SplashLife;
            main.startSpeed = smoke ? SmokeSpeed : SplashSpeed;
            main.startColor = smoke ? Soot : Color.white;
            main.gravityModifier = smoke ? 0f : SplashGravity;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = smoke ? SmokeAngle : BurstAngle;
            shape.radius = SmokeRadius;
            ParticleSystemRenderer renderer =
                source.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = smoke
                ? Cloud()
                : Load<Material>(DisturbedMix);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (smoke)
            {
                Disperse(particles);
            }

            return particles;
        }

        /// <summary>
        /// Uses actual faceted fragments for the breaking glass.
        /// </summary>
        /// <param name="particles">The short glass burst.</param>
        private static void ShapeShards(ParticleSystem particles)
        {
            float half = UnitConstants.Half;
            Mesh shard = new()
            {
                vertices = new[]
                {
                    new Vector3(-half, -half, 0f),
                    new Vector3(half, -ShardWidth, 0f),
                    new Vector3(0f, half, 0f),
                    new Vector3(0f, 0f, ShardWidth),
                },
                triangles = ShardFaces,
            };
            shard.RecalculateNormals();
            shard.RecalculateBounds();
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                ShardMaterial
            );
            if (!material)
            {
                material = new Material(
                    Shader.Find(Constants.CandleArtConstants.LitShader)
                );
                material.color = ShardTint;
                AssetDatabase.CreateAsset(material, ShardMaterial);
            }

            ParticleSystemRenderer renderer =
                particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = FixedRoomRenderBudget.StoreMesh(
                shard,
                nameof(ShapeShards),
                MeshAsset
            );
            renderer.sharedMaterial = material;
        }

        /// <summary>
        /// Gets the persistent material shared by each plume.
        /// </summary>
        /// <returns>The lightweight cloud material.</returns>
        private static Material Cloud()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                SmokeMaterial
            );
            if (!material)
            {
                material = new Material(Shader.Find(SmokeShader));
                AssetDatabase.CreateAsset(material, SmokeMaterial);
            }

            return material;
        }

        /// <summary>
        /// Widens and fades the smoke as it leaves the cauldron.
        /// </summary>
        /// <param name="particles">The localized smoke emitter.</param>
        private static void Disperse(ParticleSystem particles)
        {
            ParticleSystem.SizeOverLifetimeModule size =
                particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(
                1f,
                AnimationCurve.Linear(
                    0f,
                    SmokeExpansion.x,
                    1f,
                    SmokeExpansion.y
                )
            );
            ParticleSystem.ColorOverLifetimeModule color =
                particles.colorOverLifetime;
            color.enabled = true;
            Gradient tint = new();
            tint.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(SmokeDensity, SmokeRise),
                    new GradientAlphaKey(0f, 1f),
                }
            );
            color.color = tint;
        }
    }
}
