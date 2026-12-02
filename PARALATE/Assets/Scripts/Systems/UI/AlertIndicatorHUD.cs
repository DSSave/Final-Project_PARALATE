using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Alert Indicator: สัญลักษณ์ข้าวหลามตัดเหนือหัวศัตรู บอกแต้ม Alert / สถานะ / ที่มาของแต้ม + ขอบจอแดง + แถบ PARANOIA ทั้งด่าน
/// อยู่บน Prefab Resources/UI/AlertIndicator คู่กับ AlertIndicatorView (หน้าตา) วางใต้ MainHUD ของ Scene ที่ต้องการ
///
/// เชื่อมกับระบบเดิม (ไม่ทำระบบซ้ำ):
///   - AlertState.Active / CurrentState / CurrentTotalPoint / เกณฑ์ 2 ค่า / LastPointSource / ParanoidLevel (อ่านอย่างเดียว)
///   - AlertState.AlertStarted (ขอบจอแดง + ScreenFx.Pulse ครั้งเดียวต่อการเข้า Alert) / AlertState.StateChanged (เสียง)
///   - LevelParanoia.OnChanged → แถบ PARANOIA + ScreenFx.SetBoost
///   - AlertIndicatorTarget บนตัวศัตรู = จุดวาง/ขนาด/เปิดปิดรายตัว (ไม่มี = ค่าเริ่มต้น)
///   - ป้ายข้อความยังใช้ AlertBanner ตัวเดิมใน MainHUD (ไม่สร้างซ้ำ)
/// ตำแหน่งบนจอคำนวณจากกล้องที่ Cinemachine Brain แสดงอยู่ (Camera.main) ใช้ได้ทั้งห้องตายตัว / TPS / เล็งไหล่
/// </summary>
[RequireComponent(typeof(AlertIndicatorView))]
public class AlertIndicatorHUD : MonoBehaviour
{
    [Header("ใครแสดงบ้าง")]
    [Tooltip("ศัตรูที่อยู่นอกกล้อง: ติดสัญลักษณ์เล็กไว้ที่ขอบจอพร้อมลูกศรชี้ทิศ")]
    public bool showOffscreen = true;
    [Tooltip("ติดขอบจอ / เล่นเสียง เฉพาะศัตรูในระยะนี้รอบผู้เล่น (เมตร) 0 = ทั้งด่าน")]
    [Min(0f)] public float relevantRadius = 25f;
    [Tooltip("ซ่อนสัญลักษณ์ตอนซูมบุคคลที่หนึ่ง (สโคป Sniper / Eye Wide)")]
    public bool hideInFirstPersonZoom = true;
    [Tooltip("ซ่อนทั้งหมดตอนผู้เล่นตาย")]
    public bool hideWhenPlayerDead = true;

    [Header("ลูกเล่นสัญลักษณ์")]
    [Tooltip("Suspicious: ลอยขึ้นลง (หน่วย UI) 0 = ไม่ลอย")]
    [Min(0f)] public float suspiciousBobHeight = 3f;
    [Tooltip("Suspicious: รอบต่อวินาที")]
    [Min(0f)] public float suspiciousBobSpeed = 1.2f;
    [Tooltip("Alert: \"!\" กะพริบกี่ครั้งตอนเริ่ม Alert")]
    [Min(0)] public int alertBlinkCount = 3;
    [Tooltip("Alert: เวลากะพริบทั้งหมด (วินาที)")]
    [Min(0.05f)] public float alertBlinkSeconds = 0.6f;
    [Tooltip("Chasing: ความเร็ววงแหวนหมุน (องศา/วินาที ติดลบ = ตามเข็มนาฬิกา)")]
    public float ringSpinSpeed = -120f;

