using UnityEngine;

/// <summary>
/// ความไวการหมุนกล้องที่ผู้เล่นตั้งเอง (Esc > Setting > Mouse Sensitivity) บันทึกใน PlayerPrefs
/// เป็น "ตัวคูณ" ทับค่าพื้นฐานใน Inspector ของแต่ละกล้อง (1 = ตามที่ตั้งใน Inspector)
///   Normal : หมุนกล้องปกติ — PlayerTpsCameraRig (โคจร), ThirdPersonFollowCamera, EyeWideController
///   Zoom   : ตอนเล็ง/ซูม  — PlayerTpsCameraRig (เล็งไหล่), GunAction (สโคปบุคคลที่หนึ่ง)
/// กล้องใหม่ที่อ่านเมาส์ผ่าน PlayerControls.ReadLook ให้คูณค่าใดค่าหนึ่งนี้ด้วย
/// </summary>
public static class LookSensitivity
{
    public const float Min = 0.2f;
    public const float Max = 3f;

    private const string PrefNormal = "Look_Sensitivity_Normal";
    private const string PrefZoom = "Look_Sensitivity_Zoom";

    // อ่าน PlayerPrefs ครั้งเดียวแล้วจำไว้ (กล้องอ่านทุกเฟรม)
    private static float? normal;
    private static float? zoom;

    /// <summary>ตัวคูณความไวตอนหมุนกล้องปกติ</summary>
    public static float Normal
    {
        get => normal ??= Clamp(PlayerPrefs.GetFloat(PrefNormal, 1f));
        set { normal = Clamp(value); PlayerPrefs.SetFloat(PrefNormal, normal.Value); PlayerPrefs.Save(); }
    }

    /// <summary>ตัวคูณความไวตอนเล็งไหล่ / ซูมสโคป</summary>
    public static float Zoom
    {
        get => zoom ??= Clamp(PlayerPrefs.GetFloat(PrefZoom, 1f));
        set { zoom = Clamp(value); PlayerPrefs.SetFloat(PrefZoom, zoom.Value); PlayerPrefs.Save(); }
    }

    private static float Clamp(float v) => Mathf.Clamp(v, Min, Max);
}
