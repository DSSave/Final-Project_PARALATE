using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// วาดศัตรู/กล้องวงจรปิดทะลุกำแพงให้ Infrared (InfraredVision เป็นคนส่งรายการมา)
///
/// หลักการ: หลังวาดฉากเสร็จ (Depth Buffer มีกำแพงอยู่แล้ว) วาดโมเดลเป้าหมายซ้ำอีกรอบด้วย Shader InfraredXRay 2 Pass
///   Pass 0 "Occluded" ZTest Greater = วาดเฉพาะส่วนที่ "อยู่หลัง" ของอื่น → เงาสีทะลุกำแพง
///   Pass 1 "Visible"  ZTest LEqual  = ส่วนที่มองเห็นตรงๆ ได้แค่ขอบเรืองแสง (ไม่บังรายละเอียดโมเดล)
/// ไม่ต้องแก้ Renderer Asset: แทรก Pass ผ่าน RenderPipelineManager.beginCameraRendering → EnqueuePass (วิธีที่ URP รองรับ)
/// วาดก่อน ParalateScreenFxFeature (BeforeRenderingPostProcessing) จึงโดนฟิลเตอร์ PS1 เหมือนฉาก
/// ใช้เฉพาะกล้องเกมที่ไม่ได้เรนเดอร์ลง RenderTexture (Minimap ไม่โดน)
/// </summary>
public static class InfraredRenderer
{
    public const string ShaderPath = "Shaders/InfraredXRay";

    public struct Target
    {
        public Renderer renderer;
        public int subMeshCount;
        public Material material;
        public EnemyHealth health; // ไม่ null = ซ่อนเมื่อศัตรูตายระหว่างเปิด
    }

    private static readonly int OccludedColorId = Shader.PropertyToID("_OccludedColor");
    private static readonly int VisibleColorId = Shader.PropertyToID("_VisibleColor");
    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int RimPowerId = Shader.PropertyToID("_RimPower");

    private static object owner;
    private static List<Target> targets;
    private static InfraredPass pass;
    private static bool hooked;
    private static Shader shader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (hooked)
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        hooked = false;
        owner = null;
        targets = null;
        pass = null;
        shader = null;
    }

    public static bool IsShowing => owner != null;

    public static Shader LoadShader()
    {
        if (shader == null)
            shader = Resources.Load<Shader>(ShaderPath);
        return shader;
    }

    /// <summary>ตั้งสีของ Material ที่สร้างจาก Shader InfraredXRay</summary>
    public static void Apply(Material material, Color occluded, Color visible, float fill, float rimPower)
    {
        material.SetColor(OccludedColorId, occluded);
        material.SetColor(VisibleColorId, visible);
        material.SetFloat(FillId, fill);
        material.SetFloat(RimPowerId, rimPower);
    }

    /// <summary>เริ่มวาด (list ถูกอ่านทุกเฟรม ผู้เรียกแก้ไขรายการได้ภายหลัง)</summary>
    public static void Show(object who, List<Target> list)
    {
        owner = who;
        targets = list;

        if (!hooked)
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            hooked = true;
        }
    }

    public static void Hide(object who)
    {
        if (owner != who)
            return;

        owner = null;
        targets = null;
    }

    private static void OnBeginCamera(ScriptableRenderContext context, Camera camera)
    {
        if (owner == null || targets == null || targets.Count == 0)
            return;

        if (camera.cameraType != CameraType.Game || camera.targetTexture != null)
            return;

        UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
        if (data == null || data.scriptableRenderer == null)
            return;

        pass ??= new InfraredPass { renderPassEvent = RenderPassEvent.AfterRenderingTransparents };
        pass.targets = targets;
        data.scriptableRenderer.EnqueuePass(pass);
    }

    private class InfraredPass : ScriptableRenderPass
    {
        public List<Target> targets;

        private class PassData
        {
            public List<Target> targets;
            public int cullingMask;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Paralate Infrared", out PassData data))
            {
                data.targets = targets;
                data.cullingMask = cameraData.camera.cullingMask;

                // ReadWrite: ต้องเก็บภาพฉากเดิมไว้แล้ววาดทับ / Depth อ่านอย่างเดียว (ใช้เทียบว่าอยู่หลังกำแพงไหม)
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                builder.AllowPassCulling(false);

                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                {
                    for (int i = 0; i < d.targets.Count; i++)
                    {
                        Target t = d.targets[i];
                        Renderer r = t.renderer;
                        if (r == null || t.material == null || !r.enabled || !r.gameObject.activeInHierarchy)
                            continue;
                        if ((d.cullingMask & (1 << r.gameObject.layer)) == 0)
                            continue;
                        if (t.health != null && t.health.IsDead)
                            continue;

                        for (int sub = 0; sub < t.subMeshCount; sub++)
                        {
                            ctx.cmd.DrawRenderer(r, t.material, sub, 0);
                            ctx.cmd.DrawRenderer(r, t.material, sub, 1);
                        }
                    }
                });
            }
        }
    }
}
