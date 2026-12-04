using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Infrared (Passive Chip : Infrared): ระหว่าง Eye Wide (T) คลิกขวาเพื่อเปิด/ปิด → เห็นศัตรูและกล้องวงจรปิดทะลุกำแพง
///   - เปิดอยู่ = หลอดลดตาม drainPerSecond / ปิด = หลอดไม่ลด / หลอดหมด = ปิดเองกลับเป็น Eye Wide ปกติ
///   - ออกจาก Eye Wide = ปิด Infrared ด้วย
///
/// เชื่อมกับระบบเดิม (ไม่ทำระบบซ้ำ):
///   - EyeWideController.IsActive (อยู่บนวัตถุ EyeWide เดียวกัน) = เงื่อนไขเปิด
///   - InfraredGauge = ค่าหลอด (ข้าม Scene / เซฟ) / XGearSystem (TearsDrop) เป็นคนเติม
///   - InfraredRenderer = Pass วาดทะลุกำแพงของ URP / InfraredHudView (Resources/UI/InfraredHUD) = หลอดและสีจอ
///   - ปุ่มคลิกขวาใช้ action "Aiming" เดิมใน PlayerInput.inputactions (EyeWide บล็อกการเล็งไว้แล้ว ไม่ชนกัน)
///   - เสียง SfxLibrary: infrared_on / infrared_off / infrared_empty (ไม่มีไฟล์ = ใช้เสียง eyewide_on/off แทน)
/// คอมโพเนนต์นี้ถูกเพิ่มให้วัตถุ EyeWide อัตโนมัติ (PlayerSystems) ใส่ไว้ใน Player.prefab เองได้เพื่อปรับค่าใน Inspector
/// </summary>
[DisallowMultipleComponent]
public class InfraredVision : MonoBehaviour
{
    [Header("หลอด Infrared")]
    [Tooltip("ค่าสูงสุดของหลอด (หน่วยที่แสดงบน HUD) — หลอดเก็บเป็นสัดส่วน เปลี่ยนค่านี้แล้วหลอดที่มีอยู่ยังเต็มเท่าเดิม")]
    [Min(1f)] public float maxGauge = 100f;
    [Tooltip("หลอดลดกี่หน่วยต่อวินาทีระหว่างเปิด Infrared (100 / 10 = ใช้ได้ 10 วินาทีเต็มหลอด)")]
    [Min(0f)] public float drainPerSecond = 10f;

    [Header("สิ่งที่มองเห็น")]
    public bool showEnemies = true;
    public bool showCameras = true;
    [Tooltip("ไม่แสดงศัตรูที่ตายแล้ว")]
    public bool hideDeadEnemies = true;
    [Tooltip("ค้นหาศัตรู/กล้องใหม่ทุกกี่วินาทีระหว่างเปิด (ศัตรูที่เกิดใหม่กลางทาง)")]
    [Min(0.1f)] public float targetRefreshInterval = 1f;

    [Header("สี (ทะลุกำแพง / ขอบตอนมองเห็นตรงๆ)")]
    public Color enemyColor = new Color(1f, 0.32f, 0.12f, 0.85f);
    public Color enemyRimColor = new Color(1f, 0.55f, 0.2f, 0.7f);
    public Color cameraColor = new Color(1f, 0.85f, 0.2f, 0.85f);
    public Color cameraRimColor = new Color(1f, 0.95f, 0.5f, 0.7f);
    [Tooltip("ความทึบตรงกลางตัว (0 = เห็นแต่ขอบ, 1 = ทึบทั้งตัว)")]
    [Range(0f, 1f)] public float fill = 0.35f;
    [Tooltip("ความคมของขอบ (มาก = ขอบบางลง)")]
    [Range(0.5f, 8f)] public float rimPower = 2f;

    private EyeWideController eyeWide;
    private PlayerInput playerInput;
    private InputAction toggleAction;
    private InfraredHudView view;
    private bool ownsView;
    private bool active;
    private float nextRefresh;

    private Material enemyMaterial;
    private Material cameraMaterial;
    private readonly List<InfraredRenderer.Target> targets = new List<InfraredRenderer.Target>();
    private readonly List<Renderer> rendererBuffer = new List<Renderer>();

    public bool IsActive => active;
    public float MaxGauge => Mathf.Max(1f, maxGauge);
    public float Gauge => InfraredGauge.Fraction * MaxGauge;

    private void Awake()
    {
        eyeWide = GetComponent<EyeWideController>();
        if (eyeWide == null)
            eyeWide = GetComponentInParent<EyeWideController>();

        playerInput = GetComponentInParent<PlayerInput>();
        if (playerInput != null && playerInput.actions != null)
            toggleAction = playerInput.actions.FindAction("Aiming", false);
    }

    private void OnEnable()
    {
        PersistentInventory.OnChanged += InfraredGauge.CheckFirstGrant;
    }

    private void Start()
    {
        InfraredGauge.CheckFirstGrant(); // เผื่อได้ชิปมาก่อนมีระบบนี้ (เซฟเก่า)
        view = UIPrefabs.FindOrSpawn(InfraredHudView.PrefabName, InfraredHudView.BuildDefault, out ownsView);
        RefreshView();
    }

    private void OnDisable()
    {
        PersistentInventory.OnChanged -= InfraredGauge.CheckFirstGrant;
        SetActive(false, false);
    }

    private void OnDestroy()
    {
        if (enemyMaterial != null) Destroy(enemyMaterial);
        if (cameraMaterial != null) Destroy(cameraMaterial);

        if (ownsView && view != null)
            Destroy(view.gameObject);
    }

