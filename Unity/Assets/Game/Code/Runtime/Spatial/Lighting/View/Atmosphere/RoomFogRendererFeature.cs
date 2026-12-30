namespace Project.Spatial.Infrastructure
{
    using Project.Spatial.Constants;
    using UnityEngine.Rendering.Universal;

    /// <summary>
    /// Enables the depth fog pass only while the themed room is visible.
    /// </summary>
    public sealed class RoomFogRendererFeature : FullScreenPassRendererFeature
    {
        /// <inheritdoc/>
        public override void AddRenderPasses(
            ScriptableRenderer renderer,
            ref RenderingData renderingData
        )
        {
            if (
                RoomLightFog.IsActive
                && !renderingData.cameraData.camera.name.EndsWith(
                    RoomFogRendererFeatureConstants.OverlayCamera,
                    System.StringComparison.Ordinal
                )
            )
            {
                base.AddRenderPasses(renderer, ref renderingData);
            }
        }
    }
}
