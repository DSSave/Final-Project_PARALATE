using UnityEngine;
using Unity.Cinemachine;

public class VentCameraZone : CameraZone
{
    [Header("Player Reference (ลาก Player ที่มี TopDownPlayerController)")]
    public TopDownPlayerController player;

    /// <summary>ตอนเข้าท่อ ตัวละคร (และกล้อง Vent ที่ติดกับตัว) หันไปทางไหน</summary>
    public enum EntryFacing
    {
        Auto,             // Scene กล้อง TPS = CameraDirection / Scene กล้องมุมตายตัว = KeepCharacter (แบบเดิม)
        CameraDirection,  // หันไปทางที่กล้องมองอยู่ก่อนเข้าท่อ
        KeepCharacter     // ไม่หมุน ใช้ทิศที่ตัวละครหันอยู่ตอนนั้น
    }

    [Header("ทิศตอนเข้าท่อ")]
    [Tooltip("Auto = Scene ที่มีกล้อง TPS หันไปทางกล้องก่อนเข้าท่อ / กล้องมุมตายตัวใช้ทิศตัวละครแบบเดิม")]
    public EntryFacing entryFacing = EntryFacing.Auto;

    private const int VENT_PRIORITY = 1500; // สูงกว่า Room (10-900) และ Action Camera (1000) เสมอ

    protected override void Start()
    {
        ResolveReferences();
        base.Start();
    }

    // ลืมลากช่อง Player / Virtual Camera: ใช้ผู้เล่นใน Scene และกล้องใต้ VentCameraPivot ของผู้เล่นคนนั้น
    // (กล้อง Vent มีตัวเดียวต่อผู้เล่น ใช้ร่วมกันทุกท่อ)
    private void ResolveReferences()
    {
        if (player == null)
            player = FindAnyObjectByType<TopDownPlayerController>();

        if (virtualCamera == null && player != null)
        {
            Transform pivot = player.transform.Find("VentCameraPivot");
            if (pivot != null)
                virtualCamera = pivot.GetComponentInChildren<CinemachineCamera>(true);
        }
    }

    // กล้อง Vent เป็นลูกของตัวละคร: หันตัวละครก่อนสลับกล้อง ภาพในท่อจึงมองทิศเดียวกับภาพก่อนเข้า
    // และปุ่ม W/S ยังพาไปทางเดิม (ในท่อ W = ไปตามทิศที่ตัวละครหัน)
    private void FaceEntryDirection()
    {
        PlayerTpsCameraRig rig = PlayerTpsCameraRig.Active;
        bool useCamera = entryFacing == EntryFacing.CameraDirection ||
                         (entryFacing == EntryFacing.Auto && rig != null && rig.player == player);

        Camera cam = Camera.main;
        if (player == null || !useCamera || cam == null)
            return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.0001f)
            player.transform.rotation = Quaternion.LookRotation(forward);
    }

    protected override void ActivateCamera()
    {
        if (virtualCamera == null) return;

        // โหมด Hub (Base): ไม่สลับไปกล้อง Vent
        if (player != null && player.HubMode) return;

        FaceEntryDirection();
        ApplyBlend();

        virtualCamera.Priority.Value = VENT_PRIORITY;

        if (player != null)
            player.SetTankControlMode(true);

        Debug.Log($"{name}: เปิดกล้อง Vent {virtualCamera.name}, Priority = {VENT_PRIORITY}");
    }

    protected override void ForceExit()
    {
        base.ForceExit();

        if (player != null)
            player.SetTankControlMode(false);
    }

    protected override void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        base.OnTriggerExit(other); // ให้ Base Class จัดการ HashSet + รีเซ็ต Priority เป็น inactive ให้

        if (player != null)
            player.SetTankControlMode(false);
    }
}