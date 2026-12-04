using System;
using UnityEngine;

/// <summary>
/// หลอด Infrared (ข้อมูลอย่างเดียว ไม่มีหน้าตา): เก็บเป็นสัดส่วน 0–1 ข้าม Scene + บันทึกลง PlayerPrefs
///   - ได้ Passive Chip : Infrared ครั้งแรก = หลอดเต็ม (ครั้งต่อๆ ไปไม่เติมให้)
///   - ลดระหว่างเปิด Infrared (InfraredVision) / Active Chip : TearsDrop เติมเต็ม (XGearSystem)
///   - ค่าสูงสุดและความเร็วลด (หน่วยที่ผู้เล่นเห็น) ตั้งที่ InfraredVision บนวัตถุ EyeWide ของ Player
/// </summary>
public static class InfraredGauge
{
    private const string PrefValue = "Infrared_Gauge";
    private const string PrefGranted = "Infrared_Granted";

    /// <summary>ค่าหลอดเปลี่ยนแบบ "ทันที" (ได้ชิป / เติม / หมด / โหลดเซฟ) — ไม่ยิงทุกเฟรมตอนลด</summary>
    public static event Action OnChanged;

    private static float? fraction;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        fraction = null;
        OnChanged = null;
    }

    /// <summary>มี Passive Chip : Infrared ในคลัง</summary>
    public static bool Unlocked =>
        PersistentInventory.Instance != null && PersistentInventory.Instance.Has(ItemCatalog.ChipInfrared);

    /// <summary>หลอดตอนนี้ 0–1</summary>
    public static float Fraction
    {
        get => fraction ??= Mathf.Clamp01(PlayerPrefs.GetFloat(PrefValue, 0f));
        private set => fraction = Mathf.Clamp01(value);
    }

    public static bool IsFull => Fraction >= 0.999f;
    public static bool IsEmpty => Fraction <= 0f;

    /// <summary>ลดหลอด (เรียกทุกเฟรมระหว่างเปิด) ไม่เขียนไฟล์ — เรียก Commit ตอนปิด</summary>
    public static void Drain(float amount)
    {
        if (amount <= 0f)
            return;

        bool wasEmpty = IsEmpty;
        Fraction -= amount;
        if (!wasEmpty && IsEmpty)
        {
            Commit();
            OnChanged?.Invoke();
        }
    }

    /// <summary>เติมเต็ม (TearsDrop)</summary>
    public static void Refill() => Set(1f);

    /// <summary>ตั้งค่าตรงๆ แล้วบันทึก</summary>
    public static void Set(float value)
    {
        Fraction = value;
        Commit();
        OnChanged?.Invoke();
    }

    /// <summary>บันทึกค่าปัจจุบันลง PlayerPrefs</summary>
    public static void Commit()
    {
        PlayerPrefs.SetFloat(PrefValue, Fraction);
        PlayerPrefs.Save();
    }

    /// <summary>ได้ชิปครั้งแรก = หลอดเต็ม (InfraredVision เรียกเมื่อคลังเปลี่ยน)</summary>
    public static void CheckFirstGrant()
    {
        if (!Unlocked || PlayerPrefs.GetInt(PrefGranted, 0) == 1)
            return;

        PlayerPrefs.SetInt(PrefGranted, 1);
        Set(1f);
    }

    /// <summary>โหลดเซฟ: value &lt; 0 = เซฟเก่าที่ยังไม่มีหลอดนี้ (ไม่แตะค่าเดิม)</summary>
    public static void RestoreFromSave(float value)
    {
        if (value < 0f)
            return;

        PlayerPrefs.SetInt(PrefGranted, 1); // ค่าจากเซฟคือค่าจริง ไม่ต้องเติมเต็มให้อีกเมื่อคลังถูกแทนที่
        Set(value);
    }

    /// <summary>ล้างหลอด + สถานะ "เคยได้ชิปแล้ว" (เมนูรีเซ็ตเซฟ)</summary>
    public static void ResetSave()
    {
        PlayerPrefs.DeleteKey(PrefValue);
        PlayerPrefs.DeleteKey(PrefGranted);
        fraction = 0f;
        OnChanged?.Invoke();
    }
}