    [Header("ทั้งจอ")]
    [Tooltip("ขอบจอแดงแวบเดียวตอนศัตรูตัวหนึ่งเข้า Alert (ครั้งแรกที่เข้า ไม่ซ้ำทุกเฟรม)")]
    public bool flashScreenEdge = true;
    [Min(0.05f)] public float edgeFlashSeconds = 0.45f;
    [Tooltip("ขอบจอแดงจางค้างไว้ขณะมีศัตรู Chasing (0 = ไม่ค้าง)")]
    [Range(0f, 1f)] public float chasingEdgeAlpha = 0.25f;
    [Tooltip("ภาพกระตุกผ่าน ScreenFx.Pulse ตอนเข้า Alert (0 = ปิด) ความแรงจริงตั้งที่ Volume > Paralate Screen FX > Boost")]
    [Range(0f, 1f)] public float alertPulseAmount = 0.6f;
    [Min(0.05f)] public float alertPulseSeconds = 0.8f;

    [Header("Paranoia ทั้งด่าน")]
    public bool showParanoiaBar = true;
    [Tooltip("ภาพค่อยๆ เพี้ยนขึ้นตามระดับ (ScreenFx.SetBoost(ระดับ / maxLevel × Max Boost))")]
    public bool paranoiaDrivesScreenBoost = true;
    [Range(0f, 1f)] public float maxParanoiaBoost = 1f;

    [Header("เสียง (ชื่อไฟล์ใน Resources/Audio/SFX ว่าง = ไม่เล่น / ต้องเป็นไฟล์ CC0 ลงเครดิต)")]
    [Tooltip("ตอนศัตรูเริ่ม Suspicious (เสียง Alert ใช้ของศัตรูเองอยู่แล้ว)")]
    public string suspiciousSound = "";
    [Tooltip("ตอนศัตรูกลับเป็นปกติ")]
    public string calmSound = "";
    [Range(0f, 1f)] public float soundVolume = 1f;

    // ------------------------------------------------------------ สถานะภายใน

    private sealed class Entry
    {
        public AlertState enemy;
        public AlertIndicatorTarget target;
        public AlertMarkerView marker;
        public Transform head;
        public Collider collider;
        public bool cached;
        public float alertStartTime = -999f;
        public bool seenThisFrame;
        public bool visible;
    }

    private AlertIndicatorView view;
    private Canvas rootCanvas;
    private Camera cam;
    private Transform player;
    private EyeWideController eyeWide;
    private float nextEyeWideSearch;
    private float flashStart = -999f;
    private bool drovesBoost;

    private readonly Dictionary<AlertState, Entry> entries = new Dictionary<AlertState, Entry>();
    private readonly List<AlertState> removeBuffer = new List<AlertState>();
    private readonly List<Image> paranoiaCells = new List<Image>();

    private void Awake()
    {
        view = GetComponent<AlertIndicatorView>();
        Canvas canvas = GetComponentInParent<Canvas>();
        rootCanvas = canvas != null ? canvas.rootCanvas : null;
    }

    private void OnEnable()
    {
        AlertState.AlertStarted += HandleAlertStarted;
        AlertState.StateChanged += HandleStateChanged;
        LevelParanoia.OnChanged += ApplyParanoia;
        CinemachineCore.CameraUpdatedEvent.AddListener(HandleCameraUpdated);

        BuildParanoiaCells();
        ApplyParanoia(LevelParanoia.Level);
    }

    private void OnDisable()
    {
        AlertState.AlertStarted -= HandleAlertStarted;
        AlertState.StateChanged -= HandleStateChanged;
        LevelParanoia.OnChanged -= ApplyParanoia;
        CinemachineCore.CameraUpdatedEvent.RemoveListener(HandleCameraUpdated);

        foreach (Entry entry in entries.Values)
            if (entry.marker != null)
                entry.marker.gameObject.SetActive(false);

        if (view != null && view.screenEdge != null)
            view.screenEdge.alpha = 0f;

        if (drovesBoost)
        {
            ScreenFx.SetBoost(0f);
            drovesBoost = false;
        }
    }

    private void OnDestroy()
    {
        foreach (Entry entry in entries.Values)
            if (entry.marker != null)
                Destroy(entry.marker.gameObject);

        entries.Clear();
    }

    // ------------------------------------------------------------ ทุกเฟรม

