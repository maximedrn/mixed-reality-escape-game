namespace Project.Interface
{
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.RenderGraphModule;
    using UnityEngine.Rendering.RenderGraphModule.Util;
    using UnityEngine.Rendering.Universal;
    using static Project.Interface.Constants.PlayerConditionConstants;

    /// <summary>Composites injury into the eye colors before final output.</summary>
    internal sealed class PlayerInjuryCompositePass : ScriptableRenderPass
    {
        private const string PassName = "Injury composite";
        private Material _material;
        private int _pass;

        internal void Setup(Material material, bool critical)
        {
            this._material = material;
            this._pass = critical ? CriticalPass : BloodPass;
            this.requiresIntermediateTexture = true;
        }

        /// <inheritdoc/>
        public override void RecordRenderGraph(
            RenderGraph graph,
            ContextContainer frame
        )
        {
            var resources = frame.Get<UniversalResourceData>();
            var source = resources.activeColorTexture;
            if (resources.isActiveTargetBackBuffer || !source.IsValid())
            {
                return;
            }

            // Preserve the eye array and hand the composed color to URP.
            // Blending on an imported swapchain image can load a cleared tile.
            var desc = graph.GetTextureDesc(source);
            desc.name = PassName;
            desc.clearBuffer = false;
            desc.msaaSamples = MSAASamples.None;
            desc.bindTextureMS = false;
            var destination = graph.CreateTexture(desc);
            graph.AddBlitPass(
                new RenderGraphUtils.BlitMaterialParameters(
                    source,
                    destination,
                    this._material,
                    this._pass
                ),
                passName: PassName
            );
            resources.cameraColor = destination;
        }
    }
}
