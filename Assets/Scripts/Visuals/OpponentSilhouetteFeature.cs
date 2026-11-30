using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public sealed class OpponentSilhouetteFeature : ScriptableRendererFeature
{
    [SerializeField] private RenderingLayerMask occluderLayers;
    [SerializeField] private RenderingLayerMask opponentLayers;
    [SerializeField] private Material silhouetteMaterial;

    private SilhouettePass _pass;

    public override void Create()
    {
        _pass = new SilhouettePass
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents
        };
    }

    public override void AddRenderPasses(
        ScriptableRenderer renderer,
        ref RenderingData renderingData)
    {
        if (renderingData.cameraData.cameraType != CameraType.Game ||
            renderingData.cameraData.renderType != CameraRenderType.Base ||
            silhouetteMaterial == null ||
            occluderLayers.value == 0 ||
            opponentLayers.value == 0)
        {
            return;
        }

        _pass.Setup(occluderLayers.value, opponentLayers.value, silhouetteMaterial);
        renderer.EnqueuePass(_pass);
    }

    private sealed class SilhouettePass : ScriptableRenderPass
    {
        // Shader'daki Ref, ReadMask ve WriteMask ile aynı stencil biti.
        private const byte OccluderStencilBit = 1;

        private static readonly ShaderTagId[] ShaderPasses =
        {
            new("UniversalForward"),
            new("UniversalForwardOnly"),
            new("SRPDefaultUnlit")
        };

        private static readonly RenderStateBlock OccluderState = new(
            RenderStateMask.Depth | RenderStateMask.Stencil | RenderStateMask.Blend)
        {
            depthState = new DepthState(false, CompareFunction.Equal),
            stencilReference = OccluderStencilBit,
            stencilState = new StencilState(
                enabled: true,
                readMask: OccluderStencilBit,
                writeMask: OccluderStencilBit,
                compareFunction: CompareFunction.Always,
                passOperation: StencilOp.Replace),
            blendState = new BlendState()
            {
                blendState0 = new RenderTargetBlendState((ColorWriteMask)0)
            }
        };

        private uint _occluderLayers;
        private uint _opponentLayers;
        private Material _silhouetteMaterial;

        private sealed class PassData
        {
            public RendererListHandle Occluders;
            public RendererListHandle Opponents;
        }

        public void Setup(uint occluderLayers, uint opponentLayers, Material material)
        {
            _occluderLayers = occluderLayers;
            _opponentLayers = opponentLayers;
            _silhouetteMaterial = material;
        }

        public override void RecordRenderGraph(
            RenderGraph renderGraph,
            ContextContainer frameData)
        {
            var renderingData = frameData.Get<UniversalRenderingData>();
            var cameraData = frameData.Get<UniversalCameraData>();
            var resources = frameData.Get<UniversalResourceData>();

            if (!resources.activeColorTexture.IsValid() ||
                !resources.activeDepthTexture.IsValid())
            {
                return;
            }

            var occluders = new RendererListDesc(
     ShaderPasses, renderingData.cullResults, cameraData.camera)
            {
                layerMask = -1,
                renderingLayerMask = _occluderLayers,
                renderQueueRange = RenderQueueRange.all,
                sortingCriteria = SortingCriteria.CommonOpaque,
                stateBlock = OccluderState
            };

            var opponents = new RendererListDesc(
                ShaderPasses, renderingData.cullResults, cameraData.camera)
            {
                layerMask = -1,
                renderingLayerMask = _opponentLayers,
                renderQueueRange = RenderQueueRange.opaque,
                sortingCriteria = SortingCriteria.CommonOpaque,
                overrideMaterial = _silhouetteMaterial,
                overrideMaterialPassIndex = 0
            };

            using var builder = renderGraph.AddRasterRenderPass<PassData>(
                "Opponent Silhouettes", out var passData);

            passData.Occluders = renderGraph.CreateRendererList(occluders);
            passData.Opponents = renderGraph.CreateRendererList(opponents);

            builder.UseRendererList(passData.Occluders);
            builder.UseRendererList(passData.Opponents);
            builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
            builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.ReadWrite);

            builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
            {
                context.cmd.DrawRendererList(data.Occluders);
                context.cmd.DrawRendererList(data.Opponents);
            });
        }
    }
}