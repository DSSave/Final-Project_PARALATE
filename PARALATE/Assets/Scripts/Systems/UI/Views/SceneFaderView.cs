using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// หน้าตาของจอดำ / หน้า Loading (Prefab: Resources/UI/SceneFader) การทำงานอยู่ที่ SceneFader
/// ใช้ตอนเปลี่ยน Scene จึงอยู่ข้าม Scene ได้ ไม่ต้องวางใน MainHUD
/// ลบ/ย้าย/เปลี่ยนสีอะไรใน Prefab ก็ได้ ช่องที่ไม่อยากใช้ (หลอด, ข้อความ) เว้นว่างได้ ยกเว้น Group
/// </summary>
public class SceneFaderView : MonoBehaviour
{
    public const string PrefabName = "SceneFader";

    [Tooltip("ความทึบของทั้งจอ ระบบปรับ Alpha ตอน Fade (ห้ามว่าง)")]
    public CanvasGroup group;
    [Tooltip("ของที่โชว์เฉพาะตอนโหลด Scene (วาร์ปในด่านเดียวกันไม่โชว์)")]
    public GameObject loadingRoot;
    [Tooltip("หลอดความคืบหน้า: Image แบบ Filled ใช้ Fill Amount แบบอื่นยืดความกว้างตาม Anchor")]
    public Image progressFill;
    public TextMeshProUGUI loadingLabel;

    [Header("ข้อความ")]
    public string loadingMessage = "Loading";
    [Tooltip("ให้มีจุด ... วิ่งต่อท้ายข้อความ")]
    public bool animateDots = true;
    [Min(0f)] public float dotsPerSecond = 2.5f;

    [Header("Preview (ใช้ตอนกด Play: วัตถุอยู่ใน DontDestroyOnLoad > SceneFader)")]
    [Tooltip("ติ๊กเพื่อให้หน้า Loading ค้างบนจอ")]
    public bool previewLoading;
    [Range(0f, 1f)] public float previewProgress = 0.6f;

    public static SceneFaderView BuildDefault()
    {
        const float barWidth = 360f;
        const float barHeight = 4f;
        const float bottomOffset = 70f;
        Vector2 bottom = new Vector2(0.5f, 0f);

        Canvas canvas = UIBuilder.CreateCanvas(PrefabName, 32000);
        SceneFaderView view = canvas.gameObject.AddComponent<SceneFaderView>();
        view.group = canvas.gameObject.AddComponent<CanvasGroup>();

        Image fade = UIBuilder.Panel("Fade", canvas.transform, Color.black);
        UIBuilder.Stretch(fade.rectTransform);

        RectTransform loading = UIBuilder.Stretch(UIBuilder.Rect("Loading", fade.transform));
        view.loadingRoot = loading.gameObject;

        // หลอดความคืบหน้า: เส้นบางๆ กึ่งกลางล่างจอ
        Image bar = UIBuilder.Panel("ProgressBar", loading, new Color(1f, 1f, 1f, 0.15f), false);
        UIBuilder.Place(bar.rectTransform, bottom, bottom, new Vector2(0f, bottomOffset), new Vector2(barWidth, barHeight));
        view.progressFill = UIBuilder.Panel("Fill", bar.transform, new Color(1f, 1f, 1f, 0.9f), false);
        UIBuilder.Stretch(view.progressFill.rectTransform);

        view.loadingLabel = UIBuilder.Text("LoadingText", loading, view.loadingMessage, 22f,
            TextAlignmentOptions.Bottom, new Color(1f, 1f, 1f, 0.75f));
        view.loadingLabel.textWrappingMode = TextWrappingModes.NoWrap;
        UIBuilder.Place(view.loadingLabel.rectTransform, bottom, bottom,
            new Vector2(0f, bottomOffset + barHeight + 12f), new Vector2(barWidth, 36f));

        return view;
    }
}
