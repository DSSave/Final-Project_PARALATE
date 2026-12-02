using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// หน้าตาของ Alert Indicator (Prefab: Resources/UI/AlertIndicator วางซ้อนอยู่ใต้ MainHUD ของ Scene ที่ต้องการ)
///   - Markers/MarkerTemplate : สัญลักษณ์ต่อศัตรู 1 ตัว (AlertMarkerView) แก้ที่ Template = ทุกตัวเปลี่ยนตาม
///   - ScreenEdge             : ขอบจอแดงตอน stealth แตก (แถบ 4 ด้าน แก้สี/ความหนาได้)
///   - Paranoia               : แถบ PARANOIA ทั้งด่าน (ช่องต้นแบบ CellTemplate ถูก Clone ตาม maxLevel ใน ParanoiaSettings)
/// สี / ขนาด / ข้อความ / รูปเส้นประ ตั้งในคอมโพเนนต์นี้ ส่วนจังหวะการทำงานตั้งใน AlertIndicatorHUD (ตัวเดียวกัน)
/// Scene ไหนไม่มี Prefab นี้ = ไม่มี Indicator (ไม่สร้างเอง)
/// </summary>
public class AlertIndicatorView : MonoBehaviour
{
    public const string PrefabName = "AlertIndicator";
    public const string DashSpriteName = "UI_AlertDash";
    public const string RingSpriteName = "UI_AlertRing";

    [Header("ชิ้นส่วน")]
    [Tooltip("ที่วางสัญลักษณ์ของศัตรู (ยืดเต็มจอ)")]
    public RectTransform markerRoot;
    [Tooltip("ต้นแบบสัญลักษณ์ (ปิดไว้) ถูก Clone ต่อศัตรู 1 ตัว")]
    public AlertMarkerView markerTemplate;
    [Tooltip("ขอบจอแดง (ความโปร่งใสคุมด้วย CanvasGroup)")]
    public CanvasGroup screenEdge;
    [Tooltip("แถบ PARANOIA ทั้งก้อน")]
    public GameObject paranoiaRoot;
    [Tooltip("ที่วางช่อง PARANOIA")]
    public RectTransform paranoiaCells;
    [Tooltip("ช่องต้นแบบ (ปิดไว้)")]
    public Image paranoiaCellTemplate;

    [Header("รูปขอบ")]
    [Tooltip("ขอบตอนแต้มมาจากการเห็น ว่าง = เส้นทึบ")]
    public Sprite sightEdgeSprite;
    [Tooltip("ขอบตอนแต้มมาจากเสียง (เส้นประ ใช้แบบ Tiled)")]
    public Sprite soundEdgeSprite;

    [Header("สี")]
    [Tooltip("ขอบตอนกำลังสังเกต / Suspicious")]
    public Color noticeColor = new Color32(0xF2, 0xF4, 0xF2, 0xFF);
    [Tooltip("แกนในตอน Suspicious")]
    public Color suspiciousCoreColor = new Color32(0xF0, 0xB4, 0x3C, 0xE6);
    [Tooltip("ทั้งชิ้นตอน Alert / Chasing")]
    public Color alertColor = new Color32(0xE0, 0x41, 0x3A, 0xFF);
    [Tooltip("ขอบตอน Return (ใจเย็นลง)")]
    public Color returnColor = new Color32(0x7F, 0x9D, 0xB8, 0xFF);
    [Tooltip("ขีด Paranoid รายตัว")]
    public Color paranoidTickColor = new Color32(0xF2, 0xF4, 0xF2, 0xFF);
    [Tooltip("ขีดที่ถึงเกณฑ์ Alert ทันที")]
    public Color paranoidMaxTickColor = new Color32(0xE0, 0x41, 0x3A, 0xFF);
    [Tooltip("ช่อง PARANOIA ที่ติด")]
    public Color paranoiaOnColor = new Color32(0xF0, 0xB4, 0x3C, 0xFF);
    [Tooltip("ช่อง PARANOIA ที่ยังว่าง")]
    public Color paranoiaOffColor = new Color32(0x2A, 0x33, 0x3D, 0xFF);

