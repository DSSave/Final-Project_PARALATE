using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// หน้าตาของ Infrared (Prefab: Resources/UI/InfraredHUD — วางซ้อนใต้ MainHUD ได้ ไม่มีจะ Spawn เอง)
///   - หลอด (gaugeRoot / gaugeFill แบบ Image Filled) + ชื่อ + ตัวเลข
///   - tintOverlay = สีทับทั้งจอระหว่างเปิด Infrared (เปลี่ยนสี/รูป/ลบทิ้งได้)
///   - activeLabel = ป้ายตอนเปิดอยู่ (เช่น "● INFRARED")
/// ข้อมูลมาจาก InfraredVision.Render(...) ทุกเฟรม: View คุมแค่ "แสดงยังไง" (สี / กะพริบ / ซ่อนเมื่อไหร่)
/// </summary>
public class InfraredHudView : MonoBehaviour
{
    public const string PrefabName = "InfraredHUD";

    [Header("ช่องอ้างอิง")]
    public RectTransform gaugeRoot;
    [Tooltip("Image ของหลอด: ถ้าตั้ง Image Type = Filled (ต้องมี Source Image) ใช้ fillAmount / แบบอื่นใช้ Scale X (Pivot X = 0)")]
    public Image gaugeFill;
    public TextMeshProUGUI gaugeLabel;
    public TextMeshProUGUI valueText;
    public Image tintOverlay;
    public GameObject activeLabel;

    [Header("แสดงเมื่อไหร่")]
    [Tooltip("ติ๊ก = แสดงหลอดตลอดเมื่อมีชิป / ไม่ติ๊ก = แสดงเฉพาะตอน Eye Wide (และชั่วครู่หลังหลอดเปลี่ยน เช่นใช้ TearsDrop)")]
    public bool alwaysShowGauge = false;
    [Tooltip("หลังหลอดเปลี่ยนนอก Eye Wide (เติม/ได้ชิป) แสดงค้างกี่วินาที")]
    [Min(0f)] public float showAfterChange = 2f;
    [Tooltip("{0} = ค่าปัจจุบัน, {1} = ค่าสูงสุด, {2} = เปอร์เซ็นต์")]
    public string valueFormat = "{0:0}/{1:0}";

    [Header("สี")]
    public Color fillColor = new Color(1f, 0.45f, 0.15f, 1f);
    public Color activeFillColor = new Color(1f, 0.25f, 0.1f, 1f);
    public Color lowColor = new Color(1f, 0.1f, 0.1f, 1f);
    [Tooltip("ต่ำกว่าสัดส่วนนี้ = หลอดกะพริบสี Low")]
    [Range(0f, 1f)] public float lowThreshold = 0.25f;
    [Min(0f)] public float lowBlinkSpeed = 4f;
    [Tooltip("สีทับจอตอนเปิด Infrared (Alpha = ความเข้ม)")]
    public Color tintColor = new Color(0.05f, 0.1f, 0.35f, 0.35f);
    [Tooltip("เวลาค่อยๆ เปิด/ปิดสีทับจอ (วินาที)")]
    [Min(0f)] public float tintFade = 0.15f;
    [Tooltip("สีกะพริบหลอดตอนเปิดไม่ได้ (ไม่มีชิป / หลอดหมด)")]
    public Color denyColor = new Color(1f, 1f, 1f, 1f);

    private float lastFraction = -1f;
    private float showUntil;
    private float denyUntil;
    private float tint;

    private void Awake()
    {
        if (tintOverlay != null)
        {
            tintOverlay.raycastTarget = false;
            tintOverlay.enabled = false;
        }

        if (gaugeRoot != null) gaugeRoot.gameObject.SetActive(false);
        if (activeLabel != null) activeLabel.SetActive(false);
    }

    /// <summary>กะพริบหลอดสั้นๆ ตอนกดเปิดไม่ได้</summary>
    public void Deny()
    {
        denyUntil = Time.unscaledTime + 0.25f;
        showUntil = Mathf.Max(showUntil, Time.unscaledTime + showAfterChange);
    }

