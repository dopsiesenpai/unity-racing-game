using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// The deferred renderer stores world normals and smoothness in GBuffer2.
// The underlying Lit pass already contains the blended environment probes.
public sealed class RidgeReflections : ScriptableRendererFeature
{
    public Shader shader;
    [Range(.55f,.95f)] public float minimumSmoothness = .60f;
    [Range(0,1)] public float strength = .62f;
    public static bool ScreenSpaceEnabled { get; set; } = true;
    Material material;
    TracePass trace;

    public override void Create()
    {
        CoreUtils.Destroy(material);
        if (!shader) return;
        material = CoreUtils.CreateEngineMaterial(shader);
        trace = new TracePass(material);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        if (!ScreenSpaceEnabled || !material || data.cameraData.cameraType != CameraType.Game ||
            data.cameraData.renderType != CameraRenderType.Base || !data.cameraData.camera.GetComponent<R33Race>()) return;
        material.SetFloat("_MinimumSmoothness", minimumSmoothness);
        material.SetFloat("_Strength", strength);
        renderer.EnqueuePass(trace);
    }

    protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

    sealed class TracePass : ScriptableRenderPass
    {
        readonly Material material;
        static readonly int Surface = Shader.PropertyToID("_RidgeSurface");
        sealed class Inputs { public TextureHandle color, surface; public Material material; }

        public TracePass(Material mat)
        {
            material=mat;
            renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources=frame.Get<UniversalResourceData>();
            if(resources.isActiveTargetBackBuffer || !resources.gBuffer[2].IsValid() ||
                !resources.cameraDepthTexture.IsValid()) return;
            var color=resources.activeColorTexture;
            var desc=graph.GetTextureDesc(color);
            desc.name="Ridge SSR composite";
            desc.clearBuffer=false;
            var result=graph.CreateTexture(desc);
            using(var builder=graph.AddRasterRenderPass<Inputs>("Ridge glossy reflections",out var input))
            {
                input.color=color;
                input.surface=resources.gBuffer[2];
                input.material=material;
                builder.UseTexture(input.color);
                builder.UseTexture(input.surface);
                builder.UseTexture(resources.cameraDepthTexture);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderAttachment(result,0);
                builder.SetRenderFunc((Inputs pass,RasterGraphContext ctx)=>{
                    ctx.cmd.SetGlobalTexture(Surface,pass.surface);
                    Blitter.BlitTexture(ctx.cmd,pass.color,new Vector4(1,1,0,0),pass.material,0);
                });
            }
            resources.cameraColor=result;
        }
    }
}
