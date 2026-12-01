using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// หน้าตากรอบกล้องเล็งของ Sniper (Prefab: Resources/UI/ScopeOverlay วางซ้อนอยู่ใน MainHUD > ScopeOverlay)
/// เปิดวัตถุค้างไว้ใน Editor ตอนจัดหน้าตาได้ เริ่มเล่นแล้วซ่อนเอง (ScopeOverlayUI เปิดตอนซูม)
/// เปลี่ยนรูปเลนส์ = เปลี่ยน Source Image ของ Lens / เส้นกากบาทและแถบดำแก้หรือลบได้อิสระ
/// </summary>
public class ScopeOverlayView : MonoBehaviour
{
    public const string PrefabName = "ScopeOverlay";
    public const string LensSpriteName = "UI_ScopeLens";

    private void Awake()
    {
        if (!ScopeOverlayUI.IsVisible)
            gameObject.SetActive(false);
    }

    public static ScopeOverlayView BuildDefault()
    {
        const float lensSize = 1080f; // เต็มความสูงของจออ้างอิง
        Color black = Color.black;
        Vector2 middle = new Vector2(0.5f, 0.5f);

        Canvas canvas = UIBuilder.CreateCanvas(PrefabName, 100);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;
        ScopeOverlayView view = canvas.gameObject.AddComponent<ScopeOverlayView>();

        // เลนส์กลางจอ
        Image lens = UIBuilder.Panel("Lens", canvas.transform, Color.white, false);
        UIBuilder.Place(lens.rectTransform, middle, middle, Vector2.zero, new Vector2(lensSize, lensSize));
        lens.sprite = LoadLensSprite();

        // แถบดำ 4 ด้าน ปิดส่วนที่เหลือของจอ (จอกว้างหรือแคบกว่า 16:9)
        Side("Left", canvas.transform, new Vector2(0f, 0f), new Vector2(0.5f, 1f),
            new Vector2(-2000f, -2000f), new Vector2(-lensSize * 0.5f + 1f, 2000f));
        Side("Right", canvas.transform, new Vector2(0.5f, 0f), new Vector2(1f, 1f),
            new Vector2(lensSize * 0.5f - 1f, -2000f), new Vector2(2000f, 2000f));
        Side("Top", canvas.transform, new Vector2(0f, 0.5f), new Vector2(1f, 1f),
            new Vector2(-2000f, lensSize * 0.5f - 1f), new Vector2(2000f, 2000f));
        Side("Bottom", canvas.transform, new Vector2(0f, 0f), new Vector2(1f, 0.5f),
            new Vector2(-2000f, -2000f), new Vector2(2000f, -lensSize * 0.5f + 1f));

        // เส้นกากบาท
        Image horizontal = UIBuilder.Panel("CrossH", canvas.transform, black, false);
        UIBuilder.Place(horizontal.rectTransform, middle, middle, Vector2.zero, new Vector2(lensSize, 2f));
        Image vertical = UIBuilder.Panel("CrossV", canvas.transform, black, false);
        UIBuilder.Place(vertical.rectTransform, middle, middle, Vector2.zero, new Vector2(2f, lensSize));

        return view;
    }

    private static void Side(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        RectTransform rect = UIBuilder.Panel(name, parent, Color.black, false).rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    // รูปเลนส์เป็นไฟล์จริง (UIPrefabBaker เขียนให้) ไม่มีไฟล์ค่อยวาดตอนรัน
    private static Sprite LoadLensSprite()
    {
        Sprite sprite = Resources.Load<Sprite>(UIPrefabs.Folder + LensSpriteName);
        if (sprite != null)
            return sprite;

        Texture2D texture = CreateLensTexture(512);
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>สี่เหลี่ยมดำที่มีรูวงกลมโปร่งใสตรงกลาง + ขอบมืดไล่เข้าหาขอบเลนส์</summary>
    public static Texture2D CreateLensTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        float radius = size * 0.47f;
        Vector2 center = new Vector2(size * 0.5f - 0.5f, size * 0.5f - 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float outside = Mathf.Clamp01(distance - radius + 0.5f);              // นอกวงกลม = ดำทึบ
                float vignette = Mathf.InverseLerp(radius * 0.75f, radius, distance); // ขอบในเลนส์มืดลงเล็กน้อย
                float alpha = Mathf.Max(outside, vignette * vignette * 0.6f);
                pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
