using BorrowedBody.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BorrowedBody.Rendering
{
    /// <summary>
    /// URP 17.7 Render Graph feature that renders ResonanceOutline (R) and TargetHighlight (G)
    /// Rendering Layer Masks into a graph-derived temporary mask texture, then composites outer silhouette edges.
    /// </summary>
    public sealed class ResonanceOutlineRendererFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public sealed class Settings
        {
            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingTransparents;
            public Material maskMaterial;
            public Material compositeMaterial;
            public Color resonanceColor = new Color(0.35f, 0.85f, 1.0f, 0.85f);
            public Color targetColor = new Color(1.0f, 0.84f, 0.30f, 1.0f);
            [Range(1f, 5f)] public float outlineThickness = 2.0f;
        }

        [SerializeField] private Settings settings = new Settings();
        private ResonanceOutlinePass _pass;

        public Settings FeatureSettings => settings;

        public override void Create()
        {
            _pass = new ResonanceOutlinePass(settings)
            {
                renderPassEvent = settings.passEvent
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (settings.maskMaterial == null || settings.compositeMaterial == null)
                return;

            var camType = renderingData.cameraData.cameraType;
            if (camType == CameraType.Preview || camType == CameraType.Reflection)
                return;

            _pass.renderPassEvent = settings.passEvent;
            renderer.EnqueuePass(_pass);
        }

        private sealed class ResonanceOutlinePass : ScriptableRenderPass
        {
            private static readonly ShaderTagId s_UniversalForward = new ShaderTagId("UniversalForward");
            private static readonly ShaderTagId s_UniversalForwardOnly = new ShaderTagId("UniversalForwardOnly");
            private static readonly int s_ResonanceColorId = Shader.PropertyToID("_ResonanceColor");
            private static readonly int s_TargetColorId = Shader.PropertyToID("_TargetColor");
            private static readonly int s_OutlineThicknessId = Shader.PropertyToID("_OutlineThickness");

            private readonly Settings _settings;

            private sealed class MaskPassData
            {
                public RendererListHandle ResonanceList;
                public RendererListHandle TargetList;
            }

            private sealed class CompositePassData
            {
                public TextureHandle MaskTexture;
                public Material CompositeMaterial;
                public Color ResonanceColor;
                public Color TargetColor;
                public float OutlineThickness;
            }

            public ResonanceOutlinePass(Settings settings)
            {
                _settings = settings;
                profilingSampler = new ProfilingSampler("BorrowedBody.ResonanceOutline");
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
                UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
                UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();

                if (!resourceData.activeColorTexture.IsValid())
                    return;

                // Graph-derived descriptor (only override format, depth, MSAA, clear, name).
                TextureDesc maskDesc = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
                maskDesc.name = "BorrowedBody_OutlineMask";
                maskDesc.colorFormat = GraphicsFormat.R8G8_UNorm;
                maskDesc.depthBufferBits = DepthBits.None;
                maskDesc.msaaSamples = MSAASamples.None;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.black;

                TextureHandle maskTexture = renderGraph.CreateTexture(maskDesc);

                // Pass 1: Draw Resonance (R) and Best Target (G) objects into mask using Rendering Layer Masks.
                using (var builder = renderGraph.AddRasterRenderPass<MaskPassData>("ResonanceOutlineMask", out var passData, profilingSampler))
                {
                    SortingSettings sorting = new SortingSettings(cameraData.camera)
                    {
                        criteria = SortingCriteria.CommonOpaque
                    };

                    DrawingSettings resDraw = new DrawingSettings(s_UniversalForward, sorting)
                    {
                        overrideMaterial = _settings.maskMaterial,
                        overrideMaterialPassIndex = 0,
                        perObjectData = PerObjectData.None
                    };
                    resDraw.SetShaderPassName(1, s_UniversalForwardOnly);

                    DrawingSettings targetDraw = new DrawingSettings(s_UniversalForward, sorting)
                    {
                        overrideMaterial = _settings.maskMaterial,
                        overrideMaterialPassIndex = 1,
                        perObjectData = PerObjectData.None
                    };
                    targetDraw.SetShaderPassName(1, s_UniversalForwardOnly);

                    FilteringSettings resFilter = new FilteringSettings(RenderQueueRange.all)
                    {
                        renderingLayerMask = PhysicsLayers.ResonanceOutlineMask
                    };

                    FilteringSettings targetFilter = new FilteringSettings(RenderQueueRange.all)
                    {
                        renderingLayerMask = PhysicsLayers.TargetHighlightMask
                    };

                    var resParams = new RendererListParams(renderingData.cullResults, resDraw, resFilter);
                    var targetParams = new RendererListParams(renderingData.cullResults, targetDraw, targetFilter);

                    passData.ResonanceList = renderGraph.CreateRendererList(resParams);
                    passData.TargetList = renderGraph.CreateRendererList(targetParams);

                    builder.UseRendererList(passData.ResonanceList);
                    builder.UseRendererList(passData.TargetList);
                    builder.SetRenderAttachment(maskTexture, 0, AccessFlags.Write);
                    if (resourceData.activeDepthTexture.IsValid())
                        builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);

                    builder.SetRenderFunc(static (MaskPassData data, RasterGraphContext context) =>
                    {
                        context.cmd.DrawRendererList(data.ResonanceList);
                        context.cmd.DrawRendererList(data.TargetList);
                    });
                }

                // Pass 2: Fullscreen silhouette edge composite over active color texture.
                using (var builder = renderGraph.AddRasterRenderPass<CompositePassData>("ResonanceOutlineComposite", out var passData, profilingSampler))
                {
                    passData.MaskTexture = maskTexture;
                    passData.CompositeMaterial = _settings.compositeMaterial;
                    passData.ResonanceColor = _settings.resonanceColor;
                    passData.TargetColor = _settings.targetColor;
                    passData.OutlineThickness = _settings.outlineThickness;

                    builder.UseTexture(passData.MaskTexture, AccessFlags.Read);
                    builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.ReadWrite);

                    builder.SetRenderFunc(static (CompositePassData data, RasterGraphContext context) =>
                    {
                        data.CompositeMaterial.SetColor(s_ResonanceColorId, data.ResonanceColor);
                        data.CompositeMaterial.SetColor(s_TargetColorId, data.TargetColor);
                        data.CompositeMaterial.SetFloat(s_OutlineThicknessId, data.OutlineThickness);
                        Blitter.BlitTexture(context.cmd, data.MaskTexture, new Vector4(1f, 1f, 0f, 0f), data.CompositeMaterial, 0);
                    });
                }
            }
        }
    }
}