    private void LateUpdate()
    {
        if (view == null || view.markerRoot == null || view.markerTemplate == null)
            return;

        ResolveCamera();
        ResolvePlayer();

        bool hideAll = (hideWhenPlayerDead && PlayerHealth.PlayerIsDead) ||
                       (hideInFirstPersonZoom && IsFirstPersonZoom());

        foreach (Entry entry in entries.Values)
            entry.seenThisFrame = false;

        bool anyChasing = false;
        IReadOnlyList<AlertState> active = AlertState.Active;
        for (int i = 0; i < active.Count; i++)
        {
            AlertState enemy = active[i];
            if (enemy == null || !enemy.IsAliveEnemy)
                continue;

            if (enemy.CurrentState == AlertState.AlertAIState.Chasing && IsRelevant(enemy))
                anyChasing = true;

            bool wanted = !hideAll && WantsMarker(enemy);
            entries.TryGetValue(enemy, out Entry entry);
            if (entry == null)
            {
                if (!wanted)
                    continue;

                entry = CreateEntry(enemy);
            }

            entry.seenThisFrame = true;
            entry.visible = wanted;

            if (wanted)
                ApplyVisual(entry);
        }

        RemoveStaleEntries();
        PositionAll();
        UpdateScreenEdge(anyChasing && !hideAll, hideAll);
    }

    // Cinemachine เลื่อนกล้องเสร็จ (LateUpdate ของ Brain) วางตำแหน่งซ้ำ กันสัญลักษณ์ช้ากว่ากล้อง 1 เฟรม
    private void HandleCameraUpdated(CinemachineBrain brain)
    {
        if (brain != null && cam != null && brain.OutputCamera == cam)
            PositionAll();
    }

    private bool WantsMarker(AlertState enemy)
    {
        if (!enemy.isActiveAndEnabled)
            return false;

        AlertIndicatorTarget target = entries.TryGetValue(enemy, out Entry existing) ? existing.target : enemy.GetComponent<AlertIndicatorTarget>();
        if (target != null && !target.showIndicator)
            return false;

        // Neutral ที่ไม่มีแต้ม = ไม่แสดง
        AlertState.AlertAIState state = enemy.CurrentState;
        if (state == AlertState.AlertAIState.Neutral && enemy.CurrentTotalPoint <= 0.001f)
            return false;

        return true;
    }

    private Entry CreateEntry(AlertState enemy)
    {
        Entry entry = new Entry
        {
            enemy = enemy,
            target = enemy.GetComponent<AlertIndicatorTarget>(),
            marker = UIPrefabs.Clone(view.markerTemplate, view.markerRoot)
        };

        entry.marker.name = "Marker_" + enemy.name;
        entry.marker.gameObject.SetActive(false); // เปิดตอนวางตำแหน่งได้แล้ว (กันแวบกลางจอ)
        if (enemy.IsAlert)
            entry.alertStartTime = Time.time;

        entries.Add(enemy, entry);
        return entry;
    }

    private void RemoveStaleEntries()
    {
        removeBuffer.Clear();
        foreach (KeyValuePair<AlertState, Entry> pair in entries)
        {
            Entry entry = pair.Value;
            if (pair.Key == null || !entry.seenThisFrame)
            {
                removeBuffer.Add(pair.Key);
                continue;
            }

            if (!entry.visible && entry.marker != null && entry.marker.gameObject.activeSelf)
                entry.marker.gameObject.SetActive(false);
        }

        for (int i = 0; i < removeBuffer.Count; i++)
        {
            Entry entry = entries[removeBuffer[i]];
            if (entry.marker != null)
                Destroy(entry.marker.gameObject);

            entries.Remove(removeBuffer[i]);
        }
    }

    // ------------------------------------------------------------ หน้าตาตามสถานะ