    private void Update()
    {
        bool eyeOpen = eyeWide != null && eyeWide.IsActive;

        // ออกจาก Eye Wide (T / Esc / ถูกล็อก) = ปิด Infrared ด้วย
        if (active && !eyeOpen)
            SetActive(false, false);

        if (eyeOpen && Time.timeScale > 0f && TogglePressed())
        {
            if (active) SetActive(false, true);
            else TryEnable();
        }

        if (active)
        {
            InfraredGauge.Drain(drainPerSecond / MaxGauge * Time.deltaTime);

            if (InfraredGauge.IsEmpty)
            {
                SetActive(false, false);
                if (!SfxLibrary.Play("infrared_empty"))
                    SfxLibrary.Play("eyewide_off");
                HudToast.Show("INFRARED depleted");
            }
            else if (Time.time >= nextRefresh)
            {
                RebuildTargets();
            }
        }

        RefreshView();
    }

    private bool TogglePressed()
    {
        if (toggleAction != null)
            return toggleAction.WasPressedThisFrame();

        return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
    }

    private void TryEnable()
    {
        if (!InfraredGauge.Unlocked)
        {
            SfxLibrary.Play("empty_click");
            HudToast.Show("Infrared needs Passive Chip : Infrared");
            view?.Deny();
            return;
        }

        if (InfraredGauge.IsEmpty)
        {
            SfxLibrary.Play("empty_click");
            HudToast.Show("Infrared empty — refill with TearsDrop");
            view?.Deny();
            return;
        }

        SetActive(true, true);
    }

    private void SetActive(bool value, bool playSound)
    {
        if (active == value)
            return;

        active = value;

        if (value)
        {
            EnsureMaterials();
            RebuildTargets();
            InfraredRenderer.Show(this, targets);
        }
        else
        {
            InfraredRenderer.Hide(this);
            InfraredGauge.Commit(); // บันทึกหลอดที่เหลือตอนปิด (ระหว่างเปิดไม่เขียนไฟล์ทุกเฟรม)
        }

        if (playSound && !SfxLibrary.Play(value ? "infrared_on" : "infrared_off"))
            SfxLibrary.Play(value ? "eyewide_on" : "eyewide_off");

        RefreshView();
    }

    private void RefreshView()
    {
        if (view == null)
            return;

        bool eyeOpen = eyeWide != null && eyeWide.IsActive;
        view.Render(InfraredGauge.Fraction, Gauge, MaxGauge, InfraredGauge.Unlocked, eyeOpen, active);
    }

    // ------------------------------------------------------------ เป้าหมายที่วาดทะลุกำแพง

    private void EnsureMaterials()
    {
        Shader shader = InfraredRenderer.LoadShader();
        if (shader == null)
        {
            Debug.LogError("InfraredVision: ไม่พบ Shader Resources/Shaders/InfraredXRay");
            return;
        }

        if (enemyMaterial == null) enemyMaterial = new Material(shader) { name = "Infrared_Enemy (Runtime)" };
        if (cameraMaterial == null) cameraMaterial = new Material(shader) { name = "Infrared_Camera (Runtime)" };

        // ตั้งสีทุกครั้งที่เปิด: ปรับสีใน Inspector ระหว่าง Play แล้วเห็นผลรอบถัดไป
        InfraredRenderer.Apply(enemyMaterial, enemyColor, enemyRimColor, fill, rimPower);
        InfraredRenderer.Apply(cameraMaterial, cameraColor, cameraRimColor, fill, rimPower);
    }

    private void RebuildTargets()
    {
        nextRefresh = Time.time + targetRefreshInterval;
        targets.Clear();

        if (enemyMaterial == null || cameraMaterial == null)
            return;

        if (showEnemies)
        {
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude))
            {
                EnemyHealth health = enemy.GetComponent<EnemyHealth>();
                if (hideDeadEnemies && health != null && health.IsDead)
                    continue;

                AddRenderers(enemy.gameObject, enemyMaterial, hideDeadEnemies ? health : null);
            }
        }

        if (showCameras)
        {
            foreach (SecurityCamera securityCamera in FindObjectsByType<SecurityCamera>(FindObjectsInactive.Exclude))
                AddRenderers(securityCamera.gameObject, cameraMaterial, null);
        }
    }

    private void AddRenderers(GameObject root, Material material, EnemyHealth health)
    {
        root.GetComponentsInChildren(false, rendererBuffer);

        for (int i = 0; i < rendererBuffer.Count; i++)
        {
            Renderer renderer = rendererBuffer[i];
            if (!IsBodyRenderer(renderer))
                continue;

            targets.Add(new InfraredRenderer.Target
            {
                renderer = renderer,
                subMeshCount = SubMeshCountOf(renderer),
                material = material,
                health = health
            });
        }
    }

    // เอาเฉพาะตัวโมเดล: ไม่เอาเอฟเฟกต์ เส้น สไปรต์ หรือของโปร่งใส (เช่นกรวยสายตาของกล้องวงจรปิด)
    private static bool IsBodyRenderer(Renderer renderer)
    {
        if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))
            return false;

        Material shared = renderer.sharedMaterial;
        return shared == null || shared.renderQueue < 2500;
    }

    private static int SubMeshCountOf(Renderer renderer)
    {
        Mesh mesh = null;
        if (renderer is SkinnedMeshRenderer skinned)
            mesh = skinned.sharedMesh;
        else
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null) mesh = filter.sharedMesh;
        }

        return mesh != null ? Mathf.Max(1, mesh.subMeshCount) : 0;
    }
}
