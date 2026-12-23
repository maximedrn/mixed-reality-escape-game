using System.Collections.Generic;
using RoomGeneration.Materials;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace RoomGeneration.Items.Interactions
{
    public sealed class InteractionOutlineFeature : ScriptableRendererFeature
    {
        private OutlinePass _pass;

        public override void Create()
        {
            _pass = new OutlinePass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType == CameraType.Game && InteractionGlow.Renderers.Count > 0)
            {
                renderer.EnqueuePass(_pass);
            }
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private const int GlobalMaskPass = 0;
            private const int LocalMaskPass = 1;
            private const int CompositePass = 2;

            private readonly Plane[] _frustum = new Plane[6];
            private readonly List<(MeshRenderer Renderer, Material Material, int SubMeshes, int Pass)> _visible = new();

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                Camera camera = cameraData.camera;
                CollectVisible(camera);

                if (_visible.Count == 0 || !resources.cameraDepthTexture.IsValid())
                {
                    return;
                }

                var descriptor = new TextureDesc(cameraData.cameraTargetDescriptor)
                {
                    name = "Item silhouette mask",
                    colorFormat = GraphicsFormat.R8_UNorm,
                    depthBufferBits = DepthBits.None,
                    msaaSamples = MSAASamples.None,
                    bindTextureMS = false,
                    memoryless = RenderTextureMemoryless.None,
                    filterMode = FilterMode.Point,
                    clearBuffer = true,
                    clearColor = Color.clear,
                };
                TextureHandle mask = renderGraph.CreateTexture(descriptor);

                using (var builder = renderGraph.AddRasterRenderPass<MaskData>("Item silhouettes", out var pass))
                {
                    pass.Draws.Clear();
                    pass.Draws.AddRange(_visible);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.SetRenderFunc(
                        static (MaskData data, RasterGraphContext context) =>
                        {
                            foreach (var draw in data.Draws)
                            {
                                for (int subMesh = 0; subMesh < draw.SubMeshes; subMesh++)
                                {
                                    context.cmd.DrawRenderer(draw.Renderer, draw.Material, subMesh, draw.Pass);
                                }
                            }
                        }
                    );
                }

                using (var builder = renderGraph.AddRasterRenderPass<CompositeData>("Item outlines", out var pass))
                {
                    pass.Mask = mask;
                    pass.Material = InteractionMaterials.GlowFor(ItemCapabilities.Manipulable);
                    builder.UseTexture(mask);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(
                        static (CompositeData data, RasterGraphContext context) =>
                        {
                            Blitter.BlitTexture(
                                context.cmd,
                                data.Mask,
                                new Vector4(1f, 1f, 0f, 0f),
                                data.Material,
                                CompositePass
                            );
                        }
                    );
                }
            }

            private void CollectVisible(Camera camera)
            {
                _visible.Clear();
                // The center-eye frustum can exclude an item visible to one eye.
                bool cullBounds = !camera.stereoEnabled;
                if (cullBounds)
                {
                    GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
                }

                foreach (var (renderer, glow) in InteractionGlow.Renderers)
                {
                    if (
                        !renderer
                        || !renderer.enabled
                        || renderer.forceRenderingOff
                        || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly
                        || !renderer.gameObject.activeInHierarchy
                        || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0
                        || (cullBounds && !GeometryUtility.TestPlanesAABB(_frustum, renderer.bounds))
                    )
                    {
                        continue;
                    }

                    _visible.Add(
                        (renderer, glow.Material, glow.SubMeshes, glow.Local ? LocalMaskPass : GlobalMaskPass)
                    );
                }
            }

            private sealed class MaskData
            {
                public List<(MeshRenderer Renderer, Material Material, int SubMeshes, int Pass)> Draws { get; } = new();
            }

            private sealed class CompositeData
            {
                public TextureHandle Mask { get; set; }
                public Material Material { get; set; }
            }
        }
    }
}
