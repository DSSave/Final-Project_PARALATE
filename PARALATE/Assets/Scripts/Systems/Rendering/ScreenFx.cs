using UnityEngine;

/// <summary>
/// คุมฟิลเตอร์ภาพจากโค้ดเกมเพลย์ + ค่าที่ผู้เล่นตั้งเอง (ไม่แตะ Volume Profile)
///   ScreenFx.Pulse(0.6f, 1.5f)  → แรงขึ้นชั่วครู่แล้วจางกลับ (เช่นตอนโดนเห็น / โดนยิง)
///   ScreenFx.SetBoost(0..1)     → แรงขึ้นค้างไว้ (เช่นผูกกับ LevelParanoia) เรียก SetBoost(0) เพื่อเลิก
///   ปริมาณที่เพิ่มต่อ Boost 1 ตั้งที่ Volume > Paralate Screen FX > Boost
///   ผู้เล่น (Esc > Setting > Screen): FiltersEnabled = เปิด/ปิดฟิลเตอร์ทั้งหมด บันทึกใน PlayerPrefs
/// </summary>
public static class ScreenFx
{
    private const string PrefFilters = "ScreenFx_Enabled";

    private static float boost;
    private static float pulsePeak;
    private static float pulseStart;
    private static float pulseDuration;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        boost = 0f;
        pulsePeak = 0f;
        pulseDuration = 0f;
    }

    /// <summary>แรงขึ้นทันทีเท่า amount (0–1) แล้วจางเป็น 0 ใน seconds วินาที (Pulse ซ้อนกันใช้ค่าที่แรงกว่า)</summary>
    public static void Pulse(float amount, float seconds)
    {
        if (CurrentPulse > amount)
            return;

        pulsePeak = Mathf.Clamp01(amount);
        pulseStart = Time.time;
        pulseDuration = Mathf.Max(0.01f, seconds);
    }

    /// <summary>ตั้งความแรงเพิ่มแบบค้าง (0–1)</summary>
    public static void SetBoost(float amount) => boost = Mathf.Clamp01(amount);

    private static float CurrentPulse
    {
        get
        {
            if (pulsePeak <= 0f)
                return 0f;
            float k = 1f - (Time.time - pulseStart) / pulseDuration;
            return k <= 0f ? 0f : pulsePeak * k;
        }
    }

    /// <summary>Boost รวมตอนนี้ (ค่าค้าง หรือ Pulse ที่แรงกว่า)</summary>
    public static float CurrentBoost => Mathf.Max(boost, CurrentPulse);

    // อ่าน PlayerPrefs ครั้งเดียวแล้วจำไว้ (Renderer Feature อ่านทุกเฟรม)
    private static bool? filtersEnabled;

    /// <summary>ผู้เล่นเปิด/ปิดฟิลเตอร์ภาพทั้งหมด (ปิด = ไม่วาด Pass ของ ParalateScreenFxFeature เลย ภาพปกติของ URP)</summary>
    public static bool FiltersEnabled
    {
        get => filtersEnabled ??= PlayerPrefs.GetInt(PrefFilters, 1) == 1;
        set
        {
            filtersEnabled = value;
            PlayerPrefs.SetInt(PrefFilters, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
