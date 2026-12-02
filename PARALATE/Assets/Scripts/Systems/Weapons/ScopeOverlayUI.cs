using UnityEngine;

/// <summary>
/// เปิด/ปิดกรอบกล้องเล็งของ Sniper ตอนคลิกขวาซูม (GunAction เรียกเมื่อ UsesScopeOverlay)
/// หน้าตาอยู่ที่ ScopeOverlayView: ใช้ตัวใน MainHUD > ScopeOverlay ก่อน Scene ไหนไม่มี MainHUD จะสร้างจาก Resources/UI/ScopeOverlay
/// </summary>
public static class ScopeOverlayUI
{
    private static ScopeOverlayView view;

    public static bool IsVisible { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        view = null;
        IsVisible = false;
    }

    public static void SetVisible(bool visible)
    {
        if (!Application.isPlaying)
            return;

        IsVisible = visible; // ตั้งก่อนเปิด: View.Awake ซ่อนตัวเองถ้ายังไม่ได้ซูม

        if (view == null)
        {
            if (!visible)
                return;

            view = UIPrefabs.FindOrSpawn(ScopeOverlayView.PrefabName, ScopeOverlayView.BuildDefault, out _, IsUsable);
        }

        view.gameObject.SetActive(visible);
    }

    // ตัวใน MainHUD ที่ถูกปิดทั้งก้อน เปิดไปก็ไม่เห็น: ไม่ใช้
    private static bool IsUsable(ScopeOverlayView candidate)
    {
        Transform parent = candidate.transform.parent;
        return parent == null || parent.gameObject.activeInHierarchy;
    }
}