    private void ApplyVisual(Entry entry)
    {
        AlertMarkerView marker = entry.marker;
        if (marker == null)
            return;

        AlertState enemy = entry.enemy;
        AlertState.AlertAIState state = enemy.CurrentState;
        bool alertLike = state == AlertState.AlertAIState.Alert || state == AlertState.AlertAIState.Chasing;
        bool returning = state == AlertState.AlertAIState.Return;

        // แบ่งแต้มตามเกณฑ์ของศัตรูตัวนี้: ขอบ 4 ด้าน = ช่วงแรก, แกน 2 ซีก = ช่วงหลัง
        float firstStage = Mathf.Max(0.0001f, enemy.NeutralToSuspiciousPoint);
        float secondStage = Mathf.Max(0.0001f, enemy.SuspiciousToAlertPoint);
        float points = enemy.CurrentTotalPoint;
        float edgeFill = alertLike ? 4f : Mathf.Clamp01(Mathf.Min(points, firstStage) / firstStage) * 4f;
        float coreFill = alertLike ? 2f : returning ? 0f : Mathf.Clamp01((points - firstStage) / secondStage) * 2f;

        Color edgeColor = alertLike ? view.alertColor : returning ? view.returnColor : view.noticeColor;
        bool fromSound = enemy.LastPointSource == AlertState.PointSource.Sound && !alertLike;
        Sprite edgeSprite = fromSound ? view.soundEdgeSprite : view.sightEdgeSprite;

        for (int i = 0; i < marker.edges.Length; i++)
        {
            Image edge = marker.edges[i];
            if (edge == null)
                continue;

            float fill = Mathf.Clamp01(edgeFill - i);
            SetEnabled(edge, fill > 0.001f);

            RectTransform rect = edge.rectTransform;
            float width = marker.edgeFullLength * fill;
            if (!Mathf.Approximately(rect.sizeDelta.x, width))
                rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);

            if (edge.color != edgeColor)
                edge.color = edgeColor;

            if (edge.sprite != edgeSprite)
            {
                edge.sprite = edgeSprite;
                edge.type = edgeSprite != null ? Image.Type.Tiled : Image.Type.Simple;
            }
        }

        for (int i = 0; i < marker.coreHalves.Length; i++)
        {
            Image half = marker.coreHalves[i];
            if (half == null)
                continue;

            float fill = alertLike ? 1f : Mathf.Clamp01(coreFill - i);
            SetEnabled(half, fill > 0.001f);

            Color color = alertLike ? view.alertColor : view.suspiciousCoreColor;
            color.a *= fill;
            half.color = color;
        }

        if (marker.glyph != null)
        {
            string text = state == AlertState.AlertAIState.Suspicious ? view.suspiciousGlyph
                : alertLike ? view.alertGlyph
                : returning ? view.returnGlyph
                : string.Empty;

            bool blinkOn = true;
            if (alertLike && alertBlinkCount > 0)
            {
                float elapsed = Time.time - entry.alertStartTime;
                if (elapsed >= 0f && elapsed < alertBlinkSeconds)
                    blinkOn = (int)(elapsed / alertBlinkSeconds * alertBlinkCount * 2f) % 2 == 0;
            }

            if (marker.glyph.text != text)
                marker.glyph.text = text;

            bool showGlyph = blinkOn && !string.IsNullOrEmpty(text);
            if (marker.glyph.enabled != showGlyph)
                marker.glyph.enabled = showGlyph;
        }

        if (marker.ring != null)
        {
            bool chasing = state == AlertState.AlertAIState.Chasing;
            SetActive(marker.ring.gameObject, chasing);
            if (chasing && ringSpinSpeed != 0f)
                marker.ring.rectTransform.Rotate(0f, 0f, ringSpinSpeed * Time.deltaTime);
        }

        if (marker.cameraIcon != null)
            SetActive(marker.cameraIcon, enemy.LastPointSource == AlertState.PointSource.Camera);

        int ticks = Mathf.Min(enemy.ParanoidLevel, marker.paranoidTicks.Length);
        for (int i = 0; i < marker.paranoidTicks.Length; i++)
        {
            Image tick = marker.paranoidTicks[i];
            if (tick == null)
                continue;

            SetActive(tick.gameObject, i < ticks);
            tick.color = i + 1 >= enemy.InstantAlertThreshold ? view.paranoidMaxTickColor : view.paranoidTickColor;
        }