    [Header("ข้อความกลางสัญลักษณ์")]
    public string suspiciousGlyph = "?";
    public string alertGlyph = "!";
    public string returnGlyph = "...";

    [Header("ขนาด / ตำแหน่ง")]
    [Tooltip("ขนาดสัญลักษณ์ทั้งหมด (คูณกับ Scale ของศัตรูแต่ละตัว)")]
    [Min(0.1f)] public float markerScale = 1f;
    [Tooltip("ขนาดตอนติดขอบจอ (สัดส่วนจากปกติ)")]
    [Range(0.1f, 1f)] public float offscreenScale = 0.6f;
    [Tooltip("ระยะห่างจากขอบจอตอนติดขอบ (หน่วย UI อ้างอิง 1920x1080)")]
    [Min(0f)] public float edgePadding = 48f;
    [Tooltip("ขยับตามกริดพิกเซลของฟิลเตอร์ PSX (_PSX_GridHeight) ให้เม็ดพิกเซลตรงกับฉาก")]
    public bool snapToPsxGrid = true;

    private void Awake()
    {
        if (markerTemplate != null)
            markerTemplate.gameObject.SetActive(false);

        if (paranoiaCellTemplate != null)
            paranoiaCellTemplate.gameObject.SetActive(false);

        if (screenEdge != null)
            screenEdge.alpha = 0f;
    }

    // ------------------------------------------------------------ หน้าตาเริ่มต้น (Tools > Paralate > UI > Create Missing UI Prefabs)

