using UnityEngine;

/// <summary>
/// ค่าของ Alert Indicator "บนตัวศัตรู" (ใส่ที่ตัวเดียวกับ AlertState) ศัตรูที่ไม่มีคอมโพเนนต์นี้ใช้ค่าเริ่มต้นด้านล่าง
///   - จุดวางสัญลักษณ์: Anchor ว่าง = กระดูกหัว (Animator แบบ Humanoid) / ไม่มีกระดูก = บนสุดของ Collider
///   - เลือกศัตรูใน Scene แล้วเห็นจุดสีเหลือง = ตำแหน่งที่สัญลักษณ์จะลอย
/// เชื่อมกับ: AlertIndicatorHUD (ฝั่ง HUD) อ่านค่าจากที่นี่ทุกเฟรม แก้ระหว่าง Play ได้ทันที
/// </summary>
[DisallowMultipleComponent]
public class AlertIndicatorTarget : MonoBehaviour
{
    [Tooltip("แสดงสัญลักษณ์เหนือหัวศัตรูตัวนี้ไหม")]
    public bool showIndicator = true;

    [Tooltip("ติดสัญลักษณ์ไว้ที่ขอบจอเมื่อศัตรูตัวนี้อยู่นอกกล้อง (ต้องเปิด Show Offscreen ที่ HUD ด้วย)")]
    public bool showWhenOffscreen = true;

    [Header("ตำแหน่ง")]
    [Tooltip("จุดอ้างอิง ว่าง = หัวของโมเดล (Humanoid) / ไม่มี = บนสุดของ Collider")]
    public Transform anchor;

    [Tooltip("ยกขึ้นจากจุดอ้างอิง (เมตร, แกนโลก)")]
    public float heightOffset = 0.4f;

    [Tooltip("เลื่อนเพิ่ม (เมตร, แกนโลก) เช่นศัตรูตัวใหญ่ให้ลอยเยื้อง")]
    public Vector3 extraOffset = Vector3.zero;

    [Header("ขนาด")]
    [Tooltip("ตัวคูณขนาดเฉพาะศัตรูตัวนี้ (คูณกับ Marker Scale ของ HUD)")]
    [Min(0.1f)] public float scale = 1f;

    private Transform cachedHead;
    private Collider cachedCollider;
    private bool cached;

    /// <summary>ค่าเริ่มต้นเมื่อศัตรูไม่มีคอมโพเนนต์นี้</summary>
    public const float DefaultHeightOffset = 0.4f;

    /// <summary>ตำแหน่งในโลกที่สัญลักษณ์ควรลอย</summary>
    public Vector3 GetWorldPoint()
    {
        return ResolvePoint(transform, anchor, heightOffset, extraOffset, ref cachedHead, ref cachedCollider, ref cached);
    }

    /// <summary>ใช้ร่วมกันทั้งศัตรูที่มี/ไม่มีคอมโพเนนต์นี้ (ตัวที่ไม่มีให้ผู้เรียกเก็บ cache ไว้เอง)</summary>
    public static Vector3 ResolvePoint(Transform root, Transform anchor, float heightOffset, Vector3 extraOffset,
        ref Transform head, ref Collider collider, ref bool cached)
    {
        if (!cached)
        {
            cached = true;
            Animator animator = root.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
                head = animator.GetBoneTransform(HumanBodyBones.Head);

            collider = root.GetComponent<Collider>();
        }

        Vector3 basePoint;
        if (anchor != null)
            basePoint = anchor.position;
        else if (head != null)
            basePoint = head.position;
        else if (collider != null && collider.enabled)
            basePoint = new Vector3(root.position.x, collider.bounds.max.y, root.position.z);
        else
            basePoint = root.position + Vector3.up * 2f;

        return basePoint + Vector3.up * heightOffset + extraOffset;
    }

    private void OnValidate()
    {
        cached = false; // เปลี่ยน Anchor ระหว่างเล่น = หาใหม่
    }

    private void OnDrawGizmosSelected()
    {
        bool tempCached = false;
        Transform head = null;
        Collider col = null;
        Vector3 point = ResolvePoint(transform, anchor, heightOffset, extraOffset, ref head, ref col, ref tempCached);
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.9f);
        Gizmos.DrawWireSphere(point, 0.12f * scale);
        Gizmos.DrawLine(point, point + Vector3.down * heightOffset);
    }
}
