namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Puzzles;
    using Project.Spatial;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.AlchemyWorkshopLayout;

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
            ParticleSystem splash = ParticleEffectAuthoring.Attach(
                ParticleEffectKind.AlchemySplash,
                rim
            );
            ParticleSystem smoke = ParticleEffectAuthoring.Attach(
                ParticleEffectKind.AlchemySmoke,
                rim
            );
            lab.BindReaction(splash, smoke, CreateGlassBurst(rim));
        }

        /// <summary>Attaches the dormant world-space fragment emitter.</summary>
        internal static ParticleSystem CreateGlassBurst(Transform parent) =>
            ParticleEffectAuthoring.Attach(
                ParticleEffectKind.GlassShards,
                parent
            );

        /// <summary>Attaches the cabinet magic emitter.</summary>
        internal static ParticleSystem CreateBookMagic(Transform frame) =>
            ParticleEffectAuthoring.Attach(ParticleEffectKind.BookMagic, frame);

        /// <summary>
        /// Uses actual faceted fragments for the breaking glass.
        /// </summary>
        /// <param name="particles">The short glass burst.</param>
        internal static void ShapeShards(ParticleSystem particles)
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
    }
}
