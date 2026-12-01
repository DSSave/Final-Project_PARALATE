using System;
using UnityEngine;

// (XGearLoadout ระบบติดตั้งชิป 3 ช่องแบบเก่า ถูกเอาออกแล้ว: ชิปอยู่ในคลัง ดู XGearSystem)

/// <summary>สถานะล่องหนของผู้เล่น (ชิป Invisible) ระบบมองเห็นของศัตรู/กล้องวงจรปิดเช็กค่านี้</summary>
public static class PlayerStealth
{
    public static bool IsInvisible { get; private set; }

    public static void SetInvisible(bool value) => IsInvisible = value;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsInvisible = false;
}