    public void Render(float fraction, float value, float max, bool unlocked, bool eyeWideOpen, bool active)
    {
        // หลอดเปลี่ยนแบบกระโดด (เติม / ได้ชิป / โหลดเซฟ) = แสดงค้างชั่วครู่ แม้อยู่นอก Eye Wide
        if (lastFraction >= 0f && fraction > lastFraction + 0.001f)
            showUntil = Time.unscaledTime + showAfterChange;
        lastFraction = fraction;

        bool denying = Time.unscaledTime < denyUntil;
        bool showGauge = (unlocked || denying) && (alwaysShowGauge || eyeWideOpen || Time.unscaledTime < showUntil);

        if (gaugeRoot != null && gaugeRoot.gameObject.activeSelf != showGauge)
            gaugeRoot.gameObject.SetActive(showGauge);

        if (showGauge)
        {
            if (gaugeFill != null)
            {
                if (gaugeFill.type == Image.Type.Filled && gaugeFill.sprite != null)
                    gaugeFill.fillAmount = fraction;
                else
                    gaugeFill.rectTransform.localScale = new Vector3(fraction, 1f, 1f);

                gaugeFill.color = FillColorFor(fraction, active);
            }

            if (valueText != null)
                valueText.text = string.Format(valueFormat, value, max, fraction * 100f);
        }

        if (activeLabel != null && activeLabel.activeSelf != active)
            activeLabel.SetActive(active);

        UpdateTint(active);
    }

    private Color FillColorFor(float fraction, bool active)
    {
        if (Time.unscaledTime < denyUntil)
            return denyColor;

        Color baseColor = active ? activeFillColor : fillColor;
        if (fraction > lowThreshold || lowBlinkSpeed <= 0f)
            return baseColor;

        float blink = (Mathf.Sin(Time.unscaledTime * lowBlinkSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
        return Color.Lerp(baseColor, lowColor, blink);
    }

    private void UpdateTint(bool active)
    {
        if (tintOverlay == null)
            return;

        float target = active ? 1f : 0f;
        tint = tintFade <= 0f ? target : Mathf.MoveTowards(tint, target, Time.unscaledDeltaTime / tintFade);

        bool visible = tint > 0f;
        if (tintOverlay.enabled != visible)
            tintOverlay.enabled = visible;

        if (visible)
        {
            Color color = tintColor;
            color.a *= tint;
            tintOverlay.color = color;
        }
    }

    // ------------------------------------------------------------ หน้าตาเริ่มต้น (ใช้เมื่อยังไม่มี Prefab / UIPrefabBaker ใช้สร้าง Prefab)

    public static InfraredHudView BuildDefault()
    {
        Canvas canvas = UIBuilder.CreateCanvas(PrefabName, 9);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;
        InfraredHudView view = canvas.gameObject.AddComponent<InfraredHudView>();

        // สีทับจอ (อยู่ล่างสุด หลอดวาดทับ)
        Image tintImage = UIBuilder.Panel("Tint", canvas.transform, view.tintColor, false);
        UIBuilder.Stretch(tintImage.rectTransform);
        view.tintOverlay = tintImage;

        // หลอดกลางล่างจอ
        Vector2 bottom = new Vector2(0.5f, 0f);
        RectTransform root = UIBuilder.Rect("Gauge", canvas.transform);
        UIBuilder.Place(root, bottom, bottom, new Vector2(0f, 70f), new Vector2(380f, 46f));
        view.gaugeRoot = root;

        TextMeshProUGUI label = UIBuilder.Text("Label", root, "INFRARED  [RMB]", 18f, TextAlignmentOptions.BottomLeft);
        UIBuilder.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(260f, 24f));
        view.gaugeLabel = label;

        TextMeshProUGUI value = UIBuilder.Text("Value", root, "100/100", 18f, TextAlignmentOptions.BottomRight);
        UIBuilder.Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(120f, 24f));
        view.valueText = value;

        Image back = UIBuilder.Panel("Back", root, new Color(0f, 0f, 0f, 0.6f), false);
        UIBuilder.Place(back.rectTransform, bottom, bottom, Vector2.zero, new Vector2(380f, 14f));

        Image fill = UIBuilder.Panel("Fill", back.transform, view.fillColor, false);
        UIBuilder.Stretch(fill.rectTransform, 2f, 2f, 2f, 2f);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f); // หดจากขวาเข้าซ้าย
        view.gaugeFill = fill;

        // ป้ายตอนเปิด (มุมขวาบน)
        TextMeshProUGUI active = UIBuilder.Text("ActiveLabel", canvas.transform, "● INFRARED", 26f, TextAlignmentOptions.TopRight, view.activeFillColor);
        UIBuilder.Place(active.rectTransform, Vector2.one, Vector2.one, new Vector2(-40f, -30f), new Vector2(300f, 40f));
        view.activeLabel = active.gameObject;

        root.gameObject.SetActive(false);
        active.gameObject.SetActive(false);
        tintImage.enabled = false;
        return view;
    }
}
