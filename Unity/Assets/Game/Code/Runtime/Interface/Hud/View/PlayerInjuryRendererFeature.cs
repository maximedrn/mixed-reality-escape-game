namespace Project.Interface
{
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.Universal;
    using static Project.Interface.Constants.PlayerConditionConstants;

    /// <summary>Composites the active injury after the room's color grading.</summary>
    public sealed class PlayerInjuryRendererFeature
        : FullScreenPassRendererFeature
    {
        private PlayerInjuryCompositePass _composite;

        /// <inheritdoc/>
        public override void Create()
        {
            base.Create();
            this.injectionPoint = InjectionPoint.BeforeRenderingPostProcessing;
            this._composite = new PlayerInjuryCompositePass();
        }

        /// <inheritdoc/>
        public override void AddRenderPasses(
            ScriptableRenderer renderer,
            ref RenderingData renderingData
        )
        {
            if (
                renderingData.cameraData.cameraType != CameraType.Game
                || !PlayerInjuryEffect.TryGetPass(
                    renderingData.cameraData.camera,
                    out Material material,
                    out bool critical
                )
            )
            {
                return;
            }

            if (
                GraphicsSettings.TryGetRenderPipelineSettings(
                    out RenderGraphSettings settings
                ) && settings.enableRenderCompatibilityMode
            )
            {
                this.passMaterial = material;
                this.passIndex = critical ? CriticalPass : BloodPass;
                this.fetchColorBuffer = true;
                base.AddRenderPasses(renderer, ref renderingData);
                return;
            }

            this._composite.renderPassEvent = (RenderPassEvent)
                this.injectionPoint;
            this._composite.Setup(material, critical);
            renderer.EnqueuePass(this._composite);
        }
    }
}