    public static AlertIndicatorView BuildDefault()
    {
        Vector2 middle = new Vector2(0.5f, 0.5f);

        Canvas canvas = UIBuilder.CreateCanvas(PrefabName, 40); // ต่ำกว่า ScopeOverlay (100)
        canvas.GetComponent<GraphicRaycaster>().enabled = false; // ไม่รับคลิก
        AlertIndicatorView view = canvas.gameObject.AddComponent<AlertIndicatorView>();
        canvas.gameObject.AddComponent<AlertIndicatorHUD>();

        // ขอบจอแดง
        RectTransform edgeRect = UIBuilder.Stretch(UIBuilder.Rect("ScreenEdge", canvas.transform));
        view.screenEdge = edgeRect.gameObject.AddComponent<CanvasGroup>();
        view.screenEdge.alpha = 0f;
        view.screenEdge.blocksRaycasts = false;
        view.screenEdge.interactable = false;
        Color edgeRed = new Color(0.88f, 0.25f, 0.23f, 0.9f);
        const float bar = 12f;
        Bar("Top", edgeRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -bar), Vector2.zero, edgeRed);
        Bar("Bottom", edgeRect, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, bar), edgeRed);
        Bar("Left", edgeRect, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(bar, 0f), edgeRed);
        Bar("Right", edgeRect, new Vector2(1f, 0f), Vector2.one, new Vector2(-bar, 0f), Vector2.zero, edgeRed);

        // สัญลักษณ์ต่อศัตรู
        view.markerRoot = UIBuilder.Stretch(UIBuilder.Rect("Markers", canvas.transform));
        view.markerTemplate = BuildMarker(view.markerRoot, middle);
        view.markerTemplate.gameObject.SetActive(false);

        // แถบ PARANOIA มุมบนซ้าย (ใต้แถบพลังของ MainHUD)
        RectTransform paranoia = UIBuilder.Rect("Paranoia", canvas.transform);
        UIBuilder.Place(paranoia, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(98.7f, -160f), new Vector2(260f, 18f));
        UIBuilder.Horizontal(paranoia, 10f);
        view.paranoiaRoot = paranoia.gameObject;

        TextMeshProUGUI label = UIBuilder.Text("Label", paranoia, "PARANOIA", 14f, TextAlignmentOptions.MidlineLeft, UIBuilder.MutedText);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Size(label, 92f, 18f);

        view.paranoiaCells = UIBuilder.Rect("Cells", paranoia);
        UIBuilder.Horizontal(view.paranoiaCells, 4f);
        UIBuilder.Size(view.paranoiaCells, 120f, 18f);

        view.paranoiaCellTemplate = UIBuilder.Panel("CellTemplate", view.paranoiaCells, view.paranoiaOffColor, false);
        UIBuilder.Size(view.paranoiaCellTemplate, 12f, 12f);
        view.paranoiaCellTemplate.gameObject.SetActive(false);

        view.soundEdgeSprite = LoadSprite(DashSpriteName, CreateDashTexture);
        return view;
    }

    private static AlertMarkerView BuildMarker(RectTransform parent, Vector2 middle)
    {
        RectTransform root = UIBuilder.Rect("MarkerTemplate", parent);
        UIBuilder.Place(root, middle, middle, Vector2.zero, new Vector2(48f, 48f));
        AlertMarkerView marker = root.gameObject.AddComponent<AlertMarkerView>();

        RectTransform body = UIBuilder.Rect("Body", root);
        UIBuilder.Place(body, middle, middle, Vector2.zero, new Vector2(48f, 48f));
        marker.body = body;

        const float half = 12f;      // ครึ่งเส้นทแยงของข้าวหลามตัด
        const float thickness = 3f;  // ความหนาขอบ
        float side = half * Mathf.Sqrt(2f);
        Color white = Color.white;

        // เงาพื้นหลัง (สี่เหลี่ยมหมุน 45°)
        marker.backdrop = UIBuilder.Panel("Backdrop", body, new Color(0f, 0f, 0f, 0.45f), false);
        UIBuilder.Place(marker.backdrop.rectTransform, middle, middle, Vector2.zero, new Vector2(side + thickness, side + thickness));
        marker.backdrop.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

        // ขอบ 4 ด้าน: มุมบน → ขวา → ล่าง → ซ้าย (ตามเข็มนาฬิกา)
        Vector2[] corners = { new Vector2(0f, half), new Vector2(half, 0f), new Vector2(0f, -half), new Vector2(-half, 0f) };
        marker.edgeFullLength = side + thickness;
        for (int i = 0; i < 4; i++)
        {
            Vector2 from = corners[i];
            Vector2 to = corners[(i + 1) % 4];
            Vector2 dir = (to - from).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 start = from - dir * (thickness * 0.5f);

            marker.edgeTracks[i] = Edge("Track" + i, body, start, angle, marker.edgeFullLength, thickness, new Color(0.23f, 0.27f, 0.31f, 0.9f));
            marker.edges[i] = Edge("Edge" + i, body, start, angle, marker.edgeFullLength, thickness, white);
        }

        // แกนใน 2 ซีก (สามเหลี่ยมชี้ลงหมุนเป็นชี้ซ้าย/ขวา)
        const float core = 6f;
        marker.coreHalves[0] = CoreHalf("CoreLeft", body, new Vector2(-core * 0.5f, 0f), -90f, core);
        marker.coreHalves[1] = CoreHalf("CoreRight", body, new Vector2(core * 0.5f, 0f), 90f, core);

        // ? ! ...
        marker.glyph = UIBuilder.Text("Glyph", body, "?", 15f, TextAlignmentOptions.Center, white);
        marker.glyph.fontStyle = FontStyles.Bold;
        marker.glyph.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Place(marker.glyph.rectTransform, middle, middle, new Vector2(0f, 0.5f), new Vector2(24f, 24f));

        // วงแหวนตอน Chasing
        marker.ring = UIBuilder.Panel("Ring", body, new Color(0.88f, 0.25f, 0.23f, 1f), false);
        marker.ring.sprite = LoadSprite(RingSpriteName, CreateRingTexture);
        UIBuilder.Place(marker.ring.rectTransform, middle, middle, Vector2.zero, new Vector2(40f, 40f));
        marker.ring.gameObject.SetActive(false);

        // ไอคอนกล้อง (ตัวกล้อง + เลนส์)
        RectTransform cameraIcon = UIBuilder.Rect("CameraIcon", body);
        UIBuilder.Place(cameraIcon, middle, middle, new Vector2(19f, 12f), new Vector2(12f, 8f));
        Image camBody = UIBuilder.Panel("Body", cameraIcon, new Color(0.88f, 0.25f, 0.23f, 1f), false);
        UIBuilder.Place(camBody.rectTransform, middle, middle, new Vector2(-1.5f, 0f), new Vector2(8f, 6f));
        Image camLens = UIBuilder.Panel("Lens", cameraIcon, new Color(0.88f, 0.25f, 0.23f, 1f), false);
        UIBuilder.Place(camLens.rectTransform, middle, middle, new Vector2(4f, 0f), new Vector2(3f, 4f));
        marker.cameraIcon = cameraIcon.gameObject;
        cameraIcon.gameObject.SetActive(false);

        // ขีด Paranoid รายตัว
        for (int i = 0; i < marker.paranoidTicks.Length; i++)
        {
            Image tick = UIBuilder.Panel("Tick" + i, body, white, false);
            UIBuilder.Place(tick.rectTransform, middle, middle, new Vector2(-7f + i * 7f, -18f), new Vector2(5f, 2.5f));
            tick.gameObject.SetActive(false);
            marker.paranoidTicks[i] = tick;
        }

        // ลูกศรตอนติดขอบจอ
        Image arrow = UIBuilder.Panel("Arrow", root, white, false);
        arrow.sprite = UIBuilder.TriangleSprite;
        UIBuilder.Place(arrow.rectTransform, middle, middle, Vector2.zero, new Vector2(10f, 8f));
        arrow.gameObject.SetActive(false);
        marker.arrow = arrow.rectTransform;
        marker.arrowDistance = 22f;

        return marker;
    }

    private static Image Edge(string name, Transform parent, Vector2 start, float angle, float length, float thickness, Color color)
    {
        Image image = UIBuilder.Panel(name, parent, color, false);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f); // ยืดจากมุมเริ่ม
        rect.anchoredPosition = start;
        rect.sizeDelta = new Vector2(length, thickness);
        rect.localEulerAngles = new Vector3(0f, 0f, angle);
        return image;
    }

    private static Image CoreHalf(string name, Transform parent, Vector2 position, float angle, float size)
    {
        Image image = UIBuilder.Panel(name, parent, Color.white, false);
        image.sprite = UIBuilder.TriangleSprite;
        UIBuilder.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(size * 2f, size));
        image.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        return image;
    }

    private static void Bar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        RectTransform rect = UIBuilder.Panel(name, parent, color, false).rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    // ------------------------------------------------------------ รูปเริ่มต้น (UIPrefabBaker เขียนเป็นไฟล์ใน Resources/UI ไม่มีไฟล์ค่อยวาดตอนรัน)

    private static Sprite LoadSprite(string name, System.Func<Texture2D> create)
    {
        Sprite sprite = Resources.Load<Sprite>(UIPrefabs.Folder + name);
        if (sprite != null)
            return sprite;

        Texture2D texture = create();
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>เส้นประ 1 ช่วง: ทึบ 5 พิกเซล เว้น 3 พิกเซล (ใช้แบบ Tiled ต่อกันเป็นเส้นยาว)</summary>
    public static Texture2D CreateDashTexture()
    {
        Texture2D texture = new Texture2D(8, 1, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };

        for (int x = 0; x < 8; x++)
            texture.SetPixel(x, 0, x < 5 ? Color.white : Color.clear);

        texture.Apply();
        return texture;
    }

    /// <summary>วงแหวนเส้นประ 8 ช่วง (ใช้ตอน Chasing)</summary>
    public static Texture2D CreateRingTexture()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[size * size];
        Vector2 center = new Vector2(size * 0.5f - 0.5f, size * 0.5f - 0.5f);
        const float outer = 31f;
        const float inner = 27f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2(x, y) - center;
                float distance = offset.magnitude;
                float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg + 180f; // 0..360
                bool onRing = distance <= outer && distance >= inner;
                bool onDash = (angle % 45f) < 28f;
                pixels[y * size + x] = onRing && onDash ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