        if (marker.body != null)
        {
            float bob = state == AlertState.AlertAIState.Suspicious && suspiciousBobHeight > 0f
                ? Mathf.Sin(Time.time * suspiciousBobSpeed * Mathf.PI * 2f) * suspiciousBobHeight
                : 0f;
            marker.body.anchoredPosition = new Vector2(0f, bob);
        }
    }

    // ------------------------------------------------------------ ตำแหน่งบนจอ

    private void PositionAll()
    {
        if (cam == null || view == null || view.markerRoot == null)
            return;

        Camera uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;

        foreach (Entry entry in entries.Values)
        {
            if (!entry.visible || entry.marker == null || entry.enemy == null)
                continue;

            Position(entry, uiCamera);
        }
    }

    private void Position(Entry entry, Camera uiCamera)
    {
        AlertMarkerView marker = entry.marker;
        AlertIndicatorTarget target = entry.target;

        Vector3 world = target != null
            ? target.GetWorldPoint()
            : AlertIndicatorTarget.ResolvePoint(entry.enemy.transform, null, AlertIndicatorTarget.DefaultHeightOffset, Vector3.zero,
                ref entry.head, ref entry.collider, ref entry.cached);

        Vector3 screen = cam.WorldToScreenPoint(world);
        Rect pixels = cam.pixelRect;
        bool behind = screen.z < 0f;
        if (behind)
        {
            // อยู่หลังกล้อง (กล้อง TPS): ตำแหน่งบนจอกลับด้าน ต้องกลับทิศก่อนติดขอบจอ
            screen.x = pixels.xMin + pixels.xMax - screen.x;
            screen.y = pixels.yMin + pixels.yMax - screen.y;
        }

        bool onScreen = !behind && pixels.Contains(new Vector2(screen.x, screen.y));
        if (!onScreen)
        {
            bool allowed = showOffscreen && (target == null || target.showWhenOffscreen) && IsRelevant(entry.enemy);
            if (!allowed)
            {
                SetActive(marker.gameObject, false);
                return;
            }
        }
        else if (view.snapToPsxGrid)
        {
            float gridHeight = Shader.GetGlobalFloat("_PSX_GridHeight");
            if (gridHeight <= 0f)
                gridHeight = 240f;

            float cell = Mathf.Max(1f, Screen.height / gridHeight);
            screen.x = Mathf.Round(screen.x / cell) * cell;
            screen.y = Mathf.Round(screen.y / cell) * cell;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(view.markerRoot, screen, uiCamera, out Vector2 local);

        float scale = view.markerScale * (target != null ? target.scale : 1f);
        if (onScreen)
        {
            if (marker.arrow != null)
                SetActive(marker.arrow.gameObject, false);
        }
        else
        {
            // ติดขอบจอ: เลื่อนจากกลางจอไปตามทิศของศัตรูจนชนกรอบ (เว้น Edge Padding)
            Rect area = view.markerRoot.rect;
            Vector2 center = area.center;
            Vector2 half = new Vector2(Mathf.Max(1f, area.width * 0.5f - view.edgePadding), Mathf.Max(1f, area.height * 0.5f - view.edgePadding));
            Vector2 dir = local - center;
            if (dir.sqrMagnitude < 0.01f)
                dir = Vector2.down;

            float k = Mathf.Min(half.x / Mathf.Max(0.0001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.0001f, Mathf.Abs(dir.y)));
            local = center + dir * k;
            scale *= view.offscreenScale;

            if (marker.arrow != null)
            {
                SetActive(marker.arrow.gameObject, true);
                Vector2 normal = dir.normalized;
                marker.arrow.anchoredPosition = normal * marker.arrowDistance;
                // รูปต้นฉบับชี้ลง (-90°) หมุนให้ชี้ไปทางศัตรู
                marker.arrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg + 90f);
            }
        }

        SetActive(marker.gameObject, true);
        RectTransform rect = (RectTransform)marker.transform;
        rect.anchoredPosition = local;
        rect.localScale = new Vector3(scale, scale, 1f);
    }

    // ------------------------------------------------------------ ทั้งจอ

    private void HandleAlertStarted(AlertState enemy)
    {
        if (enemy == null || !isActiveAndEnabled)
            return;

        if (entries.TryGetValue(enemy, out Entry entry))
            entry.alertStartTime = Time.time;

        if (flashScreenEdge)
            flashStart = Time.unscaledTime;

        if (alertPulseAmount > 0f)
            ScreenFx.Pulse(alertPulseAmount, alertPulseSeconds);
    }

    private void UpdateScreenEdge(bool anyChasing, bool hideAll)
    {
        if (view.screenEdge == null)
            return;

        float flash = 1f - (Time.unscaledTime - flashStart) / edgeFlashSeconds;
        float alpha = Mathf.Max(Mathf.Clamp01(flash), anyChasing ? chasingEdgeAlpha : 0f);
        if (hideWhenPlayerDead && PlayerHealth.PlayerIsDead)
            alpha = 0f;

        view.screenEdge.alpha = alpha;
    }

    private void HandleStateChanged(AlertState enemy, AlertState.AlertAIState from, AlertState.AlertAIState to)
    {
        if (enemy == null || !isActiveAndEnabled || !IsRelevant(enemy))
            return;

        bool fromCalm = from == AlertState.AlertAIState.Neutral || from == AlertState.AlertAIState.Return;
        if (to == AlertState.AlertAIState.Suspicious && fromCalm)
            PlaySound(suspiciousSound);
        else if (to == AlertState.AlertAIState.Neutral && from != AlertState.AlertAIState.Neutral && enemy.IsAliveEnemy)
            PlaySound(calmSound);
    }

    private void PlaySound(string soundName)
    {
        if (!string.IsNullOrEmpty(soundName))
            SfxLibrary.Play(soundName, soundVolume);
    }

    // ------------------------------------------------------------ PARANOIA ทั้งด่าน

    private void BuildParanoiaCells()
    {
        paranoiaCells.Clear();
        if (view == null || view.paranoiaCells == null || view.paranoiaCellTemplate == null)
            return;

        UIPrefabs.ClearClones(view.paranoiaCells, view.paranoiaCellTemplate);

        int max = ParanoiaSettings.Current.maxLevel;
        for (int i = 0; i < max; i++)
            paranoiaCells.Add(UIPrefabs.Clone(view.paranoiaCellTemplate, view.paranoiaCells));
    }

    private void ApplyParanoia(int level)
    {
        if (view == null)
            return;

        if (view.paranoiaRoot != null && view.paranoiaRoot.activeSelf != showParanoiaBar)
            view.paranoiaRoot.SetActive(showParanoiaBar);

        for (int i = 0; i < paranoiaCells.Count; i++)
            if (paranoiaCells[i] != null)
                paranoiaCells[i].color = i < level ? view.paranoiaOnColor : view.paranoiaOffColor;

        if (paranoiaDrivesScreenBoost)
        {
            int max = ParanoiaSettings.Current.maxLevel;
            ScreenFx.SetBoost(max > 0 ? (float)level / max * maxParanoiaBoost : 0f);
            drovesBoost = true;
        }
    }

    // ------------------------------------------------------------ ตัวช่วย

    private bool IsRelevant(AlertState enemy)
    {
        if (relevantRadius <= 0f || player == null)
            return true;

        return (enemy.transform.position - player.position).sqrMagnitude <= relevantRadius * relevantRadius;
    }

    private bool IsFirstPersonZoom()
    {
        if (ScopeOverlayUI.IsVisible)
            return true;

        if (eyeWide == null && Time.unscaledTime >= nextEyeWideSearch)
        {
            nextEyeWideSearch = Time.unscaledTime + 1f;
            eyeWide = FindAnyObjectByType<EyeWideController>();
        }

        return eyeWide != null && eyeWide.IsActive;
    }

    private void ResolveCamera()
    {
        if (cam == null || !cam.isActiveAndEnabled)
            cam = Camera.main;
    }

    private float nextPlayerSearch;

    private void ResolvePlayer()
    {
        if (player == null && Time.unscaledTime >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.unscaledTime + 1f;
            TopDownPlayerController found = FindAnyObjectByType<TopDownPlayerController>();
            player = found != null ? found.transform : null;
        }
    }

    private static void SetActive(GameObject go, bool active)
    {
        if (go.activeSelf != active)
            go.SetActive(active);
    }

    private static void SetEnabled(Behaviour behaviour, bool enabled)
    {
        if (behaviour.enabled != enabled)
            behaviour.enabled = enabled;
    }
}
